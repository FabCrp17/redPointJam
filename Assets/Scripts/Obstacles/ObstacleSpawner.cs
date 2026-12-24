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
    private System.Random spawnRandom;

    private void Start()
    {
        spawnRandom = new System.Random(GetDeterministicSeed(gameObject.name));
        currentInterval = startInterval;
        spawnTimer = currentInterval;

        if (useFixedDistance)
        {
            nextSpawnZ = puppet.position.z + spawnDistance;
        }
    }

    private void Update()
    {
        if (GameManager.instance == null || !GameManager.instance.IsRunActive)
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

    private static int GetDeterministicSeed(string objectName)
    {
        int seed = 17;
        foreach (char character in objectName)
        {
            seed = unchecked(seed * 31 + character);
        }

        return seed & int.MaxValue;
    }

    private void SpawnObstacle()
    {
        GameObject prefab = obstaclePrefabs[spawnRandom.Next(obstaclePrefabs.Length)];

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