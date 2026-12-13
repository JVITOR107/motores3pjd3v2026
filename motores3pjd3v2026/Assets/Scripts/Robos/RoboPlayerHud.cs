using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD de um jogador na cena GUI_Arena: barra de recarga do empurrão, moedas e rounds vencidos.
/// Só escuta o RoboObserverManager (não conhece o robô).
/// </summary>
public class RoboPlayerHud : MonoBehaviour
{
    [SerializeField] private int playerIndex;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text winsText;
    [Tooltip("Mostra quanto as moedas aumentaram a velocidade e a força.")]
    [SerializeField] private TMP_Text bonusText;
    [Tooltip("Retângulo que enche da esquerda para a direita (ancora máxima X = preenchimento).")]
    [SerializeField] private RectTransform cooldownFill;
    [SerializeField] private Image cooldownFillImage;
    [SerializeField] private Color chargingColor = new Color(1f, 0.55f, 0.1f, 1f);
    [SerializeField] private Color readyColor = new Color(0.3f, 1f, 0.4f, 1f);

    private void OnEnable()
    {
        RoboObserverManager.OnCoinsChanged += HandleCoins;
        RoboObserverManager.OnCooldownChanged += HandleCooldown;
        RoboObserverManager.OnRoundWinsChanged += HandleWins;
    }

    private void OnDisable()
    {
        RoboObserverManager.OnCoinsChanged -= HandleCoins;
        RoboObserverManager.OnCooldownChanged -= HandleCooldown;
        RoboObserverManager.OnRoundWinsChanged -= HandleWins;
    }

    private void Start()
    {
        RoboSession session = RoboSession.Instance;
        RoboData data = session.GetRobotOf(playerIndex);

        titleText.text = "JOGADOR " + (playerIndex + 1) + (data != null ? " - " + data.displayName : string.Empty);
        HandleCoins(playerIndex, 0);
        HandleWins(playerIndex, session.roundWins[playerIndex]);
        HandleCooldown(playerIndex, 1f);
    }

    private void HandleCoins(int player, int coins)
    {
        if (player != playerIndex)
        {
            return;
        }

        coinsText.text = "Moedas: " + coins;

        if (bonusText != null)
        {
            RoboGameConfig config = RoboSession.Instance.Config;
            int counted = config != null ? Mathf.Min(coins, config.maxCoinsCounted) : coins;
            float speed = counted * (config != null ? config.speedBonusPerCoin : 0.06f) * 100f;
            float push = counted * (config != null ? config.pushBonusPerCoin : 0.05f) * 100f;

            bonusText.text = "Velocidade +" + speed.ToString("0") + "%   Força +" + push.ToString("0") + "%";
        }
    }

    private void HandleWins(int player, int wins)
    {
        if (player == playerIndex)
        {
            winsText.text = "Rounds ganhos: " + wins;
        }
    }

    private void HandleCooldown(int player, float fill)
    {
        if (player != playerIndex)
        {
            return;
        }

        cooldownFill.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);

        if (cooldownFillImage != null)
        {
            cooldownFillImage.color = fill >= 1f ? readyColor : chargingColor;
        }
    }
}
