using UnityEngine;
using System.Collections;

public class ObstacleSpawner : MonoBehaviour
{
    public GameObject[] obstaclePrefabs;
    public float spawnZDistance = 50f;
    public float minSpawnX = -5f;
    public float maxSpawnX = 5f;
    public float spawnInterval = 2f;

    private PlayerShip playerShipScript;

    void Awake()
    {
        GameObject playerShipParent = GameObject.Find("PlayerShip");

        if (playerShipParent != null)
        {
            playerShipScript = playerShipParent.GetComponentInChildren<PlayerShip>();
        } // Missing closing brace added here
        else
        {
            Debug.LogError("ObstacleSpawner: GameObject named 'PlayerShip'not found");
        }
    }

    void Start()
    {
        StartCoroutine(SpawnObstacles());
    }

    IEnumerator SpawnObstacles()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);
            SpawnRandomObstacle();
        }
    }

    void SpawnRandomObstacle()
    {
        if (obstaclePrefabs.Length == 0)
        {
            Debug.LogError("No obstacle prefabs assigned.");
            return;
        }

        GameObject chosenPrefab = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];

        float randomX = Random.Range(minSpawnX, maxSpawnX);

        float spawnZ = spawnZDistance; // Use spawnZDistance directly

        Vector3 spawnPosition = new Vector3(randomX, 0f, spawnZ);

        GameObject newObstacle = Instantiate(chosenPrefab, spawnPosition, Quaternion.identity);

        ObstacleMovement obstacleMover = newObstacle.AddComponent<ObstacleMovement>();

        if (playerShipScript != null)
        {
            float speedToPass = playerShipScript.GetForwardSpeed();
            obstacleMover.SetSpeed(speedToPass);
        }
        else
        {
            Debug.LogError("ObstacleSpawner: playerShipScript is null.");
        }
    }
}
