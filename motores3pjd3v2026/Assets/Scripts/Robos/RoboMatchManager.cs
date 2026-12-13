using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton da cena de Arena. Cria os dois robôs, controla a contagem, detecta quem caiu
/// da arena, conta os rounds (melhor de 3) e leva para a cena de Vitória.
/// Avisa a GUI somente pelo RoboObserverManager.
/// </summary>
public class RoboMatchManager : MonoBehaviour
{
    public static RoboMatchManager Instance { get; private set; }

    [Header("Posições iniciais (jogador 1 / jogador 2)")]
    [SerializeField] private Vector3[] spawnPositions = { new Vector3(-5f, 0.1f, 0f), new Vector3(5f, 0.1f, 0f) };
    [SerializeField] private float[] spawnYaw = { 90f, -90f };

    [SerializeField] private RoboCoinSpawner coinSpawner;

    [Header("Configuração (se vazio, usa a da sessão / Resources)")]
    [SerializeField] private RoboGameConfig gameConfig;

    [Header("Robôs já colocados na cena (se vazio, são criados a partir do prefab)")]
    [SerializeField] private RoboController[] sceneRobots = new RoboController[RoboSession.PlayerCount];

    private RoboGameConfig config;
    private RoboSession session;
    private readonly RoboController[] robots = new RoboController[RoboSession.PlayerCount];

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        session = RoboSession.Instance;
        session.SetConfig(gameConfig);
        config = session.Config;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private IEnumerator Start()
    {
        Debug.Log("[RoboMatchManager] Iniciando a arena.");

        string error = null;

        try
        {
            if (config == null)
            {
                throw new System.Exception("RoboGameConfig não encontrado.");
            }

            session.ResetMatch();
            SpawnRobots();
        }
        catch (System.Exception ex)
        {
            error = ex.Message;
            Debug.LogException(ex);
        }

        // Espera a cena GUI_Arena (carregada de forma aditiva pelo GameManager) ficar pronta.
        float waited = 0f;

        while (!SceneManager.GetSceneByName(config.guiScene).isLoaded && waited < 5f)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return null;

        if (error != null)
        {
            RoboObserverManager.NotifyBanner("ERRO: " + error);
            yield break;
        }

        for (int i = 0; i < RoboSession.PlayerCount; i++)
        {
            RoboObserverManager.NotifyRoundWinsChanged(i, 0);
        }

        yield return RunMatch();
    }

    private void SpawnRobots()
    {
        for (int i = 0; i < RoboSession.PlayerCount; i++)
        {
            RoboController robot = sceneRobots != null && i < sceneRobots.Length ? sceneRobots[i] : null;

            if (robot == null)
            {
                if (config.roboPrefab == null)
                {
                    throw new System.Exception("Prefab do robô não definido no RoboGameConfig.");
                }

                robot = Instantiate(config.roboPrefab, spawnPositions[i], Quaternion.Euler(0f, spawnYaw[i], 0f)).GetComponent<RoboController>();
            }

            robot.gameObject.name = "Robo_Jogador" + (i + 1);
            robot.gameObject.SetActive(true);

            RoboData data = session.GetRobotOf(i);

            if (data == null)
            {
                data = robot.data; // usa o RoboData que já está no prefab
            }

            InputActionAsset actions = null;

            if (config.inputActions != null)
            {
                try
                {
                    actions = RoboInputRouter.CreateForPlayer(config.inputActions, i);
                }
                catch (System.Exception ex)
                {
                    Debug.LogError("[RoboMatchManager] Erro no input do jogador " + (i + 1) + ": " + ex.Message);
                }
            }

            robot.Setup(i, data, session.useSecondaryColor[i], config, actions);
            robot.SetControlsEnabled(false);
            robots[i] = robot;
        }
    }

    private IEnumerator RunMatch()
    {
        int round = 1;

        while (true)
        {
            // ---- Preparação do round ----
            coinSpawner.StopSpawning();
            coinSpawner.ClearCoins();

            for (int i = 0; i < robots.Length; i++)
            {
                robots[i].SetControlsEnabled(false);
                robots[i].ResetForRound(spawnPositions[i], spawnYaw[i]);
            }

            RoboObserverManager.NotifyRoundStarted(round);

            // ---- Contagem regressiva ----
            for (int s = Mathf.CeilToInt(config.countdownSeconds); s > 0; s--)
            {
                RoboObserverManager.NotifyBanner(s.ToString());
                yield return new WaitForSeconds(1f);
            }

            RoboObserverManager.NotifyBanner("VAI!");

            for (int i = 0; i < robots.Length; i++)
            {
                robots[i].SetControlsEnabled(true);
            }

            try
            {
                coinSpawner.StartSpawning();
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
            }

            yield return new WaitForSeconds(0.6f);
            RoboObserverManager.NotifyBanner(string.Empty);

            // ---- Round em andamento: espera alguém cair da arena ----
            int loser = -1;

            while (loser < 0)
            {
                for (int i = 0; i < robots.Length; i++)
                {
                    if (robots[i].transform.position.y < config.fallY)
                    {
                        loser = i;
                        break;
                    }
                }

                yield return null;
            }

            // ---- Fim do round ----
            coinSpawner.StopSpawning();

            for (int i = 0; i < robots.Length; i++)
            {
                robots[i].SetControlsEnabled(false);
            }

            int winner = 1 - loser;
            session.roundWins[winner]++;

            RoboObserverManager.NotifyRoundWinsChanged(winner, session.roundWins[winner]);
            RoboObserverManager.NotifyRoundEnded(winner, round);

            if (session.roundWins[winner] >= config.roundsToWin)
            {
                session.winner = winner;
                RoboObserverManager.NotifyMatchEnded(winner);
                RoboObserverManager.NotifyBanner("Jogador " + (winner + 1) + " venceu a partida!");

                yield return new WaitForSeconds(config.roundEndSeconds + 0.5f);

                LoadScene(config.victoryScene);
                yield break;
            }

            RoboObserverManager.NotifyBanner("Jogador " + (winner + 1) + " venceu o round!");
            yield return new WaitForSeconds(config.roundEndSeconds);

            round++;
        }
    }

    private static void LoadScene(string sceneName)
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadScene(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }
}
