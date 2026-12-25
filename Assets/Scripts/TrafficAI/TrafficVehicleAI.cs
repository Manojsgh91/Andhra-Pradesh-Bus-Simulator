
using UnityEngine;

public class TrafficVehicleAI : MonoBehaviour
{
    public enum VehicleType
    {
        GovernmentBus,
        PrivateBus,
        Car,
        Lorry,
        Motorcycle
    }

    public enum DrivingMode
    {
        Normal,
        Challenging,
        Overtaking
    }

    [Header("Vehicle")]
    public VehicleType vehicleType;
    public DrivingMode drivingMode;

    [Header("Road Path")]
    public Transform[] waypoints;
    public int currentWaypoint;

    [Header("Driving")]
    public float normalSpeed = 15f;
    public float challengeSpeed = 25f;
    public float acceleration = 4f;
    public float steeringSpeed = 90f;

    [Header("Traffic Detection")]
    public float detectionDistance = 15f;
    public float stoppingDistance = 5f;
    public LayerMask trafficLayers;

    [Header("Horn Response")]
    public float hornDetectionDistance = 35f;
    public float challengeDuration = 12f;

    private float currentSpeed;
    private float challengeTimer;
    private Rigidbody vehicleBody;
    private Transform playerBus;
    private bool obstacleDetected;

    void Start()
    {
        vehicleBody = GetComponent<Rigidbody>();

        currentSpeed = normalSpeed;

        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
            playerBus = player.transform;
    }

    void FixedUpdate()
    {
        if (waypoints == null || waypoints.Length == 0)
            return;

        UpdateChallenge();
        DetectTraffic();
        FollowRoad();
    }

    void UpdateChallenge()
    {
        if (challengeTimer > 0f)
        {
            challengeTimer -= Time.fixedDeltaTime;
        }
        else
        {
            drivingMode = DrivingMode.Normal;
        }
    }

    void DetectTraffic()
    {
        obstacleDetected = Physics.Raycast(
            transform.position + Vector3.up,
            transform.forward,
            detectionDistance,
            trafficLayers
        );
    }

    void FollowRoad()
    {
        Transform target = waypoints[currentWaypoint];

        Vector3 direction =
            target.position - transform.position;

        direction.y = 0f;

        if (direction.magnitude < 5f)
        {
            currentWaypoint =
                (currentWaypoint + 1) % waypoints.Length;

            return;
        }

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            steeringSpeed * Time.fixedDeltaTime
        );

        float targetSpeed =
            drivingMode == DrivingMode.Challenging
            ? challengeSpeed
            : normalSpeed;

        if (obstacleDetected)
            targetSpeed = 0f;

        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            targetSpeed,
            acceleration * Time.fixedDeltaTime
        );

        if (vehicleBody != null)
        {
            vehicleBody.MovePosition(
                vehicleBody.position +
                transform.forward *
                currentSpeed *
                Time.fixedDeltaTime
            );
        }
        else
        {
            transform.position +=
                transform.forward *
                currentSpeed *
                Time.fixedDeltaTime;
        }
    }

    public void OnPlayerHorn()
    {
        if (playerBus == null)
            return;

        float distance = Vector3.Distance(
            transform.position,
            playerBus.position
        );

        if (distance <= hornDetectionDistance &&
            (vehicleType == VehicleType.PrivateBus ||
             vehicleType == VehicleType.GovernmentBus))
        {
            drivingMode = DrivingMode.Challenging;
            challengeTimer = challengeDuration;

            Debug.Log(vehicleType + " accepted the challenge!");
        }
    }

    public void SetNormalDriving()
    {
        drivingMode = DrivingMode.Normal;
        challengeTimer = 0f;
    }
}
