using UnityEngine;

/// <summary>
/// Define um tipo de robô (ScriptableObject). Cada asset RoboData é um robô diferente
/// que pode ser escolhido na tela de seleção e encaixado no campo "data" do RoboController.
/// Criar novos: botão direito na aba Project > Create > Guerra de Robos > Robo.
/// </summary>
[CreateAssetMenu(fileName = "Robo_Novo", menuName = "Guerra de Robos/Robo", order = 0)]
public class RoboData : ScriptableObject
{
    [Header("Identidade")]
    public string displayName = "Robô";
    [TextArea] public string description = "Robô equilibrado.";

    [Header("Cores (a secundária é usada quando os dois jogadores escolhem o mesmo robô)")]
    public Color primaryColor = Color.white;
    public Color secondaryColor = Color.gray;
    public string primaryColorName = "Primária";
    public string secondaryColorName = "Secundária";

    [Header("Status")]
    [Tooltip("Escala do robô (1 = tamanho normal). Robôs maiores são mais fáceis de acertar.")]
    [Min(0.4f)] public float size = 1f;

    [Tooltip("Velocidade inicial de movimento (m/s), antes das moedas.")]
    [Min(0.5f)] public float moveSpeed = 5f;

    [Tooltip("Multiplicador da força do empurrão.")]
    [Min(0.1f)] public float pushForce = 1f;

    [Tooltip("Resistência ao empurrão: divide a força recebida. Maior = voa menos.")]
    [Min(0.1f)] public float resistance = 1f;

    [Tooltip("Tempo mínimo (s) entre dois usos do empurrão.")]
    [Min(0.2f)] public float cooldown = 3f;

    [Tooltip("Alcance do empurrão (m): distância máxima até o oponente.")]
    [Min(0.5f)] public float pushRange = 3f;

    public Color GetColor(bool secondary)
    {
        return secondary ? secondaryColor : primaryColor;
    }

    public string GetColorName(bool secondary)
    {
        return secondary ? secondaryColorName : primaryColorName;
    }
}
