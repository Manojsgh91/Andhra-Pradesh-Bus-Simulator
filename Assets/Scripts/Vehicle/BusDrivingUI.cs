
using UnityEngine;

public class BusDrivingUI : MonoBehaviour
{
    [Header("Controllers")]
    public BusController busController;
    public BusWheelPhysics wheelPhysics;
    public BusAirBrakeSystem airBrakeSystem;
    public BusEngineController engineController;

    [Header("Pedal Controls")]
    public bool acceleratorPressed;
    public bool brakePressed;
    public bool handbrakePressed;

    [Header("Parking Brake")]
    public bool parkingBrakeReleased;
    public string parkingBrakeMessage;

    [Header("Transmission")]
    public bool reverseSelected;

    void Awake()
    {
        if (busController == null)
            busController = GetComponent<BusController>();

        if (wheelPhysics == null)
            wheelPhysics = GetComponent<BusWheelPhysics>();

        if (airBrakeSystem == null)
            airBrakeSystem = GetComponent<BusAirBrakeSystem>();

        if (engineController == null)
            engineController = GetComponent<BusEngineController>();
    }

    void Update()
    {
        UpdateParkingBrakeStatus();

        if (busController == null)
            return;

        if (busController.autopilotEnabled)
            return;

        busController.SetThrottle(
            acceleratorPressed ? 1f : 0f
        );

        busController.SetBrake(
            brakePressed ? 1f : 0f
        );

        busController.SetHandbrake(
            handbrakePressed ? 1f : 0f
        );
    }

    void UpdateParkingBrakeStatus()
    {
        if (airBrakeSystem == null)
        {
            parkingBrakeMessage = "AIR BRAKE SYSTEM NOT CONNECTED";
            parkingBrakeReleased = false;
            return;
        }

        if (airBrakeSystem.emergencyBrakeActive)
        {
            parkingBrakeMessage = "EMERGENCY BRAKE ACTIVE";
            parkingBrakeReleased = false;
        }
        else if (!airBrakeSystem.airPressureReady)
        {
            parkingBrakeMessage = "BUILDING AIR PRESSURE";
            parkingBrakeReleased = false;
        }
        else if (airBrakeSystem.parkingBrakeApplied)
        {
            parkingBrakeMessage = "PARKING BRAKE APPLIED";
            parkingBrakeReleased = false;
        }
        else
        {
            parkingBrakeMessage = "PARKING BRAKE RELEASED";
            parkingBrakeReleased = true;
        }
    }

    public void PressAccelerator()
    {
        acceleratorPressed = true;
    }

    public void ReleaseAccelerator()
    {
        acceleratorPressed = false;
    }

    public void PressBrake()
    {
        brakePressed = true;
    }

    public void ReleaseBrake()
    {
        brakePressed = false;
    }

    public void PressHandbrake()
    {
        handbrakePressed = true;

        if (busController != null)
            busController.SetHandbrake(1f);
    }

    public void ReleaseHandbrake()
    {
        handbrakePressed = false;

        if (busController != null)
            busController.SetHandbrake(0f);

        // This only releases the handbrake input.
        // It does not release the pneumatic parking brake.
    }

    public bool ReleaseParkingBrake()
    {
        if (wheelPhysics == null)
        {
            parkingBrakeMessage = "WHEEL PHYSICS NOT CONNECTED";
            return false;
        }

        if (airBrakeSystem == null)
        {
            parkingBrakeMessage = "AIR BRAKE SYSTEM NOT CONNECTED";
            return false;
        }

        bool released = wheelPhysics.ReleaseParkingBrake();

        if (released)
        {
            if (busController != null)
                busController.SetHandbrake(0f);

            handbrakePressed = false;
            parkingBrakeMessage = "PARKING BRAKE RELEASED";
            parkingBrakeReleased = true;

            return true;
        }

        parkingBrakeMessage =
            "INSUFFICIENT AIR PRESSURE - BRAKE NOT RELEASED";

        parkingBrakeReleased = false;

        Debug.LogWarning(parkingBrakeMessage);
        return false;
    }

    public void ApplyParkingBrake()
    {
        handbrakePressed = false;

        if (wheelPhysics != null)
            wheelPhysics.ApplyParkingBrake();

        if (busController != null)
            busController.SetHandbrake(0f);

        parkingBrakeReleased = false;
        parkingBrakeMessage = "PARKING BRAKE APPLIED";
    }

    public void SelectReverse()
    {
        if (busController == null)
            return;

        if (busController.SelectGear(BusController.Gear.Reverse))
            reverseSelected = true;
    }

    public void SelectNeutral()
    {
        if (busController == null)
            return;

        if (busController.SelectGear(BusController.Gear.Neutral))
            reverseSelected = false;
    }

    public void SelectDrive()
    {
        if (busController == null)
            return;

        if (busController.SelectGear(BusController.Gear.First))
            reverseSelected = false;
    }

    public void SelectAutomatic()
    {
        if (busController != null)
            busController.SetAutomaticGearbox();
    }

    public void SelectManual()
    {
        if (busController != null)
            busController.SetManualGearbox();
    }
}
