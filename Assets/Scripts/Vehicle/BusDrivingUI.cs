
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
    [Range(0f, 1f)] public float acceleratorInput;
    [Range(0f, 1f)] public float brakeInput;
    public bool clutchPressed;

    [Header("Parking Brake")]
    public bool parkingBrakeReleased;
    public string parkingBrakeMessage;

    [Header("Transmission")]
    public bool reverseSelected;

    void Awake()
    {
        if (busController == null) busController = GetComponent<BusController>();
        if (wheelPhysics == null) wheelPhysics = GetComponent<BusWheelPhysics>();
        if (airBrakeSystem == null) airBrakeSystem = GetComponent<BusAirBrakeSystem>();
        if (engineController == null) engineController = GetComponent<BusEngineController>();
    }

    void Update()
    {
        UpdateParkingBrakeStatus();
        if (busController == null) return;

        if (busController.autopilotEnabled)
        {
            acceleratorPressed = false;
            brakePressed = false;
            acceleratorInput = 0f;
            brakeInput = 0f;
            clutchPressed = false;
            return;
        }

        float throttleValue = acceleratorPressed ? 1f : acceleratorInput;
        float brakeValue = brakePressed ? 1f : brakeInput;

        busController.SetThrottle(throttleValue);
        busController.SetBrake(brakeValue);
        busController.SetHandbrake(handbrakePressed ? 1f : 0f);
        busController.SetClutch(clutchPressed ? 1f : 0f);
    }

    void UpdateParkingBrakeStatus()
    {
        if (airBrakeSystem == null)
        {
            parkingBrakeMessage = "AIR BRAKE SYSTEM NOT CONNECTED";
            parkingBrakeReleased = false;
        }
        else if (airBrakeSystem.emergencyBrakeActive)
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

    public void PressAccelerator() { acceleratorPressed = true; acceleratorInput = 1f; }
    public void ReleaseAccelerator() { acceleratorPressed = false; acceleratorInput = 0f; }
    public void SetAcceleratorInput(float value) { acceleratorInput = Mathf.Clamp01(value); }

    public void PressBrake() { brakePressed = true; brakeInput = 1f; }
    public void ReleaseBrake() { brakePressed = false; brakeInput = 0f; }
    public void SetBrakeInput(float value) { brakeInput = Mathf.Clamp01(value); }

    public void PressClutch() { clutchPressed = true; }
    public void ReleaseClutch() { clutchPressed = false; }

    public void PressHandbrake()
    {
        handbrakePressed = true;
        if (busController != null) busController.SetHandbrake(1f);
    }

    public void ReleaseHandbrake()
    {
        handbrakePressed = false;
        if (busController != null) busController.SetHandbrake(0f);
    }

    public bool ReleaseParkingBrake()
    {
        if (wheelPhysics == null || airBrakeSystem == null)
        {
            parkingBrakeMessage = "BRAKE SYSTEM NOT CONNECTED";
            return false;
        }

        bool released = wheelPhysics.ReleaseParkingBrake();
        if (!released)
        {
            parkingBrakeMessage = "INSUFFICIENT AIR PRESSURE - BRAKE NOT RELEASED";
            parkingBrakeReleased = false;
            Debug.LogWarning(parkingBrakeMessage);
            return false;
        }

        if (busController != null) busController.SetHandbrake(0f);
        handbrakePressed = false;
        parkingBrakeMessage = "PARKING BRAKE RELEASED";
        parkingBrakeReleased = true;
        return true;
    }

    public void ApplyParkingBrake()
    {
        handbrakePressed = false;
        if (wheelPhysics != null) wheelPhysics.ApplyParkingBrake();
        if (busController != null) busController.SetHandbrake(0f);
        parkingBrakeReleased = false;
        parkingBrakeMessage = "PARKING BRAKE APPLIED";
    }

    public void SelectReverse()
    {
        if (busController != null &&
            busController.SelectGear(BusController.Gear.Reverse))
            reverseSelected = true;
    }

    public void SelectNeutral()
    {
        if (busController != null &&
            busController.SelectGear(BusController.Gear.Neutral))
            reverseSelected = false;
    }

    public void SelectDrive()
    {
        if (busController != null &&
            busController.SelectGear(BusController.Gear.First))
            reverseSelected = false;
    }

    public void SelectNextGear()
    {
        if (busController == null) return;
        int next = Mathf.Clamp((int)busController.currentGear + 1, 1, 5);
        busController.SelectGear((BusController.Gear)next);
    }

    public void SelectPreviousGear()
    {
        if (busController == null) return;
        int previous = Mathf.Clamp((int)busController.currentGear - 1, 1, 5);
        busController.SelectGear((BusController.Gear)previous);
    }

    public void SelectAutomatic()
    {
        if (busController != null) busController.SetAutomaticGearbox();
    }

    public void SelectManual()
    {
        if (busController != null) busController.SetManualGearbox();
    }
}
