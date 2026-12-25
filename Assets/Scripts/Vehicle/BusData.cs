
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewBus",
    menuName = "AP Bus Simulator/Bus Data"
)]
public class BusData : ScriptableObject
{
    [Header("Bus Information")]
    public string busName;
    public string busType;
    public string registrationNumber;
    public int passengerCapacity;

    [Header("Engine")]
    public float maximumSpeed = 80f;
    public float acceleration = 5f;
    public float brakingForce = 12f;

    [Header("Vehicle")]
    public float fuelCapacity = 200f;
    public float fuelConsumption = 0.5f;
    public float maintenanceCost = 5000f;

    [Header("Passenger Service")]
    public float ticketRevenueMultiplier = 1f;
    public bool hasLuggageCompartment = true;
    public bool isAirConditioned = false;

    [Header("Audio")]
    public AudioClip engineSound;
    public AudioClip hornSound;
}
