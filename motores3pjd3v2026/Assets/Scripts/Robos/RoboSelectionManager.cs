using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tela de seleção de robôs. Cada jogador navega (esquerda/direita) entre os assets RoboData,
/// confirma, e quando os dois confirmam a partida começa.
/// Se os dois escolherem o mesmo robô, o jogador 2 recebe automaticamente a cor secundária.
/// Usa o Action Map "Selecao" do Input Action asset.
/// </summary>
public class RoboSelectionManager : MonoBehaviour
{
    [System.Serializable]
    public class PanelRefs
    {
        public TMP_Text nameText;
        public TMP_Text descriptionText;
        public TMP_Text statsText;
        public TMP_Text colorText;
        public TMP_Text statusText;
        public Image swatch;
    }

    [Header("Configuração (se vazio, carrega de Resources/RoboGameConfig)")]
    [SerializeField] private RoboGameConfig config;

    [Header("UI")]
    [SerializeField] private PanelRefs[] panels = new PanelRefs[RoboSession.PlayerCount];
    [SerializeField] private TMP_Text bannerText;

    [Header("Robôs de exibição (já colocados na cena; se vazio, são criados)")]
    [SerializeField] private GameObject[] previewObjects = new GameObject[RoboSession.PlayerCount];
    [SerializeField] private Vector3[] previewPositions = { new Vector3(-3f, 0.65f, 0f), new Vector3(3f, 0.65f, 0f) };
    [SerializeField] private float previewSpinSpeed = 35f;

    private RoboSession session;
    private bool ready;

    private readonly InputActionAsset[] inputs = new InputActionAsset[RoboSession.PlayerCount];
    private readonly InputAction[] navigate = new InputAction[RoboSession.PlayerCount];
    private readonly InputAction[] confirm = new InputAction[RoboSession.PlayerCount];
    private readonly InputAction[] cancel = new InputAction[RoboSession.PlayerCount];

    private readonly GameObject[] previews = new GameObject[RoboSession.PlayerCount];
    private readonly int[] lastDirection = new int[RoboSession.PlayerCount];
    private readonly bool[] confirmed = new bool[RoboSession.PlayerCount];
    private bool starting;

    private void Start()
    {
        Debug.Log("[RoboSelectionManager] Iniciando tela de seleção.");

        try
        {
            Setup();
            ready = true;
        }
        catch (System.Exception ex)
        {
            ShowError(ex.Message);
            Debug.LogException(ex);
        }
    }

    private void Setup()
    {
        session = RoboSession.Instance;
        session.SetConfig(config);
        config = session.Config;

        if (config == null)
        {
            throw new System.Exception("RoboGameConfig não encontrado (Assets/Resources/RoboGameConfig.asset).");
        }

        if (config.robots == null || config.robots.Length == 0 || config.robots[0] == null)
        {
            throw new System.Exception("Nenhum RoboData na lista 'robots' do RoboGameConfig.");
        }

        session.ResetMatch();

        // 1) Robôs de exibição primeiro (aparecem mesmo que o input falhe).
        for (int i = 0; i < RoboSession.PlayerCount; i++)
        {
            session.selectedRobot[i] = Mathf.Clamp(session.selectedRobot[i], 0, config.robots.Length - 1);
            previews[i] = GetOrCreatePreview(i);
        }

        // 2) Controles pelo Action Map "Selecao".
        for (int i = 0; i < RoboSession.PlayerCount; i++)
        {
            if (config.inputActions == null)
            {
                Debug.LogWarning("[RoboSelectionManager] inputActions vazio no RoboGameConfig; usando só o teclado.");
                break;
            }

            try
            {
                inputs[i] = RoboInputRouter.CreateForPlayer(config.inputActions, i);
                RoboInputRouter.EnableMap(inputs[i], RoboInputRouter.SelectionMap);

                InputActionMap map = inputs[i].FindActionMap(RoboInputRouter.SelectionMap, true);
                navigate[i] = map.FindAction("Navegar", true);
                confirm[i] = map.FindAction("Confirmar", true);
                cancel[i] = map.FindAction("Voltar", true);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[RoboSelectionManager] Erro ao configurar o input do jogador " + (i + 1) + ": " + ex);
            }
        }

        if (bannerText != null)
        {
            bannerText.text = string.Empty;
        }

        RefreshAll();
    }

    private GameObject GetOrCreatePreview(int player)
    {
        GameObject preview = previewObjects != null && player < previewObjects.Length ? previewObjects[player] : null;

        if (preview == null && config.previewPrefab != null)
        {
            preview = Instantiate(config.previewPrefab, previewPositions[player], Quaternion.Euler(0f, 180f, 0f));
        }

        // Plano B: se não houver modelo visível, usa uma cápsula.
        if (preview == null || preview.GetComponentsInChildren<Renderer>().Length == 0)
        {
            Debug.LogWarning("[RoboSelectionManager] Robô de exibição sem modelo visível; usando uma cápsula.");

            preview = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            preview.transform.SetPositionAndRotation(previewPositions[player] + Vector3.up, Quaternion.identity);
        }

        preview.SetActive(true);
        RoboVisuals.SetIdlePose(preview);

        return preview;
    }

