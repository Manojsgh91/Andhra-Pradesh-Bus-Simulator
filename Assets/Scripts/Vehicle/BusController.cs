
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
    [Range(0f, 1f)] public float clutchInput;

    [Header("Transmission")]
    public Gear currentGear = Gear.First;

    [Header("Gear Safety")]
    [Min(0f)] public float gearChangeSpeedLimitKmh = 1f;
    [Range(0f, 1f)] public float minimumBrakeToChangeDirection = 0.2f;
    [Range(0f, 1f)] public float minimumClutchToShift = 0.8f;

    private int lastSelectedDirection = 1;

    [Header("Speed Limits")]
    [Min(1f)] public float maximumForwardSpeedKmh = 80f;
    [Min(1f)] public float maximumReverseSpeedKmh = 15f;
    public float currentSpeedKmh;

    [Header("Automatic Gearbox")]
    [Min(1f)] public float firstGearLimit = 12f;
    [Min(1f)] public float secondGearLimit = 25f;
    [Min(1f)] public float thirdGearLimit = 40f;
    [Min(1f)] public float fourthGearLimit = 60f;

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
        drivingMode = autopilotEnabled ? DrivingMode.Autopilot : DrivingMode.Manual;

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
        float speed = Mathf.Abs(wheelPhysics.ForwardSpeedKmh);
        Gear targetGear;

        if (speed < firstGearLimit)
            targetGear = Gear.First;
        else if (speed < secondGearLimit)
            targetGear = Gear.Second;
        else if (speed < thirdGearLimit)
            targetGear = Gear.Third;
        else if (speed < fourthGearLimit)
            targetGear = Gear.Fourth;
        else
            targetGear = Gear.Fifth;

        currentGear = targetGear;
        lastSelectedDirection = 1;
    }

    void ApplyDrivingControls()
    {
        allowedThrottle = throttle;

        if (engineController != null && !engineController.engineRunning)
            allowedThrottle = 0f;

        if (brake > 0.02f || handbrake > 0.5f)
            allowedThrottle = 0f;

        if (wheelPhysics.ParkingBrakeApplied || !wheelPhysics.AirPressureReady)
            allowedThrottle = 0f;

        float forwardSpeed = wheelPhysics.ForwardSpeedKmh;

        if (currentGear == Gear.Neutral)
        {
            allowedThrottle = 0f;
        }
        else if (currentGear == Gear.Reverse)
        {
            if (forwardSpeed <= -maximumReverseSpeedKmh)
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

    public void SetThrottle(float value) { throttle = Mathf.Clamp01(value); }
    public void SetBrake(float value) { brake = Mathf.Clamp01(value); }
    public void SetSteering(float value) { steering = Mathf.Clamp(value, -1f, 1f); }
    public void SetHandbrake(float value) { handbrake = Mathf.Clamp01(value); }
    public void SetClutch(float value) { clutchInput = Mathf.Clamp01(value); }

    public bool SelectGear(Gear gear)
    {
        if (gear == currentGear)
            return true;

        if (gear == Gear.Neutral)
        {
            currentGear = Gear.Neutral;
            return true;
        }

        float speed = wheelPhysics != null ? wheelPhysics.SpeedKmh : currentSpeedKmh;
        int requestedDirection = gear == Gear.Reverse ? -1 : 1;
        int currentDirection = currentGear == Gear.Reverse ? -1 :
                               currentGear == Gear.Neutral ? 0 : 1;

        bool changingDirection = currentDirection != 0 &&
                                 requestedDirection != currentDirection;

        if (changingDirection || currentGear == Gear.Neutral)
        {
            if (speed > gearChangeSpeedLimitKmh)
            {
                Debug.LogWarning("Stop the bus before changing between forward and reverse.");
                return false;
            }

            if (brake < minimumBrakeToChangeDirection)
            {
                Debug.LogWarning("Press the brake before selecting forward or reverse.");
                return false;
            }
        }
        else if (gearboxMode == GearboxMode.Manual)
        {
            if (clutchInput < minimumClutchToShift)
            {
                Debug.LogWarning("Press and hold the clutch before changing a manual gear.");
                return false;
            }

            if (Mathf.Abs((int)gear - (int)currentGear) > 1)
            {
                Debug.LogWarning("Manual gearbox: select the next or previous gear.");
                return false;
            }
        }

        currentGear = gear;
        lastSelectedDirection = requestedDirection;
        return true;
    }

    public void SetAutomaticGearbox()
    {
        gearboxMode = GearboxMode.Automatic;
        clutchInput = 0f;

        if (currentGear == Gear.Neutral || currentGear == Gear.Reverse)
            SelectGear(Gear.First);
    }

    public void SetManualGearbox()
    {
        gearboxMode = GearboxMode.Manual;
        clutchInput = 0f;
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
        clutchInput = 0f;
    }

    public void TakeManualControl() { DisableAutopilot(); }

    public void StopBus()
    {
        throttle = 0f;
        brake = 1f;
    }

    public void ReleaseBrake() { brake = 0f; }
}
