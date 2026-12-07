using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Configuração geral do Guerra de Robôs (ScriptableObject carregado de Assets/Resources).
/// Centraliza as referências (Input Actions, robôs, prefabs) e os números de balanceamento,
/// assim as cenas ficam simples e tudo pode ser ajustado em um único lugar.
/// </summary>
[CreateAssetMenu(fileName = "RoboGameConfig", menuName = "Guerra de Robos/Configuracao do jogo", order = 1)]
public class RoboGameConfig : ScriptableObject
{
    public const string ResourcePath = "RoboGameConfig";

    [Header("Referências")]
    public InputActionAsset inputActions;
    public RoboData[] robots;
    public GameObject roboPrefab;
    public GameObject previewPrefab;
    public GameObject coinPrefab;

    [Header("Nomes das cenas")]
    public string selectionScene = "SelecaoRobos";
    public string arenaScene = "Arena_Robos";
    public string guiScene = "GUI_Arena";
    public string victoryScene = "Vitoria";

    [Header("Partida")]
    public int roundsToWin = 2;
    public float countdownSeconds = 3f;
    public float roundEndSeconds = 2.5f;
    [Tooltip("Se o robô cair abaixo dessa altura, ele foi jogado para fora do cenário.")]
    public float fallY = -5f;

    [Header("Empurrão")]
    [Tooltip("Velocidade de lançamento base (m/s) com força 1 e sem moedas.")]
    public float baseKnockSpeed = 12f;
    [Range(20f, 70f)] public float launchAngle = 45f;
    [Range(0f, 1f)] public float minProximityFactor = 0.7f;
    public float maxProximityFactor = 1.3f;

    [Header("Moedas")]
    public float speedBonusPerCoin = 0.06f;
    public float pushBonusPerCoin = 0.05f;
    public int maxCoinsCounted = 10;
    public float coinSpawnInterval = 2.5f;
    public int maxCoinsOnField = 8;

    [Header("Física dos robôs")]
    public float gravity = -22f;
    public float groundAcceleration = 45f;
    [Range(0f, 1f)] public float airControl = 0.35f;
    public float groundFriction = 14f;
    public float airDrag = 0.15f;

    public RoboData GetRobot(int index)
    {
        if (robots == null || robots.Length == 0)
        {
            return null;
        }

        return robots[Mathf.Clamp(index, 0, robots.Length - 1)];
    }
}
