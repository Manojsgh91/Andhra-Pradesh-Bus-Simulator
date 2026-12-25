
using UnityEngine;

public class BusLightingController : MonoBehaviour
{
    public enum HeadlightMode
    {
        Automatic,
        Manual
    }

    [Header("Vehicle")]
    public BusController busController;

    [Header("Headlight Settings")]
    public HeadlightMode headlightMode =
        HeadlightMode.Automatic;

    public bool isNight;
    public bool manualHeadlightsOn;
    public bool highBeamOn;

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
    public float blinkInterval = 0.45f;

    private float blinkTimer;
    private bool blinkState;

    private bool actualHeadlightsOn;

    void Start()
    {
        if (busController == null)
            busController = GetComponent<BusController>();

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

        SetLights(
            lowBeamLights,
            actualHeadlightsOn
        );

        SetLights(
            highBeamLights,
            actualHeadlightsOn && highBeamOn
        );
    }

    void UpdateBrakeLights()
    {
        bool braking = busController != null &&
            (busController.brake > 0.05f ||
             busController.handbrake > 0.05f);

        SetLights(brakeLights, braking);
    }

    void UpdateReverseLights()
    {
        bool reversing = busController != null &&
            busController.currentGear ==
            BusController.Gear.Reverse;

        SetLights(reverseLights, reversing);
    }

    void UpdateParkingLights()
    {
        SetLights(
            parkingLights,
            parkingLightsOn || actualHeadlightsOn
        );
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
        if (!leftIndicatorOn &&
            !rightIndicatorOn &&
            !hazardLightsOn)
        {
            blinkState = false;
            blinkTimer = 0f;
            return;
        }

        blinkTimer += Time.deltaTime;

        if (blinkTimer >= blinkInterval)
        {
            blinkTimer = 0f;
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
    }

    public void SetManualHeadlights()
    {
        headlightMode = HeadlightMode.Manual;
        UpdateHeadlights();
    }

    public void SetNightMode(bool night)
    {
        isNight = night;
        UpdateHeadlights();
    }

    public void ToggleHeadlights()
    {
        manualHeadlightsOn = !manualHeadlightsOn;
        UpdateHeadlights();
    }

    public void ToggleHighBeam()
    {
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
        leftIndicatorOn = !leftIndicatorOn;

        if (leftIndicatorOn)
            rightIndicatorOn = false;
    }

    public void ToggleRightIndicator()
    {
        rightIndicatorOn = !rightIndicatorOn;

        if (rightIndicatorOn)
            leftIndicatorOn = false;
    }

    public void ToggleHazardLights()
    {
        hazardLightsOn = !hazardLightsOn;
    }

    public void CancelIndicators()
    {
        leftIndicatorOn = false;
        rightIndicatorOn = false;
        hazardLightsOn = false;

        UpdateIndicators();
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
