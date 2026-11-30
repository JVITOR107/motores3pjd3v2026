using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Fica no Player. Guarda as moedas e estrelas coletadas, deixa o jogador mais rápido
/// a cada moeda e avisa o resto do jogo pelo canal do PlayerObserverManager.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("Velocidade por moeda")]
    [Tooltip("Quanto o multiplicador de velocidade aumenta a cada moeda coletada")]
    [SerializeField] private float speedBonusPerCoin = 0.1f;

    [Tooltip("Limite do multiplicador de velocidade")]
    [SerializeField] private float maxSpeedMultiplier = 3f;

    private int coins;
    private int stars;
    private PlayerInput playerInput;
    private ThirdPersonController movement;

    public int Coins => coins;
    public int Stars => stars;

    /// <summary>Índice do jogador (0 = Jogador 1, 1 = Jogador 2), definido pelo PlayerInput.</summary>
    public int PlayerIndex => playerInput != null ? playerInput.playerIndex : 0;

    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        movement = GetComponent<ThirdPersonController>();
    }

    public void CollectCoin()
    {
        coins++;

        if (movement != null)
        {
            movement.SpeedMultiplier = Mathf.Min(1f + coins * speedBonusPerCoin, maxSpeedMultiplier);
        }

        Debug.Log("[PlayerController] Jogador " + (PlayerIndex + 1) + " moedas: " + coins);

        PlayerObserverManager.NotifyCoinCollected(PlayerIndex, coins);
    }

    public void CollectStar()
    {
        stars++;

        Debug.Log("[PlayerController] Jogador " + (PlayerIndex + 1) + " estrelas: " + stars);

        PlayerObserverManager.NotifyStarCollected(PlayerIndex, stars);
    }
}
