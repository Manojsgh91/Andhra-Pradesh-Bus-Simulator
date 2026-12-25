
using UnityEngine;
using UnityEngine.AI;

public class PassengerAI : MonoBehaviour
{
    public enum PassengerState
    {
        Waiting,
        WalkingToBus,
        Boarding,
        Seated,
        Exiting,
        Finished
    }

    [Header("Passenger")]
    public string passengerName;
    public string destination;
    public PassengerState currentState;

    [Header("Navigation")]
    public NavMeshAgent agent;
    public Transform busEntrance;
    public Transform assignedSeat;
    public Transform exitPoint;

    [Header("Bus Seat Manager")]
    public BusSeatManager seatManager;

    [Header("Animation")]
    public Animator animator;

    [Header("Settings")]
    public float arrivalDistance = 1.2f;
    public float walkingSpeed = 1.5f;

    private bool hasBoarded;
    private int reservedSeatIndex = -1;

    void Start()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (agent != null)
            agent.speed = walkingSpeed;

        currentState = PassengerState.Waiting;
        UpdateAnimation(false);
    }

    void Update()
    {
        switch (currentState)
        {
            case PassengerState.WalkingToBus:
                CheckBusArrival();
                break;

            case PassengerState.Boarding:
                CheckSeatArrival();
                break;

            case PassengerState.Seated:
                UpdateAnimation(false);
                break;

            case PassengerState.Exiting:
                CheckExitArrival();
                break;
        }
    }

    public void StartBoarding(
        Transform entrance,
        BusSeatManager manager)
    {
        if (currentState != PassengerState.Waiting)
            return;

        if (entrance == null || manager == null)
            return;

        busEntrance = entrance;
        seatManager = manager;

        currentState = PassengerState.WalkingToBus;

        MoveTo(busEntrance);
    }

    void CheckBusArrival()
    {
        if (!ReachedDestination())
            return;

        currentState = PassengerState.Boarding;
        UpdateAnimation(false);

        if (seatManager == null)
        {
            Debug.LogWarning(
                "Passenger has no BusSeatManager."
            );
            currentState = PassengerState.Waiting;
            return;
        }

        if (!seatManager.TryReserveSeat(out reservedSeatIndex))
        {
            Debug.Log("No available seats for passenger.");
            currentState = PassengerState.Waiting;
            return;
        }

        assignedSeat = seatManager.GetSeat(reservedSeatIndex);

        if (assignedSeat == null)
        {
            seatManager.ReleaseSeat(reservedSeatIndex);
            reservedSeatIndex = -1;
            currentState = PassengerState.Waiting;
            return;
        }

        MoveTo(assignedSeat);
    }

    void CheckSeatArrival()
    {
        if (assignedSeat == null)
            return;

        if (!ReachedDestination())
            return;

        if (agent != null)
        {
            agent.isStopped = true;
            agent.enabled = false;
        }

        transform.SetParent(assignedSeat);

        transform.SetPositionAndRotation(
            assignedSeat.position,
            assignedSeat.rotation
        );

        currentState = PassengerState.Seated;
        hasBoarded = true;

        UpdateAnimation(false);
    }

    public void StartExiting(Transform exit)
    {
        if (!hasBoarded ||
            currentState != PassengerState.Seated ||
            exit == null)
            return;

        exitPoint = exit;

        if (seatManager != null && reservedSeatIndex >= 0)
        {
            seatManager.ReleaseSeat(reservedSeatIndex);
            reservedSeatIndex = -1;
        }

        transform.SetParent(null);

        if (agent != null)
        {
            agent.enabled = true;
            agent.isStopped = false;
        }

        currentState = PassengerState.Exiting;

        MoveTo(exitPoint);
    }

    void CheckExitArrival()
    {
        if (ReachedDestination())
        {
            currentState = PassengerState.Finished;

            Destroy(gameObject, 1f);
        }
    }

    void MoveTo(Transform target)
    {
        if (agent == null ||
            !agent.enabled ||
            target == null)
            return;

        agent.isStopped = false;

        if (agent.isOnNavMesh)
            agent.SetDestination(target.position);
        else
            Debug.LogWarning(
                "Passenger is not positioned on a NavMesh."
            );

        UpdateAnimation(true);
    }

    bool ReachedDestination()
    {
        if (agent == null || !agent.enabled)
            return false;

        if (agent.pathPending)
            return false;

        return agent.remainingDistance <= arrivalDistance;
    }

    void UpdateAnimation(bool walking)
    {
        if (animator != null)
            animator.SetBool("IsWalking", walking);
    }

    public bool HasBoarded()
    {
        return hasBoarded;
    }

    public int GetReservedSeatIndex()
    {
        return reservedSeatIndex;
    }
}
