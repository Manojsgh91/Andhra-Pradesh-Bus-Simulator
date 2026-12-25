
using UnityEngine;

public class BusLightingController : MonoBehaviour
{
    public enum HeadlightMode
    {
        Automatic,
        Manual
    }

    [Header("Vehicle References")]
    public BusController busController;
    public BusAirBrakeSystem airBrakeSystem;

    [Header("Headlight Settings")]
    public HeadlightMode headlightMode = HeadlightMode.Automatic;

    public bool isNight;
    public bool manualHeadlightsOn;
    public bool highBeamOn;
    public bool actualHeadlightsOn;

    [Header("Headlight Objects")]
    public Light[] lowBeamLights;
    public Light[] highBeamLights;
    public Light[] parkingLights;

    [Header("Indicator Lights")]
    public Light[] leftIndicators;
    public Light[] rightIndicators;

    [Header("Brake and Reverse Lights")]
    public Light[] brakeLights;
    public Light[] reverseLights;

    [Header("Lighting Controls")]
    public bool leftIndicatorOn;
    public bool rightIndicatorOn;
    public bool hazardLightsOn;
    public bool parkingLightsOn;

    [Header("Blink Settings")]
    [Min(0.1f)]
    public float blinkInterval = 0.45f;

    [Header("Live Status")]
    public bool brakeLightsActive;
    public bool reverseLightsActive;
    public bool indicatorsBlinking;
    public bool actualParkingLightsOn;

    private float blinkTimer;
    private bool blinkState;

    void Awake()
    {
        if (busController == null)
            busController = GetComponent<BusController>();

        if (airBrakeSystem == null)
            airBrakeSystem = GetComponent<BusAirBrakeSystem>();
    }

    void Start()
    {
        UpdateAllLights();
    }

    void Update()
    {
        UpdateBlinking();
        UpdateHeadlights();
        UpdateBrakeLights();
        UpdateReverseLights();
        UpdateParkingLights();
        UpdateIndicators();
    }

    void UpdateHeadlights()
    {
        actualHeadlightsOn =
            headlightMode == HeadlightMode.Automatic
            ? isNight
            : manualHeadlightsOn;

        if (!actualHeadlightsOn)
            highBeamOn = false;

        SetLights(lowBeamLights, actualHeadlightsOn);

        SetLights(
            highBeamLights,
            actualHeadlightsOn && highBeamOn
        );
    }

    void UpdateBrakeLights()
    {
        bool normalBraking =
            busController != null &&
            busController.brake > 0.05f;

        bool parkingBrakeApplied =
            airBrakeSystem != null &&
            airBrakeSystem.parkingBrakeApplied;

        bool emergencyBraking =
            airBrakeSystem != null &&
            airBrakeSystem.emergencyBrakeActive;

        brakeLightsActive =
            normalBraking ||
            parkingBrakeApplied ||
            emergencyBraking;

        SetLights(brakeLights, brakeLightsActive);
    }

    void UpdateReverseLights()
    {
        reverseLightsActive =
            busController != null &&
            busController.currentGear ==
            BusController.Gear.Reverse;

        SetLights(reverseLights, reverseLightsActive);
    }

    void UpdateParkingLights()
    {
        actualParkingLightsOn =
            parkingLightsOn || actualHeadlightsOn;

        SetLights(parkingLights, actualParkingLightsOn);
    }

    void UpdateIndicators()
    {
        bool leftActive =
            hazardLightsOn || leftIndicatorOn;

        bool rightActive =
            hazardLightsOn || rightIndicatorOn;

        SetLights(
            leftIndicators,
            leftActive && blinkState
        );

        SetLights(
            rightIndicators,
            rightActive && blinkState
        );
    }

    void UpdateBlinking()
    {
        indicatorsBlinking =
            leftIndicatorOn ||
            rightIndicatorOn ||
            hazardLightsOn;

        if (!indicatorsBlinking)
        {
            blinkState = false;
            blinkTimer = 0f;
            return;
        }

        blinkTimer += Time.deltaTime;

        float safeInterval = Mathf.Max(0.1f, blinkInterval);

        while (blinkTimer >= safeInterval)
        {
            blinkTimer -= safeInterval;
            blinkState = !blinkState;
        }
    }

    void SetLights(Light[] lights, bool enabled)
    {
        if (lights == null)
            return;

        foreach (Light vehicleLight in lights)
        {
            if (vehicleLight != null)
                vehicleLight.enabled = enabled;
        }
    }

    public void SetAutomaticHeadlights()
    {
        headlightMode = HeadlightMode.Automatic;
        UpdateHeadlights();
        UpdateParkingLights();
    }

    public void SetManualHeadlights()
    {
        headlightMode = HeadlightMode.Manual;
        UpdateHeadlights();
        UpdateParkingLights();
    }

    public void SetNightMode(bool night)
    {
        isNight = night;
        UpdateHeadlights();
        UpdateParkingLights();
    }

    public void ToggleHeadlights()
    {
        manualHeadlightsOn = !manualHeadlightsOn;

        if (headlightMode == HeadlightMode.Manual)
        {
            UpdateHeadlights();
            UpdateParkingLights();
        }
    }

    public void ToggleHighBeam()
    {
        if (!actualHeadlightsOn)
            return;

        highBeamOn = !highBeamOn;
        UpdateHeadlights();
    }

    public void ToggleParkingLights()
    {
        parkingLightsOn = !parkingLightsOn;
        UpdateParkingLights();
    }

    public void ToggleLeftIndicator()
    {
        hazardLightsOn = false;
        leftIndicatorOn = !leftIndicatorOn;

        if (leftIndicatorOn)
            rightIndicatorOn = false;
    }

    public void ToggleRightIndicator()
    {
        hazardLightsOn = false;
        rightIndicatorOn = !rightIndicatorOn;

        if (rightIndicatorOn)
            leftIndicatorOn = false;
    }

    public void ToggleHazardLights()
    {
        hazardLightsOn = !hazardLightsOn;

        if (hazardLightsOn)
        {
            leftIndicatorOn = false;
            rightIndicatorOn = false;
        }
    }

    public void CancelIndicators()
    {
        leftIndicatorOn = false;
        rightIndicatorOn = false;
        hazardLightsOn = false;

        UpdateIndicators();
    }

    public void CancelTurnIndicator()
    {
        leftIndicatorOn = false;
        rightIndicatorOn = false;

        UpdateIndicators();
    }

    public void TurnOffAllLights()
    {
        manualHeadlightsOn = false;
        highBeamOn = false;
        parkingLightsOn = false;

        headlightMode = HeadlightMode.Manual;

        CancelIndicators();

        UpdateHeadlights();
        UpdateParkingLights();
    }

    void UpdateAllLights()
    {
        UpdateHeadlights();
        UpdateParkingLights();
        UpdateIndicators();
        UpdateBrakeLights();
        UpdateReverseLights();
    }
}
