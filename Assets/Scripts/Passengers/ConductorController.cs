
using UnityEngine;

public class ConductorController : MonoBehaviour
{
    [Header("Conductor Details")]
    public string conductorName = "Conductor";
    public int ticketsIssued;

    [Header("Fare Settings")]
    public float baseFare = 50f;
    public float minimumFare = 10f;
    public float farePerKilometre = 2f;

    [Header("Revenue")]
    public float totalRevenue;
    public float cashRevenue;
    public float digitalRevenue;

    public PassengerTicket IssuePassengerTicket(
        PassengerAI passenger,
        string boardingStop,
        float distanceKm,
        PassengerTicket.PaymentMethod payment)
    {
        if (passenger == null)
            return null;

        if (!passenger.HasBoarded())
        {
            Debug.LogWarning(
                "Passenger must board before receiving a ticket."
            );
            return null;
        }

        PassengerTicket ticket =
            passenger.GetComponent<PassengerTicket>();

        if (ticket == null)
        {
            ticket = passenger.gameObject
                .AddComponent<PassengerTicket>();
        }

        float fare = Mathf.Max(
            minimumFare,
            baseFare + distanceKm * farePerKilometre
        );

        ticket.paymentMethod = payment;

        ticket.IssueTicket(
            boardingStop,
            passenger.destination,
            fare
        );

        if (!ticket.ticketIssued)
            return null;

        ticketsIssued++;

        totalRevenue += ticket.ticketFare;

        if (payment == PassengerTicket.PaymentMethod.Cash)
            cashRevenue += ticket.ticketFare;
        else
            digitalRevenue += ticket.ticketFare;

        Debug.Log(
            "Conductor " + conductorName +
            " issued ticket. Total revenue: ₹" +
            totalRevenue
        );

        return ticket;
    }

    public void ResetDailyRevenue()
    {
        totalRevenue = 0f;
        cashRevenue = 0f;
        digitalRevenue = 0f;
        ticketsIssued = 0;
    }
}
