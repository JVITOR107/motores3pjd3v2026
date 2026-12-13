using UnityEngine;

/// <summary>
/// Singleton que guarda os dados da partida entre as cenas (Seleção -> Arena -> Vitória):
/// qual robô e cor cada jogador escolheu, rounds vencidos e o vencedor.
/// É criado sozinho no primeiro acesso e não é destruído ao trocar de cena.
/// </summary>
public class RoboSession : MonoBehaviour
{
    public const int PlayerCount = 2;

    private static RoboSession instance;

    public static RoboSession Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("RoboSession");
                instance = go.AddComponent<RoboSession>();
            }

            return instance;
        }
    }

    private RoboGameConfig config;

    public readonly int[] selectedRobot = new int[PlayerCount];
    public readonly bool[] useSecondaryColor = new bool[PlayerCount];
    public readonly int[] roundWins = new int[PlayerCount];
    public int winner = -1;

    public RoboGameConfig Config
    {
        get
        {
            if (config == null)
            {
                config = Resources.Load<RoboGameConfig>(RoboGameConfig.ResourcePath);

                if (config == null)
                {
                    Debug.LogError("[RoboSession] Não achei Assets/Resources/RoboGameConfig.asset!");
                }
            }

            return config;
        }
    }

    /// <summary>Permite que uma cena entregue a configuração diretamente (sem depender de Resources).</summary>
    public void SetConfig(RoboGameConfig value)
    {
        if (value != null)
        {
            config = value;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    public RoboData GetRobotOf(int player)
    {
        return Config != null ? Config.GetRobot(selectedRobot[player]) : null;
    }

    public Color GetColorOf(int player)
    {
        RoboData data = GetRobotOf(player);
        return data != null ? data.GetColor(useSecondaryColor[player]) : Color.white;
    }

    public void ResetMatch()
    {
        for (int i = 0; i < PlayerCount; i++)
        {
            roundWins[i] = 0;
        }

        winner = -1;
    }
}
