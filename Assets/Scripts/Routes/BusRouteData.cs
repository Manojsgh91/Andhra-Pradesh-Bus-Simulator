
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewBusRoute",
    menuName = "Andhra Bus Simulator/Bus Route"
)]
public class BusRouteData : ScriptableObject
{
    [Header("Route Information")]
    public string routeNumber;
    public string routeName;
    public string startingStation;
    public string destinationStation;

    [Header("Journey Details")]
    public float distanceKilometres;
    public float estimatedJourneyHours;

    [Header("Fare")]
    public float baseFare = 50f;
    public float farePerKilometre = 2f;

    [Header("Intermediate Stops")]
    public string[] intermediateStops;

    [Header("Route Settings")]
    public bool isExpress;
    public bool isActive = true;

    public float CalculateFare()
    {
        return Mathf.Max(
            baseFare,
            distanceKilometres * farePerKilometre
        );
    }

    public int GetTotalStops()
    {
        return intermediateStops == null
            ? 2
            : intermediateStops.Length + 2;
    }
}
