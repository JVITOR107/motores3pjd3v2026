using UnityEngine;

/// <summary>
/// Fica no Player. Guarda quantas moedas foram coletadas e avisa o resto do jogo
/// pelo canal do PlayerObserverManager toda vez que pega uma moeda.
/// </summary>
public class PlayerController : MonoBehaviour
{
    private int coins = 0;

    public int Coins => coins;

    public void CollectCoin()
    {
        coins++;

        Debug.Log("[PlayerController] Moedas coletadas: " + coins);

        PlayerObserverManager.NotifyCoinCollected(coins);
    }
}
