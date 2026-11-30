using System;
using UnityEngine;

/// <summary>
/// Static Event Manager (padrão Observer) dos jogadores.
/// Quem dispara (PlayerController, MatchManager) e quem escuta (HUD, WinnerUI, MatchManager)
/// não se conhecem: só conhecem os canais desta classe.
///
/// Inscrição:  PlayerObserverManager.OnCoinCollected += Metodo;  (e -= para sair)
/// Disparo:    PlayerObserverManager.NotifyCoinCollected(indiceDoJogador, total);
/// </summary>
public static class PlayerObserverManager
{
    /// <summary>Canal das moedas. (índice do jogador, total de moedas dele)</summary>
    public static event Action<int, int> OnCoinCollected;

    /// <summary>Canal das estrelas. (índice do jogador, total de estrelas dele)</summary>
    public static event Action<int, int> OnStarCollected;

    /// <summary>Canal do fim de jogo. (índice do vencedor, ou -1 em caso de empate)</summary>
    public static event Action<int> OnGameFinished;

    public static void NotifyCoinCollected(int playerIndex, int totalCoins)
    {
        OnCoinCollected?.Invoke(playerIndex, totalCoins);
    }

    public static void NotifyStarCollected(int playerIndex, int totalStars)
    {
        OnStarCollected?.Invoke(playerIndex, totalStars);
    }

    public static void NotifyGameFinished(int winnerIndex)
    {
        OnGameFinished?.Invoke(winnerIndex);
    }

    // Limpa os inscritos ao iniciar o Play (evita "lixo" entre execuções
    // quando o Domain Reload está desativado nas configurações do editor).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        OnCoinCollected = null;
        OnStarCollected = null;
        OnGameFinished = null;
    }
}
