using System;
using UnityEngine;

/// <summary>
/// Static Event Manager (padrão Observer) do jogador.
/// Contém o canal de comunicação das moedas:
///  - Inscrição:  PlayerObserverManager.OnCoinCollected += Metodo;  (e -= para sair)
///  - Disparo:    PlayerObserverManager.NotifyCoinCollected(total);
/// Quem dispara (PlayerController) e quem escuta (CoinUI) não se conhecem.
/// </summary>
public static class PlayerObserverManager
{
    /// <summary>Canal das moedas. O valor enviado é o total de moedas do jogador.</summary>
    public static event Action<int> OnCoinCollected;

    /// <summary>Dispara o canal avisando todos os inscritos.</summary>
    public static void NotifyCoinCollected(int totalCoins)
    {
        OnCoinCollected?.Invoke(totalCoins);
    }

    // Limpa os inscritos ao iniciar o Play (evita "lixo" entre execuções
    // quando o Domain Reload está desativado nas configurações do editor).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        OnCoinCollected = null;
    }
}
