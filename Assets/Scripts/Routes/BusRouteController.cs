
using UnityEngine;
using System.Collections;

public class BusRouteController : MonoBehaviour
{
    [Header("Route")]
    public BusRouteData routeData;
    public Transform[] routeStops;

    [Header("Bus Settings")]
    public float stopDistance = 12f;
    public float stopWaitingTime = 10f;

    [Header("Journey")]
    public bool routeStarted;
    public bool routeCompleted;
    public int currentStopIndex;
    public float journeyDistanceTravelled;

    private bool waitingAtStop;
    private Vector3 previousPosition;

    public int TotalStops
    {
        get
        {
            return routeStops == null ? 0 : routeStops.Length;
        }
    }

    void Start()
    {
        previousPosition = transform.position;
    }

    void Update()
    {
        if (!routeStarted || routeCompleted)
            return;

        journeyDistanceTravelled += Vector3.Distance(
            previousPosition,
            transform.position
        ) / 1000f;

        previousPosition = transform.position;

        CheckCurrentStop();
    }

    public void StartRoute()
    {
        if (routeData == null ||
            routeStops == null ||
            routeStops.Length == 0)
        {
            Debug.LogWarning("Route configuration is missing.");
            return;
        }

        currentStopIndex = 0;
        routeStarted = true;
        routeCompleted = false;
        journeyDistanceTravelled = 0f;
        previousPosition = transform.position;

        Debug.Log("Route started: " + routeData.routeName);
    }

    void CheckCurrentStop()
    {
        if (waitingAtStop ||
            currentStopIndex >= routeStops.Length)
            return;

        Transform target = routeStops[currentStopIndex];

        if (target == null)
            return;

        float distance = Vector3.Distance(
            transform.position,
            target.position
        );

        if (distance <= stopDistance)
        {
            StartCoroutine(WaitAtStop());
        }
    }

    IEnumerator WaitAtStop()
    {
        waitingAtStop = true;

        Debug.Log(
            "Bus reached stop " +
            (currentStopIndex + 1)
        );

        yield return new WaitForSeconds(stopWaitingTime);

        currentStopIndex++;

        waitingAtStop = false;

        if (currentStopIndex >= routeStops.Length)
        {
            CompleteRoute();
        }
    }

    void CompleteRoute()
    {
        routeStarted = false;
        routeCompleted = true;

        Debug.Log(
            "Route completed: " + routeData.routeName
        );
    }

    public float GetRouteProgress()
    {
        if (TotalStops == 0)
            return 0f;

        return Mathf.Clamp01(
            (float)currentStopIndex / TotalStops
        );
    }

    public void CancelRoute()
    {
        StopAllCoroutines();

        routeStarted = false;
        routeCompleted = false;
        waitingAtStop = false;
    }
}
