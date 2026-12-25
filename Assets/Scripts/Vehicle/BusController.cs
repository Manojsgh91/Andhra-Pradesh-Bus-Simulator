
using UnityEngine;

public class BusController : MonoBehaviour
{
    public enum DrivingMode { Manual, Autopilot }
    public enum GearboxMode { Automatic, Manual }

    public enum Gear
    {
        Reverse = -1,
        Neutral = 0,
        First = 1,
        Second = 2,
        Third = 3,
        Fourth = 4,
        Fifth = 5
    }

    [Header("Driving Modes")]
    public DrivingMode drivingMode = DrivingMode.Manual;
    public GearboxMode gearboxMode = GearboxMode.Automatic;

    [Header("References")]
    public BusWheelPhysics wheelPhysics;
    public BusEngineController engineController;

    [Header("Driving Controls")]
    [Range(0f, 1f)] public float throttle;
    [Range(0f, 1f)] public float brake;
    [Range(-1f, 1f)] public float steering;
    [Range(0f, 1f)] public float handbrake;

    [Header("Transmission")]
    public Gear currentGear = Gear.First;

    [Header("Gear Safety")]
    public float gearChangeSpeedLimitKmh = 1f;
    [Range(0f, 1f)]
    public float minimumBrakeToChangeDirection = 0.2f;

    private int lastSelectedDirection = 1;

    [Header("Speed Limits")]
    public float maximumForwardSpeedKmh = 80f;
    public float maximumReverseSpeedKmh = 15f;
    public float currentSpeedKmh;

    [Header("Automatic Gearbox")]
    public float firstGearLimit = 12f;
    public float secondGearLimit = 25f;
    public float thirdGearLimit = 40f;
    public float fourthGearLimit = 60f;

    [Header("Autopilot")]
    public bool autopilotEnabled;

    private float allowedThrottle;

    void Awake()
    {
        if (wheelPhysics == null)
            wheelPhysics = GetComponent<BusWheelPhysics>();

        if (engineController == null)
            engineController = GetComponent<BusEngineController>();

        if (currentGear != Gear.Neutral)
            lastSelectedDirection = currentGear == Gear.Reverse ? -1 : 1;
    }

    void Update()
    {
        if (wheelPhysics == null)
            return;

        currentSpeedKmh = wheelPhysics.SpeedKmh;

        drivingMode = autopilotEnabled
            ? DrivingMode.Autopilot
            : DrivingMode.Manual;

        if (gearboxMode == GearboxMode.Automatic &&
            currentGear != Gear.Neutral &&
            currentGear != Gear.Reverse)
        {
            UpdateAutomaticGearbox();
        }

        ApplyDrivingControls();
    }

    void UpdateAutomaticGearbox()
    {
        float speed = currentSpeedKmh;

        if (speed < firstGearLimit)
            currentGear = Gear.First;
        else if (speed < secondGearLimit)
            currentGear = Gear.Second;
        else if (speed < thirdGearLimit)
            currentGear = Gear.Third;
        else if (speed < fourthGearLimit)
            currentGear = Gear.Fourth;
        else
            currentGear = Gear.Fifth;

        lastSelectedDirection = 1;
    }

    void ApplyDrivingControls()
    {
        allowedThrottle = throttle;

        if (engineController != null &&
            !engineController.engineRunning)
        {
            allowedThrottle = 0f;
        }

        float forwardSpeed = wheelPhysics.ForwardSpeedKmh;

        if (currentGear == Gear.Neutral)
        {
            allowedThrottle = 0f;
        }
        else if (currentGear == Gear.Reverse)
        {
            float reverseSpeed = Mathf.Max(0f, -forwardSpeed);

            if (reverseSpeed >= maximumReverseSpeedKmh)
                allowedThrottle = 0f;
        }
        else if (forwardSpeed >= maximumForwardSpeedKmh)
        {
            allowedThrottle = 0f;
        }

        wheelPhysics.SetDriveDirection((int)currentGear);
        wheelPhysics.SetThrottle(allowedThrottle);
        wheelPhysics.SetBrake(brake);
        wheelPhysics.SetSteering(steering);
        wheelPhysics.SetHandbrake(handbrake);
    }

    public void SetThrottle(float value)
    {
        throttle = Mathf.Clamp01(value);
    }

    public void SetBrake(float value)
    {
        brake = Mathf.Clamp01(value);
    }

    public void SetSteering(float value)
    {
        steering = Mathf.Clamp(value, -1f, 1f);
    }

    public void SetHandbrake(float value)
    {
        handbrake = Mathf.Clamp01(value);
    }

    public bool SelectGear(Gear gear)
    {
        if (gear == currentGear)
            return true;

        if (gear == Gear.Neutral)
        {
            currentGear = Gear.Neutral;
            return true;
        }

        float actualSpeed = wheelPhysics != null
            ? wheelPhysics.SpeedKmh
            : currentSpeedKmh;

        if (actualSpeed > gearChangeSpeedLimitKmh)
        {
            Debug.LogWarning("Stop the bus before changing direction.");
            return false;
        }

        int requestedDirection = gear == Gear.Reverse ? -1 : 1;

        if (requestedDirection != lastSelectedDirection &&
            brake < minimumBrakeToChangeDirection)
        {
            Debug.LogWarning(
                "Press and hold the brake before changing driving direction."
            );
            return false;
        }

        currentGear = gear;
        lastSelectedDirection = requestedDirection;

        return true;
    }

    public void SetAutomaticGearbox()
    {
        gearboxMode = GearboxMode.Automatic;

        if (currentGear == Gear.Neutral ||
            currentGear == Gear.Reverse)
        {
            SelectGear(Gear.First);
        }
    }

    public void SetManualGearbox()
    {
        gearboxMode = GearboxMode.Manual;
    }

    public void EnableAutopilot()
    {
        autopilotEnabled = true;
        drivingMode = DrivingMode.Autopilot;
    }

    public void DisableAutopilot()
    {
        autopilotEnabled = false;
        drivingMode = DrivingMode.Manual;
        throttle = 0f;
        steering = 0f;
    }

    public void TakeManualControl()
    {
        DisableAutopilot();
    }

    public void StopBus()
    {
        throttle = 0f;
        brake = 1f;
    }

    public void ReleaseBrake()
    {
        brake = 0f;
    }
}
