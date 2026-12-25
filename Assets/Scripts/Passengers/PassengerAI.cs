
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

    [Header("Animation")]
    public Animator animator;

    [Header("Settings")]
    public float arrivalDistance = 1.2f;
    public float walkingSpeed = 1.5f;

    private bool hasBoarded;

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

    public void StartBoarding(Transform entrance)
    {
        if (currentState != PassengerState.Waiting)
            return;

        busEntrance = entrance;

        currentState = PassengerState.WalkingToBus;

        MoveTo(busEntrance);
    }

    void CheckBusArrival()
    {
        if (ReachedDestination())
        {
            currentState = PassengerState.Boarding;

            UpdateAnimation(false);
        }
    }

    public void AssignSeat(Transform seat)
    {
        if (currentState != PassengerState.Boarding)
            return;

        assignedSeat = seat;

        if (assignedSeat != null)
            MoveTo(assignedSeat);
    }

    void CheckSeatArrival()
    {
        if (assignedSeat == null)
            return;

        if (ReachedDestination())
        {
            if (agent != null)
                agent.enabled = false;

            transform.SetParent(assignedSeat);

            transform.SetPositionAndRotation(
                assignedSeat.position,
                assignedSeat.rotation
            );

            currentState = PassengerState.Seated;
            hasBoarded = true;

            UpdateAnimation(false);
        }
    }

    public void StartExiting(Transform exit)
    {
        if (!hasBoarded ||
            currentState != PassengerState.Seated)
            return;

        exitPoint = exit;

        transform.SetParent(null);

        if (agent != null)
            agent.enabled = true;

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
        agent.SetDestination(target.position);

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
        {
            animator.SetBool("IsWalking", walking);
        }
    }

    public bool HasBoarded()
    {
        return hasBoarded;
    }
}
