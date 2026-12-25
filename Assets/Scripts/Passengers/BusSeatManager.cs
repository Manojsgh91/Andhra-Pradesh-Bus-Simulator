
using System.Collections.Generic;
using UnityEngine;

public class BusSeatManager : MonoBehaviour
{
    [Header("Bus Seats")]
    public Transform[] seats;

    private readonly HashSet<int> occupiedSeats = new HashSet<int>();

    public int TotalSeats
    {
        get { return seats == null ? 0 : seats.Length; }
    }

    public int AvailableSeats
    {
        get { return TotalSeats - occupiedSeats.Count; }
    }

    public bool TryReserveSeat(out int seatIndex)
    {
        seatIndex = -1;

        if (seats == null)
            return false;

        for (int i = 0; i < seats.Length; i++)
        {
            if (seats[i] != null && !occupiedSeats.Contains(i))
            {
                occupiedSeats.Add(i);
                seatIndex = i;
                return true;
            }
        }

        return false;
    }

    public Transform GetSeat(int seatIndex)
    {
        if (seats == null || seatIndex < 0 || seatIndex >= seats.Length)
            return null;

        return seats[seatIndex];
    }

    public void ReleaseSeat(int seatIndex)
    {
        if (occupiedSeats.Contains(seatIndex))
            occupiedSeats.Remove(seatIndex);
    }

    public bool IsSeatOccupied(int seatIndex)
    {
        return occupiedSeats.Contains(seatIndex);
    }

    public void ClearAllSeats()
    {
        occupiedSeats.Clear();
    }
}
