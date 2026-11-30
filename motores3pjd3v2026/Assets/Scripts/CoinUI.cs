using TMPro;
using UnityEngine;

/// <summary>
/// Controla o texto de moedas da cena GUI.
/// Escuta o canal OnCoinCollected do PlayerObserverManager e atualiza o valor exibido.
/// </summary>
public class CoinUI : MonoBehaviour
{
    [SerializeField]
    private TMP_Text coinText;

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
        UpdateCoins(0);
    }

    private void UpdateCoins(int amount)
    {
        if (coinText != null)
        {
            coinText.text = "Moedas: " + amount;
        }
    }
}
