
using UnityEngine;

public class PassengerTicket : MonoBehaviour
{
    [Header("Passenger Details")]
    public string passengerName;
    public string boardingStop;
    public string destination;

    [Header("Fare Details")]
    public float ticketFare = 50f;

    public enum PassengerCategory
    {
        Adult,
        Child,
        Senior
    }

    public PassengerCategory category =
        PassengerCategory.Adult;

    public enum PaymentMethod
    {
        Cash,
        Digital
    }

    public PaymentMethod paymentMethod =
        PaymentMethod.Cash;

    [Header("Ticket Status")]
    public bool ticketIssued;
    public string ticketNumber;

    public void IssueTicket(
        string boarding,
        string destinationName,
        float baseFare)
    {
        boardingStop = boarding;
        destination = destinationName;

        float multiplier = 1f;

        switch (category)
        {
            case PassengerCategory.Child:
                multiplier = 0.5f;
                break;

            case PassengerCategory.Senior:
                multiplier = 0.75f;
                break;
        }

        ticketFare = baseFare * multiplier;

        ticketNumber = System.Guid.NewGuid()
            .ToString("N").Substring(0, 8)
            .ToUpper();

        ticketIssued = true;

        Debug.Log(
            "Ticket " + ticketNumber +
            " issued to " + passengerName +
            ". Fare: ₹" + ticketFare
        );
    }
}
