using System.Collections;
using UnityEngine;

/// <summary>
/// Faz moedas aparecerem em lugares aleatórios da arena ao longo do tempo (só durante o round).
/// </summary>
public class RoboCoinSpawner : MonoBehaviour
{
    [Header("Área onde as moedas podem aparecer (centro em 0,0)")]
    [SerializeField] private Vector2 areaHalfSize = new Vector2(8f, 8f);
    [SerializeField] private float spawnHeight = 0.9f;
    [SerializeField] private float minDistanceFromRobots = 1.5f;

    private RoboGameConfig config;
    private Coroutine routine;

    private void Awake()
    {
        config = RoboSession.Instance.Config;
    }

    public void StartSpawning()
    {
        StopSpawning();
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
            yield return new WaitForSeconds(config.coinSpawnInterval);

            if (transform.childCount < config.maxCoinsOnField)
            {
                SpawnOne();
            }
        }
    }

    private void SpawnOne()
    {
        if (config.coinPrefab == null)
        {
            return;
        }

        Vector3 position = Vector3.zero;

        // Tenta alguns lugares até achar um que não esteja em cima de um robô.
        for (int attempt = 0; attempt < 12; attempt++)
        {
            position = new Vector3(
                Random.Range(-areaHalfSize.x, areaHalfSize.x),
                spawnHeight,
                Random.Range(-areaHalfSize.y, areaHalfSize.y));

            if (IsFarFromRobots(position))
            {
                break;
            }
        }

        Instantiate(config.coinPrefab, position, Quaternion.identity, transform);
    }

    private bool IsFarFromRobots(Vector3 position)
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

        return true;
    }
}
