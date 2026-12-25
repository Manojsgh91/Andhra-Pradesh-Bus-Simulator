
using UnityEngine;
using System.Collections.Generic;

public class TrafficSpawner : MonoBehaviour
{
    [System.Serializable]
    public class TrafficPrefab
    {
        public string vehicleName;
        public GameObject prefab;
        [Range(0f, 1f)]
        public float spawnWeight = 1f;
    }

    [Header("Vehicle Prefabs")]
    public List<TrafficPrefab> vehicles =
        new List<TrafficPrefab>();

    [Header("Spawn Points")]
    public Transform[] spawnPoints;

    [Header("Traffic Settings")]
    public int maximumTraffic = 20;
    public float spawnInterval = 4f;
    public float playerSafeDistance = 30f;
    public float despawnDistance = 250f;

    [Header("Player")]
    public Transform player;

    private float spawnTimer;

    private List<GameObject> activeVehicles =
        new List<GameObject>();

    void Update()
    {
        spawnTimer += Time.deltaTime;

        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            TrySpawnVehicle();
        }

        RemoveDistantVehicles();
    }

    void TrySpawnVehicle()
    {
        if (activeVehicles.Count >= maximumTraffic)
            return;

        if (vehicles.Count == 0 || spawnPoints.Length == 0)
            return;

        Transform spawnPoint =
            spawnPoints[Random.Range(0, spawnPoints.Length)];

        if (player != null &&
            Vector3.Distance(
                spawnPoint.position,
                player.position
            ) < playerSafeDistance)
            return;

        GameObject prefab = SelectVehicle();

        if (prefab == null)
            return;

        GameObject vehicle = Instantiate(
            prefab,
            spawnPoint.position,
            spawnPoint.rotation
        );

        activeVehicles.Add(vehicle);
    }

    GameObject SelectVehicle()
    {
        float totalWeight = 0f;

        foreach (TrafficPrefab item in vehicles)
        {
            if (item.prefab != null)
                totalWeight += item.spawnWeight;
        }

        if (totalWeight <= 0f)
            return null;

        float randomValue = Random.Range(0f, totalWeight);

        foreach (TrafficPrefab item in vehicles)
        {
            if (item.prefab == null)
                continue;

            randomValue -= item.spawnWeight;

            if (randomValue <= 0f)
                return item.prefab;
        }

        return null;
    }

    void RemoveDistantVehicles()
    {
        if (player == null)
            return;

        for (int i = activeVehicles.Count - 1; i >= 0; i--)
        {
            GameObject vehicle = activeVehicles[i];

            if (vehicle == null)
            {
                activeVehicles.RemoveAt(i);
                continue;
            }

            float distance = Vector3.Distance(
                vehicle.transform.position,
                player.position
            );

            if (distance > despawnDistance)
            {
                Destroy(vehicle);
                activeVehicles.RemoveAt(i);
            }
        }
    }
}
