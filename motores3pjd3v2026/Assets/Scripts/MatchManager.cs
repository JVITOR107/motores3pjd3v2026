using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton da cena de Gameplay. Escuta o canal de estrelas do PlayerObserverManager,
/// descobre quando acabaram as estrelas e avisa quem venceu (mais estrelas ganha).
/// </summary>
public class MatchManager : MonoBehaviour
{
    public static MatchManager Instance { get; private set; }

    private int[] starsByPlayer = new int[2];
    private int starsRemaining;
    private bool finished;

    public bool Finished => finished;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnEnable()
    {
        PlayerObserverManager.OnStarCollected += OnStarCollected;
    }

    private void OnDisable()
    {
        PlayerObserverManager.OnStarCollected -= OnStarCollected;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        starsRemaining = FindObjectsByType<Pickup>(FindObjectsSortMode.None).Length;

        Debug.Log("[MatchManager] Estrelas na fase: " + starsRemaining);
    }

    private void Update()
    {
        if (finished && RestartPressed())
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReloadCurrentScene();
            }
            else
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
    }

    private void OnStarCollected(int playerIndex, int totalStars)
    {
        if (finished || playerIndex < 0 || playerIndex >= starsByPlayer.Length)
        {
            return;
        }

        starsByPlayer[playerIndex] = totalStars;
        starsRemaining--;

        if (starsRemaining <= 0)
        {
            FinishMatch();
        }
    }

    private void FinishMatch()
    {
        finished = true;

        int winner = -1; // -1 = empate
        if (starsByPlayer[0] > starsByPlayer[1]) winner = 0;
        else if (starsByPlayer[1] > starsByPlayer[0]) winner = 1;

        Debug.Log("[MatchManager] Fim de jogo. Vencedor: " + (winner < 0 ? "empate" : "Jogador " + (winner + 1)));

        // Congela os jogadores para a tela de vitória.
        if (LocalMultiplayerManager.Instance != null)
        {
            foreach (PlayerInput player in LocalMultiplayerManager.Instance.Players)
            {
                player.DeactivateInput();
            }
        }

        PlayerObserverManager.NotifyGameFinished(winner);
    }

    private static bool RestartPressed()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            return true;
        }

        foreach (Gamepad gamepad in Gamepad.all)
        {
            if (gamepad.startButton.wasPressedThisFrame)
            {
                return true;
            }
        }

        return false;
    }
}
