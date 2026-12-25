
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
    public float primaryAirPercentage;
    public float secondaryAirPercentage;

    [Header("Air Brake Status")]
    public bool airPressureReady;
    public bool compressorActive;
    public bool canReleaseParkingBrake;
    public bool parkingBrakeOn;
    public bool lowAirPressureWarning;
    public bool emergencyBrakeWarning;

    public string airBrakeStatus;
    public string parkingBrakeStatus;

    [Header("Vehicle Status")]
    public bool engineRunning;
    public bool engineWarning;
    public bool leftIndicatorOn;
    public bool rightIndicatorOn;
    public bool hazardLightsOn;
    public bool headlightsOn;
    public bool highBeamOn;
    public bool parkingLightsOn;
    public bool brakeLightsOn;
    public bool reverseLightsOn;

    [Header("Driving Status")]
    public string gearDisplay;
    public bool autopilotActive;
    public bool automaticGearbox;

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
        UpdateDrivingStatus();
        CheckWarnings();
    }

    void UpdateSpeedometer()
    {
        if (busController != null)
            speedKmh = busController.currentSpeedKmh;
        else
            speedKmh = 0f;
    }

    void UpdateTachometer()
    {
        if (engineController != null)
        {
            engineRPM = engineController.currentRPM;
            engineRunning = engineController.engineRunning;
        }
        else
        {
            engineRPM = 0f;
            engineRunning = false;
        }

        engineRPM = Mathf.Clamp(engineRPM, 0f, maximumRPM);
    }

    void UpdateAirPressure()
    {
        if (airBrakeSystem == null)
        {
            airPressure = 0f;
            primaryAirPressure = 0f;
            secondaryAirPressure = 0f;
            primaryAirPercentage = 0f;
            secondaryAirPercentage = 0f;
            airPressureReady = false;
            compressorActive = false;
            canReleaseParkingBrake = false;
            airBrakeStatus = "AIR SYSTEM NOT CONNECTED";
            parkingBrakeStatus = "AIR SYSTEM NOT CONNECTED";
            return;
        }

        primaryAirPressure = airBrakeSystem.primaryPressure;
        secondaryAirPressure = airBrakeSystem.secondaryPressure;
        airPressure = airBrakeSystem.AveragePressure;

        airPressureReady = airBrakeSystem.airPressureReady;
        compressorActive = airBrakeSystem.compressorActive;
        canReleaseParkingBrake =
            airBrakeSystem.canReleaseParkingBrake;

        primaryAirPercentage = GetPrimaryAirPercentage();
        secondaryAirPercentage = GetSecondaryAirPercentage();

        airBrakeStatus = GetAirPressureStatus();
        parkingBrakeStatus = GetParkingBrakeStatus();
    }

    void UpdateVehicleStatus()
    {
        if (airBrakeSystem != null)
        {
            parkingBrakeOn = airBrakeSystem.parkingBrakeApplied;
            lowAirPressureWarning =
                airBrakeSystem.lowPressureWarningActive;
            emergencyBrakeWarning =
                airBrakeSystem.emergencyBrakeActive;
        }
        else
        {
            parkingBrakeOn = false;
            lowAirPressureWarning = false;
            emergencyBrakeWarning = false;
        }

        if (lightingController != null)
        {
            leftIndicatorOn = lightingController.leftIndicatorOn;
            rightIndicatorOn = lightingController.rightIndicatorOn;
            hazardLightsOn = lightingController.hazardLightsOn;
            headlightsOn = lightingController.actualHeadlightsOn;
            highBeamOn = lightingController.highBeamOn;
            parkingLightsOn = lightingController.parkingLightsOn;
            brakeLightsOn = lightingController.brakeLightsActive;
            reverseLightsOn = lightingController.reverseLightsActive;
        }
        else
        {
            leftIndicatorOn = false;
            rightIndicatorOn = false;
            hazardLightsOn = false;
            headlightsOn = false;
            highBeamOn = false;
            parkingLightsOn = false;
            brakeLightsOn = false;
            reverseLightsOn = false;
        }
    }

    void UpdateDrivingStatus()
    {
        if (busController == null)
        {
            gearDisplay = "N";
            autopilotActive = false;
            automaticGearbox = false;
            return;
        }

        gearDisplay = GetGearDisplay();
        autopilotActive = busController.autopilotEnabled;

        automaticGearbox =
            busController.gearboxMode ==
            BusController.GearboxMode.Automatic;
    }

    void CheckWarnings()
    {
        engineWarning = engineTemperature >= maximumTemperature;

        fuelLevel = Mathf.Clamp(fuelLevel, 0f, maximumFuel);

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

    public string GetParkingBrakeStatus()
    {
        if (airBrakeSystem == null)
            return "AIR SYSTEM NOT CONNECTED";

        if (airBrakeSystem.emergencyBrakeActive)
            return "EMERGENCY BRAKE ACTIVE";

        if (!airBrakeSystem.airPressureReady)
            return "BUILDING AIR PRESSURE";

        if (airBrakeSystem.parkingBrakeApplied)
            return "PARKING BRAKE APPLIED";

        return "PARKING BRAKE RELEASED";
    }

    public float GetPrimaryAirPercentage()
    {
        if (maximumAirPressure <= 0f)
            return 0f;

        return Mathf.Clamp01(
            primaryAirPressure / maximumAirPressure
        ) * 100f;
    }

    public float GetSecondaryAirPercentage()
    {
        if (maximumAirPressure <= 0f)
            return 0f;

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
