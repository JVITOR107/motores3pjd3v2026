using System.Collections;
using UnityEngine;

/// <summary>
/// Faz moedas aparecerem em lugares aleatórios da arena ao longo do tempo (só durante o round).
/// Também confere a distância entre robôs e moedas a cada frame, para a coleta funcionar
/// mesmo sem depender só do trigger da física.
/// </summary>
public class RoboCoinSpawner : MonoBehaviour
{
    [Header("Prefab da moeda (se vazio, usa o do RoboGameConfig)")]
    [SerializeField] private GameObject coinPrefab;

    [Header("Área onde as moedas podem aparecer (centro em 0,0)")]
    [SerializeField] private Vector2 areaHalfSize = new Vector2(8f, 8f);
    [SerializeField] private float spawnHeight = 0.9f;
    [SerializeField] private float minDistanceFromRobots = 1.5f;
    [SerializeField] private float minDistanceBetweenCoins = 1.5f;

    [Header("Ritmo")]
    [Tooltip("Moedas que já aparecem quando o round começa.")]
    [SerializeField] private int initialCoins = 3;
    [Tooltip("Variação aleatória (s) somada ao intervalo do RoboGameConfig.")]
    [SerializeField] private float intervalJitter = 1f;

    [Header("Coleta")]
    [SerializeField] private float pickupRadius = 1.1f;

    private RoboGameConfig config;
    private Coroutine routine;

    private float Interval => config != null ? config.coinSpawnInterval : 2.5f;
    private int MaxCoins => config != null ? config.maxCoinsOnField : 8;

    public void StartSpawning()
    {
        config = RoboSession.Instance.Config;

        if (coinPrefab == null && config != null)
        {
            coinPrefab = config.coinPrefab;
        }

        if (coinPrefab == null)
        {
            Debug.LogError("[RoboCoinSpawner] Nenhum prefab de moeda definido.");
            return;
        }

        StopSpawning();

        for (int i = 0; i < initialCoins; i++)
        {
            SpawnOne();
        }

        routine = StartCoroutine(SpawnLoop());
    }

    public void StopSpawning()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }
    }

    public void ClearCoins()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
    }

    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(Interval + Random.Range(0f, intervalJitter));

            if (transform.childCount < MaxCoins)
            {
                SpawnOne();
            }
        }
    }

    private void Update()
    {
        // Coleta por distância (reserva do trigger).
        for (int c = transform.childCount - 1; c >= 0; c--)
        {
            Coin coin = transform.GetChild(c).GetComponent<Coin>();

            if (coin == null)
            {
                continue;
            }

            Vector3 coinPosition = coin.transform.position;

            for (int r = 0; r < RoboController.All.Count; r++)
            {
                RoboController robot = RoboController.All[r];
                Vector3 robotPosition = robot.transform.position;

                float dx = robotPosition.x - coinPosition.x;
                float dz = robotPosition.z - coinPosition.z;
                float radius = pickupRadius * Mathf.Max(1f, robot.transform.localScale.x);
                bool closeHorizontally = dx * dx + dz * dz <= radius * radius;
                bool closeVertically = coinPosition.y > robotPosition.y - 0.5f && coinPosition.y < robotPosition.y + 2.5f;

                if (closeHorizontally && closeVertically && coin.TryCollect(robot))
                {
                    break;
                }
            }
        }
    }

    private void SpawnOne()
    {
        Vector3 position = Vector3.zero;

        // Tenta alguns lugares até achar um longe dos robôs e das outras moedas.
        for (int attempt = 0; attempt < 15; attempt++)
        {
            position = new Vector3(
                Random.Range(-areaHalfSize.x, areaHalfSize.x),
                spawnHeight,
                Random.Range(-areaHalfSize.y, areaHalfSize.y));

            if (IsFreeSpot(position))
            {
                break;
            }
        }

        GameObject coin = Instantiate(coinPrefab, position, Quaternion.identity, transform);
        coin.name = "Moeda";
    }

    private bool IsFreeSpot(Vector3 position)
    {
        for (int i = 0; i < RoboController.All.Count; i++)
        {
            Vector3 robotPosition = RoboController.All[i].transform.position;
            robotPosition.y = position.y;

            if (Vector3.Distance(robotPosition, position) < minDistanceFromRobots)
            {
                return false;
            }
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            if (Vector3.Distance(transform.GetChild(i).position, position) < minDistanceBetweenCoins)
            {
                return false;
            }
        }

        return true;
    }
}
