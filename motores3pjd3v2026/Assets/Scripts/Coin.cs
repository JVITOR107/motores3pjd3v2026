using UnityEngine;

/// <summary>
/// Moeda coletável. O colisor da moeda precisa estar com Is Trigger ligado.
/// Ao encostar no jogador, avisa o PlayerController e some do mapa.
/// </summary>
public class Coin : MonoBehaviour
{
    [Header("Animação")]
    [SerializeField] private float rotationSpeed = 120f;
    [SerializeField] private float bobbingAmount = 0.15f;
    [SerializeField] private float bobbingSpeed = 2f;

    private Vector3 startPosition;
    private bool collected;

    private void Start()
    {
        startPosition = transform.position;
    }

    private void Update()
    {
        transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f, Space.World);

        Vector3 position = startPosition;
        position.y += Mathf.Sin(Time.time * bobbingSpeed) * bobbingAmount;
        transform.position = position;
    }

    /// <summary>Guerra de Robôs: entrega a moeda ao robô (uma única vez) e some.</summary>
    public bool TryCollect(RoboController robo)
    {
        if (collected || robo == null)
        {
            return false;
        }

        collected = true;
        robo.CollectCoin();
        Destroy(gameObject);

        return true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected || !other.CompareTag("Player"))
        {
            return;
        }

        // Guerra de Robôs: quem pega a moeda é um RoboController.
        RoboController robo = other.GetComponentInParent<RoboController>();

        if (robo != null)
        {
            TryCollect(robo);
            return;
        }

        PlayerController player = other.GetComponentInParent<PlayerController>();

        if (player == null)
        {
            return;
        }

        collected = true;
        player.CollectCoin();

        Destroy(gameObject);
    }
}
