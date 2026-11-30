using TMPro;
using UnityEngine;

/// <summary>
/// Painel de fim de jogo da cena GUI. Fica escondido até o canal OnGameFinished
/// do PlayerObserverManager avisar quem venceu.
/// </summary>
public class WinnerUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text winnerText;

    private void OnEnable()
    {
        PlayerObserverManager.OnGameFinished += OnGameFinished;
    }

    private void OnDisable()
    {
        PlayerObserverManager.OnGameFinished -= OnGameFinished;
    }

    private void Start()
    {
        panel.SetActive(false);
    }

    private void OnGameFinished(int winnerIndex)
    {
        winnerText.text = winnerIndex < 0 ? "Empate!" : "Jogador " + (winnerIndex + 1) + " venceu!";
        panel.SetActive(true);
    }
}
