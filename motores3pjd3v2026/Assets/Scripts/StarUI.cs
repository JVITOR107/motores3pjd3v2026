using TMPro;
using UnityEngine;

/// <summary>
/// Mostrador de estrelas de um jogador na cena GUI. Escuta o canal OnStarCollected do
/// PlayerObserverManager. Quem tiver mais estrelas no final vence a partida.
/// </summary>
public class StarUI : MonoBehaviour
{
    [SerializeField] private int playerIndex;
    [SerializeField] private TMP_Text starText;

    private void OnEnable()
    {
        PlayerObserverManager.OnStarCollected += UpdateStars;
    }

    private void OnDisable()
    {
        PlayerObserverManager.OnStarCollected -= UpdateStars;
    }

    private void Start()
    {
        UpdateStars(playerIndex, 0);
    }

    private void UpdateStars(int index, int amount)
    {
        if (index == playerIndex && starText != null)
        {
            starText.text = "Estrelas: " + amount;
        }
    }
}
