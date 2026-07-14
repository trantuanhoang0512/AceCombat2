using System.Collections.Generic;
using UnityEngine;

public class SpawnEnemyPod : MonoBehaviour
{
    [Header("Enemy")]
    [SerializeField] private GameObject enemy;
    [SerializeField] private List<GameObject> pointSpawn = new List<GameObject>();
    [SerializeField] private int maxActiveEnemies = 6;
    [SerializeField] private float spawnInitialSpeed = 92f;
    [SerializeField] private float spawnAreaScale = 1.75f;
    [SerializeField] private float spawnDistanceScoreRange = 3200f;

    [Header("Time")]
    [SerializeField] private float timeBtw = 8f;
    [SerializeField] private float timeCount;
    [SerializeField] private float minSpawnInterval = 3.5f;
    [SerializeField] private float difficultyRampDuration = 180f;

    private float elapsedCombatTime;
    private bool spawnAreaExpanded;

    private void Start()
    {
        ExpandSpawnArea();
    }
    private void Update()
    {
        if (Plane.Instance == null || enemy == null || pointSpawn.Count == 0)
        {
            return;
        }

        elapsedCombatTime += Time.deltaTime;
        timeCount += Time.deltaTime;
        if (timeCount < CurrentSpawnInterval())
        {
            return;
        }

        if (CountActiveEnemies() < maxActiveEnemies)
        {
            SpawnEnemy();
        }

        timeCount = 0f;
    }

    private void ExpandSpawnArea()
    {
        if (spawnAreaExpanded || spawnAreaScale <= 1.01f)
        {
            return;
        }

        for (int i = 0; i < pointSpawn.Count; i++)
        {
            GameObject point = pointSpawn[i];
            if (point == null)
            {
                continue;
            }

            Vector3 localPosition = point.transform.localPosition;
            point.transform.localPosition = new Vector3(localPosition.x * spawnAreaScale,
                                                        localPosition.y,
                                                        localPosition.z * spawnAreaScale);
        }

        spawnAreaExpanded = true;
    }
    private float CurrentSpawnInterval()
    {
        float ramp = difficultyRampDuration <= 0f ? 1f : Mathf.Clamp01(elapsedCombatTime / difficultyRampDuration);
        return Mathf.Lerp(timeBtw, minSpawnInterval, ramp);
    }

    private int CountActiveEnemies()
    {
        Enemy[] enemies = FindObjectsOfType<Enemy>();
        int count = 0;
        foreach (Enemy activeEnemy in enemies)
        {
            if (activeEnemy.gameObject.activeInHierarchy)
            {
                count++;
            }
        }

        return count;
    }

    private void SpawnEnemy()
    {
        ObjectPooling pool = ObjectPooling.Instance;
        if (pool == null)
        {
            return;
        }

        GameObject point = SelectSpawnPoint();
        if (point == null)
        {
            return;
        }

        GameObject obj = pool.GetObject(enemy);
        if (obj == null)
        {
            return;
        }

        RigidbodyUtility.Reset(obj);
        obj.transform.position = point.transform.position;
        obj.transform.rotation = point.transform.rotation;

        Enemy enemyController = obj.GetComponent<Enemy>();
        if (enemyController != null)
        {
            enemyController.controller = Plane.Instance;
            enemyController.islock = false;
        }

        obj.SetActive(true);
        Rigidbody rigidbody = obj.GetComponent<Rigidbody>();
        if (rigidbody != null)
        {
            rigidbody.velocity = obj.transform.forward * spawnInitialSpeed;
        }
    }

    private GameObject SelectSpawnPoint()
    {
        if (Plane.Instance == null)
        {
            return pointSpawn[Random.Range(0, pointSpawn.Count)];
        }

        Vector3 playerPosition = Plane.Instance.transform.position;
        Vector3 playerForward = Plane.Instance.transform.forward;
        GameObject bestPoint = null;
        float bestScore = float.MinValue;

        foreach (GameObject point in pointSpawn)
        {
            if (point == null)
            {
                continue;
            }

            Vector3 toPoint = point.transform.position - playerPosition;
            float distance = toPoint.magnitude;
            float angleScore = 1f - Mathf.Abs(Vector3.Dot(playerForward, toPoint.normalized));
            float distanceScore = Mathf.Clamp01(distance / spawnDistanceScoreRange);
            float score = angleScore * 1.4f + distanceScore + Random.Range(0f, 0.35f);

            if (score > bestScore)
            {
                bestScore = score;
                bestPoint = point;
            }
        }

        return bestPoint != null ? bestPoint : pointSpawn[Random.Range(0, pointSpawn.Count)];
    }
}