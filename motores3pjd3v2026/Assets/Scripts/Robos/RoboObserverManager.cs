using System;
using UnityEngine;

/// <summary>
/// Padrão Observer (Static Event Manager) do Guerra de Robôs.
/// Quem produz o evento (robôs, MatchManager) chama Notify...; quem mostra (GUI) se inscreve.
/// Assim a cena de GUI não conhece o gameplay e vice-versa.
/// </summary>
public static class RoboObserverManager
{
    /// <summary>(jogador, moedas)</summary>
    public static event Action<int, int> OnCoinsChanged;

    /// <summary>(jogador, preenchimento 0..1 da barra de recarga)</summary>
    public static event Action<int, float> OnCooldownChanged;

    /// <summary>(jogador, rounds vencidos)</summary>
    public static event Action<int, int> OnRoundWinsChanged;

    /// <summary>(número do round)</summary>
    public static event Action<int> OnRoundStarted;

    /// <summary>(jogador vencedor do round, número do round)</summary>
    public static event Action<int, int> OnRoundEnded;

    /// <summary>(jogador vencedor da partida)</summary>
    public static event Action<int> OnMatchEnded;

    /// <summary>Texto grande no meio da tela (contagem, "Jogador 1 venceu o round"...). Vazio = esconder.</summary>
    public static event Action<string> OnBanner;

    public static void NotifyCoinsChanged(int player, int coins) { OnCoinsChanged?.Invoke(player, coins); }
    public static void NotifyCooldownChanged(int player, float fill) { OnCooldownChanged?.Invoke(player, fill); }
    public static void NotifyRoundWinsChanged(int player, int wins) { OnRoundWinsChanged?.Invoke(player, wins); }
    public static void NotifyRoundStarted(int round) { OnRoundStarted?.Invoke(round); }
    public static void NotifyRoundEnded(int winner, int round) { OnRoundEnded?.Invoke(winner, round); }
    public static void NotifyMatchEnded(int winner) { OnMatchEnded?.Invoke(winner); }
    public static void NotifyBanner(string text) { OnBanner?.Invoke(text); }

    // Evita eventos "presos" quando o Domain Reload está desligado no Editor.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        OnCoinsChanged = null;
        OnCooldownChanged = null;
        OnRoundWinsChanged = null;
        OnRoundStarted = null;
        OnRoundEnded = null;
        OnMatchEnded = null;
        OnBanner = null;
    }
}
