using Unity.Netcode;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [SerializeField] private Transform puppet;
    [SerializeField] private GameObject[] obstaclePrefabs;
    [SerializeField] private float spawnDistance = 35f;
    [SerializeField] private float startInterval = 2f;
    [SerializeField] private float minInterval = 0.7f;
    [SerializeField] private float intervalDecreasePerSecond = 0.03f;
    [SerializeField] private float obstacleLifetime = 12f;
    [SerializeField] private bool useFixedDistance = false;
    [SerializeField] private float fixedDistance = 10.27f;

    private float currentInterval;
    private float spawnTimer;
    private float nextSpawnZ;

    private void Start()
    {
        currentInterval = startInterval;
        spawnTimer = currentInterval;

        if (useFixedDistance)
        {
            nextSpawnZ = puppet.position.z + spawnDistance;
        }
    }

    private void Update()
    {
        NetworkManager networkManager = NetworkManager.Singleton;
        if (networkManager != null && networkManager.IsListening && !networkManager.IsServer)
        {
            return;
        }

        if (useFixedDistance)
        {
            if (puppet.position.z >= nextSpawnZ - spawnDistance)
            {
                SpawnObstacle();
            }
        }
        else
        {
            currentInterval = Mathf.Max(
                minInterval,
                currentInterval - intervalDecreasePerSecond * Time.deltaTime
            );

            spawnTimer -= Time.deltaTime;

            if (spawnTimer <= 0f)
            {
                SpawnObstacle();
                spawnTimer = currentInterval;
            }
        }
    }

    private void SpawnObstacle()
    {
        GameObject prefab = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];

        float spawnZ = useFixedDistance
            ? nextSpawnZ
            : puppet.position.z + spawnDistance;

        Vector3 spawnPos = new Vector3(
            prefab.transform.position.x,
            prefab.transform.position.y,
            spawnZ
        );

        GameObject spawned = Instantiate(prefab, spawnPos, prefab.transform.rotation);
        Destroy(spawned, obstacleLifetime);

        if (useFixedDistance)
        {
            nextSpawnZ += fixedDistance;
        }
    }
}