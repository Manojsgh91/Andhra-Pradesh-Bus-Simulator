
using UnityEngine;

public class BusDashboard : MonoBehaviour
{
    [Header("Vehicle References")]
    public BusController busController;
    public BusEngineController engineController;

    [Header("Dashboard Readings")]
    public float speedKmh;
    public float engineRPM;
    public float fuelLevel = 100f;
    public float engineTemperature = 80f;
    public float airPressure = 8f;

    [Header("Vehicle Status")]
    public bool engineRunning = true;
    public bool engineWarning;
    public bool parkingBrakeOn;
    public bool leftIndicatorOn;
    public bool rightIndicatorOn;
    public bool headlightsOn;

    [Header("Gauge Settings")]
    public float maximumRPM = 2500f;
    public float maximumFuel = 100f;
    public float maximumTemperature = 120f;
    public float maximumAirPressure = 12f;

    void Start()
    {
        if (busController == null)
            busController = GetComponent<BusController>();

        if (engineController == null)
            engineController =
                GetComponent<BusEngineController>();
    }

    void Update()
    {
        UpdateSpeedometer();
        UpdateTachometer();
        CheckWarnings();
    }

    void UpdateSpeedometer()
    {
        if (busController != null)
        {
            speedKmh = busController.currentSpeedKmh;
        }
    }

    void UpdateTachometer()
    {
        if (engineController != null)
        {
            engineRPM = engineController.engineRPM;
        }

        engineRPM = Mathf.Clamp(
            engineRPM,
            0f,
            maximumRPM
        );
    }

    void CheckWarnings()
    {
        engineWarning =
            engineTemperature >= maximumTemperature;

        if (airPressure < 5f)
        {
            engineWarning = true;
        }

        fuelLevel = Mathf.Clamp(
            fuelLevel,
            0f,
            maximumFuel
        );

        engineTemperature = Mathf.Clamp(
            engineTemperature,
            0f,
            maximumTemperature
        );

        airPressure = Mathf.Clamp(
            airPressure,
            0f,
            maximumAirPressure
        );
    }

    public string GetGearDisplay()
    {
        if (busController == null)
            return "N";

        switch (busController.currentGear)
        {
            case BusController.Gear.Reverse:
                return "R";

            case BusController.Gear.Neutral:
                return "N";

            case BusController.Gear.First:
                return "1";

            case BusController.Gear.Second:
                return "2";

            case BusController.Gear.Third:
                return "3";

            case BusController.Gear.Fourth:
                return "4";

            case BusController.Gear.Fifth:
                return "5";

            default:
                return "N";
        }
    }

    public float GetFuelPercentage()
    {
        return fuelLevel / maximumFuel * 100f;
    }

    public float GetAirPressurePercentage()
    {
        return airPressure /
            maximumAirPressure * 100f;
    }

    public float GetRPMPercentage()
    {
        return engineRPM / maximumRPM * 100f;
    }
}
