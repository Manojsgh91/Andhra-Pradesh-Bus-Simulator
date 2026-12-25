
using UnityEngine;
using System.Collections.Generic;

public class BusStopController : MonoBehaviour
{
    [Header("Passenger Settings")]
    public GameObject passengerPrefab;
    public Transform[] waitingPositions;
    public Transform spawnPoint;

    [Header("Destinations")]
    public string[] destinations;

    [Header("Spawning")]
    public int maximumPassengers = 15;
    public float spawnInterval = 5f;

    private float spawnTimer;

    private List<GameObject> waitingPassengers =
        new List<GameObject>();

    void Update()
    {
        spawnTimer += Time.deltaTime;

        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            SpawnPassenger();
        }

        RemoveMissingPassengers();
    }

    void SpawnPassenger()
    {
        if (passengerPrefab == null ||
            spawnPoint == null ||
            waitingPassengers.Count >= maximumPassengers)
            return;

        GameObject passenger = Instantiate(
            passengerPrefab,
            spawnPoint.position,
            spawnPoint.rotation
        );

        PassengerAI passengerAI =
            passenger.GetComponent<PassengerAI>();

        if (passengerAI != null &&
            destinations.Length > 0)
        {
            passengerAI.destination =
                destinations[
                    Random.Range(0, destinations.Length)
                ];
        }

        waitingPassengers.Add(passenger);
    }

    public void BoardPassengers(
        Transform busEntrance,
        int availableSeats)
    {
        if (availableSeats <= 0)
            return;

        int boarded = 0;

        for (int i = waitingPassengers.Count - 1;
             i >= 0 && boarded < availableSeats;
             i--)
        {
            GameObject passenger = waitingPassengers[i];

            if (passenger == null)
            {
                waitingPassengers.RemoveAt(i);
                continue;
            }

            PassengerAI ai =
                passenger.GetComponent<PassengerAI>();

            if (ai != null)
            {
                ai.StartBoarding(busEntrance);
                boarded++;
                waitingPassengers.RemoveAt(i);
            }
        }
    }

    void RemoveMissingPassengers()
    {
        waitingPassengers.RemoveAll(
            passenger => passenger == null
        );
    }

    public int GetWaitingPassengerCount()
    {
        return waitingPassengers.Count;
    }
}
