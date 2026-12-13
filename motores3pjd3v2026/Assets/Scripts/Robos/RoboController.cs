using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controlador do robô na arena. Quem define o "jeito" do robô é o asset RoboData encaixado no campo "data".
/// - Move livremente em 3D (CharacterController + gravidade própria).
/// - Botão de ação: se o oponente estiver ao alcance, lança-o na direção em que este robô olha,
///   para trás e para cima (arco). Quanto mais perto, mais forte. Moedas aumentam velocidade e força.
/// - Tempo mínimo entre empurrões (cooldown) informado à GUI pelo RoboObserverManager.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class RoboController : MonoBehaviour
{
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int MotionSpeedHash = Animator.StringToHash("MotionSpeed");
    private static readonly int GroundedHash = Animator.StringToHash("Grounded");
    private static readonly int FreeFallHash = Animator.StringToHash("FreeFall");

    public static readonly List<RoboController> All = new List<RoboController>();

    [Header("Definição do robô (ScriptableObject)")]
    public RoboData data;

    [Header("Estado (preenchido pelo MatchManager)")]
    public int playerIndex;

    private CharacterController characterController;
    private Animator animator;
    private RoboGameConfig config;
    private InputActionAsset actions;
    private InputAction moveAction;
    private InputAction pushAction;

    private Vector3 planarVelocity;
    private Vector3 knockVelocity;
    private float verticalVelocity;

    private float cooldownTimer;
    private int coins;
    private bool controlsEnabled;
    private Transform model;
    private Coroutine punchRoutine;

    public int Coins => coins;
    public float CooldownFill => data != null ? Mathf.Clamp01(cooldownTimer / data.cooldown) : 1f;

    public float CurrentSpeed
    {
        get
        {
            int counted = Mathf.Min(coins, config != null ? config.maxCoinsCounted : 10);
            float bonus = config != null ? config.speedBonusPerCoin : 0.06f;
            return data.moveSpeed * (1f + counted * bonus);
        }
    }

    private float CoinForceMultiplier
    {
        get
        {
            int counted = Mathf.Min(coins, config != null ? config.maxCoinsCounted : 10);
            float bonus = config != null ? config.pushBonusPerCoin : 0.05f;
            return 1f + counted * bonus;
        }
    }

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        model = transform.childCount > 0 ? transform.GetChild(0) : null;
    }

    private void OnEnable()
    {
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    private void OnDestroy()
    {
        if (actions != null)
        {
            actions.Disable();
            Destroy(actions);
        }
    }

    /// <summary>Configura o robô: jogador dono, RoboData, cor e controles.</summary>
    public void Setup(int player, RoboData robotData, bool secondaryColor, RoboGameConfig gameConfig, InputActionAsset playerActions)
    {
        playerIndex = player;
        data = robotData;
        config = gameConfig;
        actions = playerActions;

        if (actions != null)
        {
            try
            {
                RoboInputRouter.EnableMap(actions, RoboInputRouter.GameplayMap);
                InputActionMap map = actions.FindActionMap(RoboInputRouter.GameplayMap, true);
                moveAction = map.FindAction("Mover", true);
                pushAction = map.FindAction("Empurrar", true);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[RoboController] Erro no Action Map do jogador " + (player + 1) + ": " + ex.Message);
            }
        }

        // O tamanho do robô é a escala do objeto (o CharacterController acompanha).
        transform.localScale = Vector3.one * data.size;

        ApplyColor(data.GetColor(secondaryColor));
        CreateMarker();
    }

    public void SetControlsEnabled(bool value)
    {
        controlsEnabled = value;
    }

    /// <summary>Posiciona o robô para um novo round e zera moedas, velocidades e recarga.</summary>
    public void ResetForRound(Vector3 position, float yaw)
    {
        characterController.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        characterController.enabled = true;

        planarVelocity = Vector3.zero;
        knockVelocity = Vector3.zero;
        verticalVelocity = 0f;
        coins = 0;
        cooldownTimer = data.cooldown; // começa com a barra cheia

        RoboObserverManager.NotifyCoinsChanged(playerIndex, coins);
        RoboObserverManager.NotifyCooldownChanged(playerIndex, 1f);
    }

    public void CollectCoin()
    {
        coins++;
        RoboObserverManager.NotifyCoinsChanged(playerIndex, coins);
    }

    private void Update()
    {
        if (data == null || config == null)
        {
            return;
        }

        UpdateCooldown();
        HandleMovement();

        if (controlsEnabled && PressedPush())
        {
            TryPush();
        }
    }

    // ---- Eventos que as animações do Starter Assets chamam (passos/pouso). Vazios de propósito. ----
    private void OnFootstep(AnimationEvent animationEvent) { }
    private void OnLand(AnimationEvent animationEvent) { }

    // ---- Controles: Action Map "Jogo" + teclado direto como reserva ----

    private Vector2 ReadMove()
    {
        Vector2 value = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        Keyboard kb = Keyboard.current;

        if (kb != null)
        {
            Vector2 keys = Vector2.zero;

            if (playerIndex == 0)
            {
                if (kb.wKey.isPressed) keys.y += 1f;
                if (kb.sKey.isPressed) keys.y -= 1f;
                if (kb.dKey.isPressed) keys.x += 1f;
                if (kb.aKey.isPressed) keys.x -= 1f;
            }
            else
            {
                if (kb.upArrowKey.isPressed) keys.y += 1f;
                if (kb.downArrowKey.isPressed) keys.y -= 1f;
                if (kb.rightArrowKey.isPressed) keys.x += 1f;
                if (kb.leftArrowKey.isPressed) keys.x -= 1f;
            }

            if (keys.sqrMagnitude > value.sqrMagnitude)
            {
                value = keys;
            }
        }

        return Vector2.ClampMagnitude(value, 1f);
    }

    private bool PressedPush()
    {
        bool action = pushAction != null && pushAction.WasPressedThisFrame();
        Keyboard kb = Keyboard.current;

        if (kb == null)
        {
            return action;
        }

        return action || (playerIndex == 0
            ? kb.spaceKey.wasPressedThisFrame
            : kb.rightCtrlKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
    }

    private void UpdateCooldown()
    {
        if (cooldownTimer >= data.cooldown)
        {
            return;
        }

        cooldownTimer = Mathf.Min(data.cooldown, cooldownTimer + Time.deltaTime);
        RoboObserverManager.NotifyCooldownChanged(playerIndex, CooldownFill);
    }

    private void HandleMovement()
    {
        float dt = Time.deltaTime;
        bool grounded = characterController.isGrounded;

        Vector2 input = controlsEnabled ? ReadMove() : Vector2.zero;
        Vector3 direction = new Vector3(input.x, 0f, input.y);

        if (direction.sqrMagnitude > 1f)
        {
            direction.Normalize();
        }

        // Aceleração (menor no ar)
        float acceleration = config.groundAcceleration * (grounded ? 1f : config.airControl);
        planarVelocity = Vector3.MoveTowards(planarVelocity, direction * CurrentSpeed, acceleration * dt);

        // Velocidade do empurrão: atrito no chão, pouco arrasto no ar
        if (grounded)
        {
            knockVelocity = Vector3.MoveTowards(knockVelocity, Vector3.zero, config.groundFriction * dt);
        }
        else
        {
            knockVelocity *= Mathf.Max(0f, 1f - config.airDrag * dt);
        }

        // Gravidade
        if (grounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += config.gravity * dt;

        Vector3 velocity = planarVelocity + knockVelocity + Vector3.up * verticalVelocity;
        characterController.Move(velocity * dt);

        // Vira o robô para onde ele anda
        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, 720f * dt);
        }

        UpdateAnimator(grounded);
    }

    private void UpdateAnimator(bool grounded)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return;
        }

        animator.SetFloat(SpeedHash, planarVelocity.magnitude);
        animator.SetFloat(MotionSpeedHash, 1f);
        animator.SetBool(GroundedHash, grounded);
        animator.SetBool(FreeFallHash, !grounded && verticalVelocity < -2f);
    }

    private void TryPush()
    {
        if (cooldownTimer < data.cooldown)
        {
            return; // barra ainda não está cheia
        }

        // Usou a força: a barra esvazia e começa a encher devagar.
        cooldownTimer = 0f;
        RoboObserverManager.NotifyCooldownChanged(playerIndex, 0f);

        if (punchRoutine != null)
        {
            StopCoroutine(punchRoutine);
        }

        punchRoutine = StartCoroutine(PunchEffect());

        RoboController target = FindOpponent();

        if (target == null)
        {
            return;
        }

        Vector3 toTarget = target.transform.position - transform.position;
        toTarget.y = 0f;

        float reach = data.pushRange * transform.localScale.x;
        float distance = toTarget.magnitude;

        if (distance > reach)
        {
            return; // longe demais: errou o golpe
        }

        // Quanto mais perto (1 = colado), maior o fator de força.
        float closeness = 1f - Mathf.Clamp01(distance / reach);
        float proximityFactor = Mathf.Lerp(config.minProximityFactor, config.maxProximityFactor, closeness);

        float power = config.baseKnockSpeed * data.pushForce * proximityFactor * CoinForceMultiplier;

        // Direção em que ESTE robô está olhando (para trás do oponente) + componente para cima = arco.
        Vector3 facing = transform.forward;
        facing.y = 0f;
        facing.Normalize();

        target.ReceiveKnockback(facing, power, config.launchAngle);
    }

    private RoboController FindOpponent()
    {
        RoboController best = null;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < All.Count; i++)
        {
            RoboController other = All[i];

            if (other == this)
            {
                continue;
            }

            float distance = (other.transform.position - transform.position).sqrMagnitude;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = other;
            }
        }

        return best;
    }

    /// <summary>Lança este robô em arco: horizontal na direção dada e vertical para cima.</summary>
    public void ReceiveKnockback(Vector3 horizontalDirection, float power, float angleDegrees)
    {
        float finalPower = power / Mathf.Max(0.1f, data.resistance);
        float angle = angleDegrees * Mathf.Deg2Rad;

        planarVelocity = Vector3.zero;
        knockVelocity = horizontalDirection * (finalPower * Mathf.Cos(angle));
        verticalVelocity = finalPower * Mathf.Sin(angle);
    }

    private IEnumerator PunchEffect()
    {
        if (model == null)
        {
            yield break;
        }

        const float duration = 0.22f;
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;
            float t = time / duration;
            float scale = 1f + 0.3f * Mathf.Sin(t * Mathf.PI);
            model.localScale = Vector3.one * scale;
            yield return null;
        }

        model.localScale = Vector3.one;
    }

    private void ApplyColor(Color color)
    {
        RoboVisuals.Tint(gameObject, color);
    }

    /// <summary>Bolinha acima da cabeça (vermelha = jogador 1, azul = jogador 2) para saber quem é quem.</summary>
    private void CreateMarker()
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = "Marcador_Jogador" + (playerIndex + 1);
        marker.transform.SetParent(transform, false);
        marker.transform.localPosition = new Vector3(0f, 2.25f, 0f);
        marker.transform.localScale = Vector3.one * 0.3f;

        Collider markerCollider = marker.GetComponent<Collider>();

        if (markerCollider != null)
        {
            Destroy(markerCollider);
        }

        Color color = playerIndex == 0 ? new Color(1f, 0.25f, 0.25f) : new Color(0.25f, 0.55f, 1f);
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        block.SetColor("_Color", color);
        marker.GetComponent<Renderer>().SetPropertyBlock(block);
    }
}
