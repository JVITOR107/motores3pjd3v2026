using TMPro;
using UnityEngine;

/// <summary>
/// Mostrador de moedas de um jogador na cena GUI. Escuta o canal OnCoinCollected do
/// PlayerObserverManager e atualiza o texto quando o jogador indicado em playerIndex
/// (0 = Jogador 1, 1 = Jogador 2) coleta uma moeda.
/// </summary>
public class CoinUI : MonoBehaviour
{
    [SerializeField] private int playerIndex;
    [SerializeField] private TMP_Text coinText;

    private void OnEnable()
    {
        PlayerObserverManager.OnCoinCollected += UpdateCoins;
    }

    private void OnDisable()
    {
        PlayerObserverManager.OnCoinCollected -= UpdateCoins;
    }

    private void Start()
    {
        UpdateCoins(playerIndex, 0);
    }

    private void UpdateCoins(int index, int amount)
    {
        if (index == playerIndex && coinText != null)
        {
            coinText.text = "Moedas: " + amount;
        }
    }
}
