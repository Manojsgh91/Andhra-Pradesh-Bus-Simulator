
using UnityEngine;

public class BusController : MonoBehaviour
{
    public enum DrivingMode
    {
        Manual,
        Autopilot
    }

    public enum GearboxMode
    {
        Automatic,
        Manual
    }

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

    [Header("Wheel Physics")]
    public BusWheelPhysics wheelPhysics;

    [Header("Driving Controls")]
    [Range(0f, 1f)]
    public float throttle;

    [Range(0f, 1f)]
    public float brake;

    [Range(-1f, 1f)]
    public float steering;

    [Range(0f, 1f)]
    public float handbrake;

    [Header("Transmission")]
    public Gear currentGear = Gear.Neutral;
    public float gearChangeSpeed = 5f;
    public float maximumAutomaticSpeed = 25f;
    public bool clutchPressed;

    [Header("Speed")]
    public float currentSpeedKmh;

    [Header("Autopilot")]
    public bool autopilotEnabled;

    private float gearChangeTimer;

    void Awake()
    {
        if (wheelPhysics == null)
            wheelPhysics = GetComponent<BusWheelPhysics>();
    }

    void Update()
    {
        if (wheelPhysics == null)
            return;

        currentSpeedKmh = wheelPhysics.SpeedKmh;

        if (autopilotEnabled)
        {
            drivingMode = DrivingMode.Autopilot;
        }
        else
        {
            drivingMode = DrivingMode.Manual;
        }

        if (gearboxMode == GearboxMode.Automatic)
        {
            UpdateAutomaticGearbox();
        }

        UpdateWheelControls();
    }

    void UpdateAutomaticGearbox()
    {
        if (currentGear == Gear.Reverse ||
            currentGear == Gear.Neutral)
            return;

        if (currentSpeedKmh < 1f && throttle < 0.05f)
        {
            currentGear = Gear.First;
            return;
        }

        if (currentSpeedKmh < 8f)
            currentGear = Gear.First;
        else if (currentSpeedKmh < 15f)
            currentGear = Gear.Second;
        else if (currentSpeedKmh < 22f)
            currentGear = Gear.Third;
        else if (currentSpeedKmh < 30f)
            currentGear = Gear.Fourth;
        else
            currentGear = Gear.Fifth;
    }

    void UpdateWheelControls()
    {
        int direction = (int)currentGear;

        wheelPhysics.SetDriveDirection(direction);
        wheelPhysics.SetThrottle(throttle);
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

    public void SelectGear(Gear gear)
    {
        if (currentSpeedKmh > 1f &&
            gear != Gear.Neutral &&
            gear != currentGear)
            return;

        currentGear = gear;
    }

    public void SetAutomaticGearbox()
    {
        gearboxMode = GearboxMode.Automatic;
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
}
