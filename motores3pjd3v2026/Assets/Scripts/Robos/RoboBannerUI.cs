using TMPro;
using UnityEngine;

/// <summary>Texto do centro da tela (contagem regressiva, vencedor do round) e número do round.</summary>
public class RoboBannerUI : MonoBehaviour
{
    [SerializeField] private TMP_Text bannerText;
    [SerializeField] private TMP_Text roundText;

    private void OnEnable()
    {
        RoboObserverManager.OnBanner += HandleBanner;
        RoboObserverManager.OnRoundStarted += HandleRoundStarted;
    }

    private void OnDisable()
    {
        RoboObserverManager.OnBanner -= HandleBanner;
        RoboObserverManager.OnRoundStarted -= HandleRoundStarted;
    }

    private void Start()
    {
        bannerText.text = string.Empty;
        roundText.text = "ROUND 1";
    }

    private void HandleBanner(string text)
    {
        bannerText.text = text;
    }

    private void HandleRoundStarted(int round)
    {
        roundText.text = "ROUND " + round;
    }
}