    private void ShowError(string message)
    {
        Debug.LogError("[RoboSelectionManager] " + message);

        if (bannerText != null)
        {
            bannerText.fontSize = 34;
            bannerText.color = new Color(1f, 0.35f, 0.35f);
            bannerText.text = "ERRO: " + message;
        }
    }

    private void OnDestroy()
    {
        for (int i = 0; i < inputs.Length; i++)
        {
            if (inputs[i] != null)
            {
                inputs[i].Disable();
                Destroy(inputs[i]);
            }
        }
    }

    private void Update()
    {
        if (!ready || starting)
        {
            return;
        }

        for (int i = 0; i < RoboSession.PlayerCount; i++)
        {
            if (previews[i] != null)
            {
                previews[i].transform.Rotate(0f, previewSpinSpeed * Time.deltaTime, 0f, Space.World);
            }

            float x = ReadHorizontal(i);
            int direction = x > 0.6f ? 1 : (x < -0.6f ? -1 : 0);

            if (!confirmed[i] && direction != 0 && direction != lastDirection[i])
            {
                ChangeRobot(i, direction);
            }

            lastDirection[i] = Mathf.Abs(x) < 0.3f ? 0 : (direction != 0 ? direction : lastDirection[i]);

            if (PressedConfirm(i) && !confirmed[i])
            {
                confirmed[i] = true;
                RefreshAll();
            }
            else if (PressedCancel(i) && confirmed[i])
            {
                confirmed[i] = false;
                RefreshAll();
            }
        }

        if (confirmed[0] && confirmed[1])
        {
            StartCoroutine(StartMatch());
        }
    }

    // ---- Leitura dos controles: Action Map "Selecao" + teclado direto como reserva ----

    private float ReadHorizontal(int player)
    {
        float x = navigate[player] != null ? navigate[player].ReadValue<Vector2>().x : 0f;
        Keyboard kb = Keyboard.current;

        if (kb != null)
        {
            if (player == 0)
            {
                if (kb.dKey.isPressed) x = 1f;
                if (kb.aKey.isPressed) x = -1f;
            }
            else
            {
                if (kb.rightArrowKey.isPressed) x = 1f;
                if (kb.leftArrowKey.isPressed) x = -1f;
            }
        }

        return x;
    }

    private bool PressedConfirm(int player)
    {
        bool action = confirm[player] != null && confirm[player].WasPressedThisFrame();
        Keyboard kb = Keyboard.current;

        if (kb == null)
        {
            return action;
        }

        return action || (player == 0
            ? kb.spaceKey.wasPressedThisFrame
            : kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
    }

    private bool PressedCancel(int player)
    {
        bool action = cancel[player] != null && cancel[player].WasPressedThisFrame();
        Keyboard kb = Keyboard.current;

        if (kb == null)
        {
            return action;
        }

        return action || (player == 0 ? kb.qKey.wasPressedThisFrame : kb.backspaceKey.wasPressedThisFrame);
    }

    private void ChangeRobot(int player, int direction)
    {
        int count = config.robots.Length;
        session.selectedRobot[player] = (session.selectedRobot[player] + direction + count) % count;
        RefreshAll();
    }

    private void RefreshAll()
    {
        // Regra da cor: se os dois escolheram o mesmo robô, o jogador 2 fica com a cor secundária.
        bool same = session.selectedRobot[0] == session.selectedRobot[1];
        session.useSecondaryColor[0] = false;
        session.useSecondaryColor[1] = same;

        for (int i = 0; i < RoboSession.PlayerCount; i++)
        {
            RefreshPanel(i);
        }
    }

    private void RefreshPanel(int player)
    {
        RoboData data = session.GetRobotOf(player);

        if (data == null)
        {
            return;
        }

        bool secondary = session.useSecondaryColor[player];
        Color color = data.GetColor(secondary);

        if (previews[player] != null)
        {
            previews[player].transform.localScale = Vector3.one * data.size;
            RoboVisuals.Tint(previews[player], color);
        }

        if (panels == null || player >= panels.Length || panels[player] == null)
        {
            return;
        }

        PanelRefs panel = panels[player];

        SetText(panel.nameText, "<  " + data.displayName + "  >");
        SetText(panel.descriptionText, data.description);
        SetText(panel.statsText,
            "Tamanho: " + data.size.ToString("0.00") + "\n" +
            "Velocidade: " + data.moveSpeed.ToString("0.0") + "\n" +
            "Força do empurrão: " + data.pushForce.ToString("0.00") + "\n" +
            "Resistência: " + data.resistance.ToString("0.00") + "\n" +
            "Recarga: " + data.cooldown.ToString("0.0") + " s\n" +
            "Alcance: " + data.pushRange.ToString("0.0") + " m");
        SetText(panel.colorText, "Cor " + (secondary ? "secundária" : "primária") + ": " + data.GetColorName(secondary));
        SetText(panel.statusText, confirmed[player] ? "PRONTO!" : "Escolhendo...");

        if (panel.swatch != null)
        {
            panel.swatch.color = color;
        }
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null)
        {
            text.text = value;
        }
    }

    private IEnumerator StartMatch()
    {
        starting = true;

        SetText(bannerText, "Começando a partida...");

        yield return new WaitForSeconds(1f);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadScene(config.arenaScene);
        }
        else
        {
            SceneManager.LoadScene(config.arenaScene);
        }
    }
}
