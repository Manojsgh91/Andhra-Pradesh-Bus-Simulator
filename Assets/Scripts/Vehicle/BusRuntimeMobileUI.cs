
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class BusRuntimeMobileUI : MonoBehaviour
{
    [Header("Vehicle References")]
    public BusController busController;
    public BusDrivingUI drivingUI;
    public BusMobileControls mobileControls;
    public BusEngineController engineController;
    public BusAudioController audioController;
    public BusLightingController lightingController;
    public BusDashboard dashboard;

    [Header("Interface Settings")]
    public bool generateOnStart = true;
    public float buttonWidth = 150f;
    public float buttonHeight = 85f;
    public int interfaceFontSize = 24;

    [Header("Generated Interface")]
    public Canvas generatedCanvas;

    private Text dashboardText;
    private Font interfaceFont;

    void Awake()
    {
        FindVehicleComponents();
    }

    void Start()
    {
        if (generateOnStart)
            GenerateInterface();
    }

    void Update()
    {
        UpdateDashboardDisplay();
    }

    void FindVehicleComponents()
    {
        if (busController == null)
            busController = GetComponent<BusController>();

        if (drivingUI == null)
            drivingUI = GetComponent<BusDrivingUI>();

        if (mobileControls == null)
            mobileControls = GetComponent<BusMobileControls>();

        if (engineController == null)
            engineController = GetComponent<BusEngineController>();

        if (audioController == null)
            audioController = GetComponent<BusAudioController>();

        if (lightingController == null)
            lightingController = GetComponent<BusLightingController>();

        if (dashboard == null)
            dashboard = GetComponent<BusDashboard>();
    }

    public void GenerateInterface()
    {
        if (generatedCanvas != null)
            return;

        interfaceFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject canvasObject = new GameObject("Bus Mobile Driving Canvas");

        generatedCanvas = canvasObject.AddComponent<Canvas>();
        generatedCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        generatedCanvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        CreateEventSystem();

        CreateDashboard();
        CreateSteeringControl();
        CreatePedalControls();
        CreateDrivingButtons();
        CreateVehicleButtons();
    }

    void CreateEventSystem()
    {
        if (EventSystem.current != null)
            return;

        GameObject eventObject = new GameObject("Bus UI Event System");

        eventObject.AddComponent<EventSystem>();
        eventObject.AddComponent<StandaloneInputModule>();
    }

    GameObject CreatePanel(
        string objectName,
        Vector2 anchor,
        Vector2 position,
        Vector2 size,
        Color colour)
    {
        GameObject panel = new GameObject(objectName);
        panel.transform.SetParent(generatedCanvas.transform, false);

        RectTransform rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = panel.AddComponent<Image>();
        image.color = colour;

        return panel;
    }

    Button CreateButton(
        string label,
        Vector2 anchor,
        Vector2 position,
        System.Action onClick,
        System.Action<bool> holdAction = null)
    {
        GameObject buttonObject = CreatePanel(
            label + " Button",
            anchor,
            position,
            new Vector2(buttonWidth, buttonHeight),
            new Color(0.08f, 0.10f, 0.14f, 0.85f)
        );

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonObject.GetComponent<Image>();

        ColorBlock colours = button.colors;
        colours.normalColor = new Color(0.15f, 0.18f, 0.23f, 0.95f);
        colours.highlightedColor = new Color(0.28f, 0.35f, 0.45f, 1f);
        colours.pressedColor = new Color(0.35f, 0.55f, 0.75f, 1f);
        button.colors = colours;

        Text text = CreateText(
            label,
            buttonObject.transform,
            Vector2.zero,
            Vector2.one,
            interfaceFontSize
        );

        text.alignment = TextAnchor.MiddleCenter;

        if (holdAction != null)
            AddHoldEvents(buttonObject, holdAction);
        else if (onClick != null)
            button.onClick.AddListener(() => onClick());

        return button;
    }

    Text CreateText(
        string content,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        int fontSize)
    {
        GameObject textObject = new GameObject("Text");
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Text text = textObject.AddComponent<Text>();
        text.text = content;
        text.font = interfaceFont;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;

        return text;
    }

    void AddHoldEvents(
        GameObject buttonObject,
        System.Action<bool> holdAction)
    {
        EventTrigger trigger = buttonObject.AddComponent<EventTrigger>();
        trigger.triggers = new List<EventTrigger.Entry>();

        EventTrigger.Entry down = new EventTrigger.Entry();
        down.eventID = EventTriggerType.PointerDown;
        down.callback.AddListener(
            (data) => holdAction(true)
        );

        EventTrigger.Entry up = new EventTrigger.Entry();
        up.eventID = EventTriggerType.PointerUp;
        up.callback.AddListener(
            (data) => holdAction(false)
        );

        EventTrigger.Entry exit = new EventTrigger.Entry();
        exit.eventID = EventTriggerType.PointerExit;
        exit.callback.AddListener(
            (data) => holdAction(false)
        );

        trigger.triggers.Add(down);
        trigger.triggers.Add(up);
        trigger.triggers.Add(exit);
    }

    void CreateDashboard()
    {
        GameObject panel = CreatePanel(
            "Driving Information",
            new Vector2(0f, 1f),
            new Vector2(25f, -25f),
            new Vector2(430f, 115f),
            new Color(0f, 0f, 0f, 0.65f)
        );

        dashboardText = CreateText(
            "BUS SIMULATOR",
            panel.transform,
            Vector2.zero,
            Vector2.one,
            25
        );
    }

    void UpdateDashboardDisplay()
    {
        if (dashboardText == null)
            return;

        float speed = busController != null
            ? busController.currentSpeedKmh : 0f;

        string gear = busController != null
            ? busController.currentGear.ToString() : "N";

        float rpm = engineController != null
            ? engineController.currentRPM : 0f;

        string engine = engineController != null &&
                        engineController.engineRunning
            ? "RUNNING" : "STOPPED";

        string air = drivingUI != null
            ? drivingUI.parkingBrakeMessage : "CHECK BRAKES";

        dashboardText.text =
            "SPEED: " + Mathf.RoundToInt(speed) + " km/h\n" +
            "GEAR: " + gear + "    RPM: " + Mathf.RoundToInt(rpm) + "\n" +
            "ENGINE: " + engine + "\n" + air;
    }

    void CreateSteeringControl()
    {
        GameObject sliderObject = CreatePanel(
            "Steering Control",
            new Vector2(0f, 0f),
            new Vector2(220f, 115f),
            new Vector2(380f, 45f),
            new Color(0.1f, 0.1f, 0.1f, 0.8f)
        );

        Slider slider = sliderObject.AddComponent<Slider>();

        slider.minValue = -1f;
        slider.maxValue = 1f;
        slider.value = 0f;
        slider.wholeNumbers = false;
        slider.direction = Slider.Direction.LeftToRight;

        GameObject fillObject = new GameObject("Steering Fill");
        fillObject.transform.SetParent(sliderObject.transform, false);

        RectTransform fillRect = fillObject.AddComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0.25f);
        fillRect.anchorMax = new Vector2(1f, 0.75f);
        fillRect.offsetMin = new Vector2(10f, 0f);
        fillRect.offsetMax = new Vector2(-10f, 0f);

        Image fillImage = fillObject.AddComponent<Image>();
        fillImage.color = new Color(0.2f, 0.65f, 1f, 0.8f);

        GameObject handleObject = new GameObject("Steering Handle");
        handleObject.transform.SetParent(sliderObject.transform, false);

        RectTransform handleRect = handleObject.AddComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(35f, 55f);

        Image handleImage = handleObject.AddComponent<Image>();
        handleImage.color = Color.white;

        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;

        slider.onValueChanged.AddListener(SetSteering);
    }

    void SetSteering(float value)
    {
        if (mobileControls != null)
        {
            mobileControls.SetSteeringWheelMode();
            mobileControls.SetSteeringWheelInput(value);
        }
        else if (busController != null)
        {
            busController.SetSteering(value);
        }
    }

    void CreatePedalControls()
    {
        Vector2 bottomRight = new Vector2(1f, 0f);

        CreateButton(
            "ACCELERATOR",
            bottomRight,
            new Vector2(-115f, 110f),
            null,
            SetAccelerator
        );

        CreateButton(
            "BRAKE",
            bottomRight,
            new Vector2(-285f, 110f),
            null,
            SetBrake
        );

        CreateButton(
            "HORN",
            bottomRight,
            new Vector2(-115f, 215f),
            null,
            SetHorn
        );
    }

    void SetAccelerator(bool pressed)
    {
        if (drivingUI == null)
            return;

        if (pressed)
            drivingUI.PressAccelerator();
        else
            drivingUI.ReleaseAccelerator();
    }

    void SetBrake(bool pressed)
    {
        if (drivingUI == null)
            return;

        if (pressed)
            drivingUI.PressBrake();
        else
            drivingUI.ReleaseBrake();
    }

    void SetHorn(bool pressed)
    {
        if (audioController == null)
            return;

        if (pressed)
            audioController.StartHorn();
        else
            audioController.StopHorn();
    }

    void CreateDrivingButtons()
    {
        Vector2 bottomLeft = new Vector2(0f, 0f);

        CreateButton(
            "REVERSE",
            bottomLeft,
            new Vector2(115f, 255f),
            () => { if (drivingUI != null) drivingUI.SelectReverse(); }
        );

        CreateButton(
            "NEUTRAL",
            bottomLeft,
            new Vector2(275f, 255f),
            () => { if (drivingUI != null) drivingUI.SelectNeutral(); }
        );

        CreateButton(
            "DRIVE",
            bottomLeft,
            new Vector2(115f, 155f),
            () => { if (drivingUI != null) drivingUI.SelectDrive(); }
        );

        CreateButton(
            "ENGINE",
            bottomLeft,
            new Vector2(275f, 155f),
            ToggleEngine
        );

        CreateButton(
            "PARK BRAKE",
            bottomLeft,
            new Vector2(115f, 55f),
            ToggleParkingBrake
        );

        CreateButton(
            "MANUAL",
            bottomLeft,
            new Vector2(275f, 55f),
            ToggleGearbox
        );
    }

    void ToggleEngine()
    {
        if (engineController == null)
            return;

        if (engineController.engineRunning)
            engineController.StopEngine();
        else
            engineController.StartEngine();
    }

    void ToggleParkingBrake()
    {
        if (drivingUI == null)
            return;

        if (drivingUI.parkingBrakeReleased)
            drivingUI.ApplyParkingBrake();
        else
            drivingUI.ReleaseParkingBrake();
    }

    void ToggleGearbox()
    {
        if (busController == null)
            return;

        if (busController.gearboxMode == BusController.GearboxMode.Automatic)
        {
            busController.SetManualGearbox();
        }
        else
        {
            busController.SetAutomaticGearbox();
        }
    }

    void CreateVehicleButtons()
    {
        Vector2 topRight = new Vector2(1f, 1f);

        CreateButton(
            "LEFT INDICATOR",
            topRight,
            new Vector2(-145f, -145f),
            () => { if (lightingController != null) lightingController.ToggleLeftIndicator(); }
        );

        CreateButton(
            "RIGHT INDICATOR",
            topRight,
            new Vector2(-315f, -145f),
            () => { if (lightingController != null) lightingController.ToggleRightIndicator(); }
        );

        CreateButton(
            "HAZARDS",
            topRight,
            new Vector2(-145f, -245f),
            () => { if (lightingController != null) lightingController.ToggleHazardLights(); }
        );

        CreateButton(
            "LIGHTS",
            topRight,
            new Vector2(-315f, -245f),
            ToggleLights
        );
    }

    void ToggleLights()
    {
        if (lightingController == null)
            return;

        lightingController.SetManualHeadlights();
        lightingController.ToggleHeadlights();
    }
}
