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

    private float currentInterval;
    private float spawnTimer;

    private void Start()
    {
        currentInterval = startInterval;
        spawnTimer = currentInterval;
    }

    private void Update()
    {
        currentInterval = Mathf.Max(minInterval, currentInterval - intervalDecreasePerSecond * Time.deltaTime);
        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f)
        {
            SpawnObstacle();
            spawnTimer = currentInterval;
        }
    }

    private void SpawnObstacle()
    {
        GameObject prefab = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];
        Vector3 spawnPos = new Vector3(prefab.transform.position.x, prefab.transform.position.y, puppet.position.z + spawnDistance);
        GameObject spawned = Instantiate(prefab, spawnPos, prefab.transform.rotation);
        Destroy(spawned, obstacleLifetime);
    }
}

