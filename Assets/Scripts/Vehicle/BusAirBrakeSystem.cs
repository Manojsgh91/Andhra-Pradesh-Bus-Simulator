
using UnityEngine;

public class BusAirBrakeSystem : MonoBehaviour
{
    [Header("Air Reservoirs")]
    public float primaryPressure;
    public float secondaryPressure;

    public float maximumPressure = 10.5f;
    public float compressorCutInPressure = 8f;
    public float compressorCutOutPressure = 10.5f;

    [Header("Safety Pressure")]
    public float minimumReleasePressure = 6.5f;
    public float lowPressureWarning = 5.5f;
    public float emergencyPressure = 4.5f;

    [Header("Compressor")]
    public bool engineRunning;
    public float compressorRate = 0.8f;
    public bool compressorActive;

    [Header("Brake Controls")]
    [Range(0f, 1f)] public float serviceBrakeInput;
    public bool parkingBrakeApplied = true;
    public bool emergencyBrakeActive;

    [Header("Air Consumption")]
    public float serviceBrakeConsumption = 0.12f;
    public float naturalLeakRate = 0.005f;

    [Header("System Status")]
    public bool airPressureReady;
    public bool lowPressureWarningActive;
    public bool canReleaseParkingBrake;
    public bool canDrive;

    public float AveragePressure
    {
        get { return (primaryPressure + secondaryPressure) / 2f; }
    }

    public float EffectiveBrakeDemand
    {
        get
        {
            if (emergencyBrakeActive || parkingBrakeApplied)
                return 1f;

            return serviceBrakeInput;
        }
    }

    void Start()
    {
        primaryPressure = 0f;
        secondaryPressure = 0f;
        parkingBrakeApplied = true;
        emergencyBrakeActive = false;
        UpdateSystemStatus();
    }

    void Update()
    {
        SimulateCompressor();
        SimulateAirConsumption();
        CheckSafetyConditions();
        UpdateSystemStatus();
    }

    void SimulateCompressor()
    {
        compressorActive =
            engineRunning &&
            (primaryPressure < compressorCutInPressure ||
             secondaryPressure < compressorCutInPressure);

        if (!compressorActive)
            return;

        if (primaryPressure < compressorCutOutPressure)
        {
            primaryPressure = Mathf.MoveTowards(
                primaryPressure,
                maximumPressure,
                compressorRate * Time.deltaTime
            );
        }

        if (secondaryPressure < compressorCutOutPressure)
        {
            secondaryPressure = Mathf.MoveTowards(
                secondaryPressure,
                maximumPressure,
                compressorRate * Time.deltaTime
            );
        }
    }

    void SimulateAirConsumption()
    {
        float consumption =
            serviceBrakeInput * serviceBrakeConsumption * Time.deltaTime;

        primaryPressure = Mathf.Max(
            0f,
            primaryPressure - consumption
        );

        secondaryPressure = Mathf.Max(
            0f,
            secondaryPressure - consumption
        );

        if (!engineRunning)
        {
            primaryPressure = Mathf.Max(
                0f,
                primaryPressure - naturalLeakRate * Time.deltaTime
            );

            secondaryPressure = Mathf.Max(
                0f,
                secondaryPressure - naturalLeakRate * Time.deltaTime
            );
        }
    }

    void CheckSafetyConditions()
    {
        if (AveragePressure <= emergencyPressure)
        {
            emergencyBrakeActive = true;
            parkingBrakeApplied = true;
        }

        // Emergency protection resets only after pressure recovers.
        if (emergencyBrakeActive &&
            primaryPressure >= minimumReleasePressure &&
            secondaryPressure >= minimumReleasePressure)
        {
            emergencyBrakeActive = false;
        }
    }

    void UpdateSystemStatus()
    {
        airPressureReady =
            primaryPressure >= minimumReleasePressure &&
            secondaryPressure >= minimumReleasePressure;

        lowPressureWarningActive =
            primaryPressure <= lowPressureWarning ||
            secondaryPressure <= lowPressureWarning;

        canReleaseParkingBrake =
            airPressureReady && !emergencyBrakeActive;

        canDrive =
            canReleaseParkingBrake && !parkingBrakeApplied;
    }

    public void SetEngineRunning(bool running)
    {
        engineRunning = running;
    }

    public bool ReleaseParkingBrake()
    {
        if (!canReleaseParkingBrake)
        {
            Debug.LogWarning(
                "Cannot release parking brake: air pressure is too low."
            );

            return false;
        }

        parkingBrakeApplied = false;
        UpdateSystemStatus();
        return true;
    }

    public void ApplyParkingBrake()
    {
        parkingBrakeApplied = true;
        UpdateSystemStatus();
    }

    public void SetServiceBrake(float value)
    {
        serviceBrakeInput = Mathf.Clamp01(value);
    }

    public void ReleaseServiceBrake()
    {
        serviceBrakeInput = 0f;
    }

    public void SimulateAirLeak(float leakAmount)
    {
        float leak = Mathf.Max(0f, leakAmount);

        primaryPressure = Mathf.Max(0f, primaryPressure - leak);
        secondaryPressure = Mathf.Max(0f, secondaryPressure - leak);
    }

    public void RefillAir()
    {
        primaryPressure = maximumPressure;
        secondaryPressure = maximumPressure;

        emergencyBrakeActive = false;
        UpdateSystemStatus();
    }

    public string GetPressureStatus()
    {
        if (emergencyBrakeActive)
            return "EMERGENCY BRAKE";

        if (lowPressureWarningActive)
            return "LOW AIR PRESSURE";

        if (!airPressureReady)
            return "BUILDING AIR PRESSURE";

        if (parkingBrakeApplied)
            return "PARKING BRAKE ON";

        return "AIR PRESSURE NORMAL";
    }
}
