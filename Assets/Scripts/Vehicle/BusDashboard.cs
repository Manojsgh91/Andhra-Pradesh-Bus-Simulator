
using UnityEngine;

public class BusDashboard : MonoBehaviour
{
    [Header("Vehicle References")]
    public BusController busController;
    public BusEngineController engineController;
    public BusAirBrakeSystem airBrakeSystem;
    public BusLightingController lightingController;

    [Header("Dashboard Readings")]
    public float speedKmh;
    public float engineRPM;
    public float fuelLevel = 100f;
    public float engineTemperature = 80f;

    [Header("Air Pressure Gauges")]
    public float airPressure;
    public float primaryAirPressure;
    public float secondaryAirPressure;

    [Header("Vehicle Status")]
    public bool engineRunning;
    public bool engineWarning;
    public bool lowAirPressureWarning;
    public bool emergencyBrakeWarning;
    public bool parkingBrakeOn;
    public bool leftIndicatorOn;
    public bool rightIndicatorOn;
    public bool headlightsOn;

    [Header("Gauge Settings")]
    public float maximumRPM = 2500f;
    public float maximumFuel = 100f;
    public float maximumTemperature = 120f;
    public float maximumAirPressure = 10.5f;

    void Awake()
    {
        if (busController == null)
            busController = GetComponent<BusController>();

        if (engineController == null)
            engineController = GetComponent<BusEngineController>();

        if (airBrakeSystem == null)
            airBrakeSystem = GetComponent<BusAirBrakeSystem>();

        if (lightingController == null)
            lightingController = GetComponent<BusLightingController>();
    }

    void Update()
    {
        UpdateSpeedometer();
        UpdateTachometer();
        UpdateAirPressure();
        UpdateVehicleStatus();
        CheckWarnings();
    }

    void UpdateSpeedometer()
    {
        if (busController != null)
            speedKmh = busController.currentSpeedKmh;
    }

    void UpdateTachometer()
    {
        if (engineController != null)
        {
            engineRPM = engineController.currentRPM;
            engineRunning = engineController.engineRunning;
        }

        engineRPM = Mathf.Clamp(
            engineRPM, 0f, maximumRPM
        );
    }

    void UpdateAirPressure()
    {
        if (airBrakeSystem == null)
            return;

        primaryAirPressure =
            airBrakeSystem.primaryPressure;

        secondaryAirPressure =
            airBrakeSystem.secondaryPressure;

        airPressure =
            airBrakeSystem.AveragePressure;
    }

    void UpdateVehicleStatus()
    {
        if (airBrakeSystem != null)
        {
            parkingBrakeOn =
                airBrakeSystem.parkingBrakeApplied;

            lowAirPressureWarning =
                airBrakeSystem.lowPressureWarningActive;

            emergencyBrakeWarning =
                airBrakeSystem.emergencyBrakeActive;
        }

        if (lightingController != null)
        {
            leftIndicatorOn =
                lightingController.leftIndicatorOn;

            rightIndicatorOn =
                lightingController.rightIndicatorOn;

            headlightsOn =
                lightingController.manualHeadlightsOn;
        }
    }

    void CheckWarnings()
    {
        engineWarning =
            engineTemperature >= maximumTemperature;

        if (airBrakeSystem != null)
        {
            lowAirPressureWarning =
                airBrakeSystem.lowPressureWarningActive;

            emergencyBrakeWarning =
                airBrakeSystem.emergencyBrakeActive;
        }

        fuelLevel = Mathf.Clamp(
            fuelLevel, 0f, maximumFuel
        );

        engineTemperature = Mathf.Clamp(
            engineTemperature, 0f, maximumTemperature
        );
    }

    public string GetAirPressureStatus()
    {
        if (airBrakeSystem == null)
            return "AIR SYSTEM NOT CONNECTED";

        return airBrakeSystem.GetPressureStatus();
    }

    public float GetPrimaryAirPercentage()
    {
        return Mathf.Clamp01(
            primaryAirPressure / maximumAirPressure
        ) * 100f;
    }

    public float GetSecondaryAirPercentage()
    {
        return Mathf.Clamp01(
            secondaryAirPressure / maximumAirPressure
        ) * 100f;
    }

    public string GetGearDisplay()
    {
        if (busController == null)
            return "N";

        switch (busController.currentGear)
        {
            case BusController.Gear.Reverse: return "R";
            case BusController.Gear.Neutral: return "N";
            case BusController.Gear.First: return "1";
            case BusController.Gear.Second: return "2";
            case BusController.Gear.Third: return "3";
            case BusController.Gear.Fourth: return "4";
            case BusController.Gear.Fifth: return "5";
            default: return "N";
        }
    }

    public float GetFuelPercentage()
    {
        return maximumFuel > 0f
            ? fuelLevel / maximumFuel * 100f : 0f;
    }

    public float GetAirPressurePercentage()
    {
        return maximumAirPressure > 0f
            ? airPressure / maximumAirPressure * 100f : 0f;
    }

    public float GetRPMPercentage()
    {
        return maximumRPM > 0f
            ? engineRPM / maximumRPM * 100f : 0f;
    }
}
