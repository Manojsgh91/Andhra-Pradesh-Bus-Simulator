
using UnityEngine;

public class BusMobileControls : MonoBehaviour
{
    public enum SteeringStyle { SteeringWheel, LeftRightButtons }

    [Header("Bus Controller")]
    public BusController busController;

    [Header("Steering Settings")]
    public SteeringStyle steeringStyle = SteeringStyle.SteeringWheel;
    [Range(0.1f, 1f)] public float steeringSensitivity = 0.7f;
    [Min(0.1f)] public float steeringSmoothness = 5f;
    [Range(0f, 0.3f)] public float steeringDeadZone = 0.03f;
    public bool returnToCentre = true;

    [Header("Steering Wheel Input")]
    [Range(-1f, 1f)] public float steeringWheelInput;

    [Header("Button Input")]
    public bool leftPressed;
    public bool rightPressed;

    [Header("Live Steering")]
    [Range(-1f, 1f)] public float currentSteering;

    private float targetSteering;
    private const string SteeringPreference = "BusSteeringStyle";
    private const string SensitivityPreference = "BusSteeringSensitivity";

    void Awake()
    {
        if (busController == null)
            busController = GetComponent<BusController>();
    }

    void Start()
    {
        steeringStyle = (SteeringStyle)Mathf.Clamp(
            PlayerPrefs.GetInt(SteeringPreference, 0), 0, 1);

        steeringSensitivity = Mathf.Clamp(
            PlayerPrefs.GetFloat(SensitivityPreference, 0.7f), 0.1f, 1f);
    }

    void Update()
    {
        if (busController == null) return;

        if (busController.autopilotEnabled)
        {
            ResetSteeringInput();
            return;
        }

        CalculateTargetSteering();

        currentSteering = Mathf.MoveTowards(
            currentSteering,
            targetSteering,
            Mathf.Max(0.1f, steeringSmoothness) * Time.deltaTime);

        if (Mathf.Abs(currentSteering) < steeringDeadZone)
            currentSteering = 0f;

        busController.SetSteering(currentSteering);
    }

    void CalculateTargetSteering()
    {
        if (steeringStyle == SteeringStyle.SteeringWheel)
        {
            targetSteering = steeringWheelInput * steeringSensitivity;
        }
        else
        {
            float direction = 0f;
            if (leftPressed) direction -= 1f;
            if (rightPressed) direction += 1f;
            targetSteering = direction * steeringSensitivity;
        }

        targetSteering = Mathf.Clamp(targetSteering, -1f, 1f);
    }

    void ResetSteeringInput()
    {
        steeringWheelInput = 0f;
        leftPressed = false;
        rightPressed = false;
        targetSteering = 0f;

        if (returnToCentre)
            currentSteering = 0f;

        if (busController != null)
            busController.SetSteering(0f);
    }

    public void SetSteeringWheelMode()
    {
        steeringStyle = SteeringStyle.SteeringWheel;
        ResetSteeringInput();
        SaveSteeringSetting();
    }

    public void SetButtonSteeringMode()
    {
        steeringStyle = SteeringStyle.LeftRightButtons;
        ResetSteeringInput();
        SaveSteeringSetting();
    }

    public void SetSteeringWheelInput(float value)
    {
        steeringWheelInput = Mathf.Clamp(value, -1f, 1f);
    }

    public void PressLeft() { leftPressed = true; }
    public void ReleaseLeft() { leftPressed = false; }
    public void PressRight() { rightPressed = true; }
    public void ReleaseRight() { rightPressed = false; }

    public void SetSteeringSensitivity(float value)
    {
        steeringSensitivity = Mathf.Clamp(value, 0.1f, 1f);
        PlayerPrefs.SetFloat(SensitivityPreference, steeringSensitivity);
        PlayerPrefs.Save();
    }

    public void SetSteeringSmoothness(float value)
    {
        steeringSmoothness = Mathf.Max(0.1f, value);
    }

    void SaveSteeringSetting()
    {
        PlayerPrefs.SetInt(SteeringPreference, (int)steeringStyle);
        PlayerPrefs.Save();
    }

    void OnDisable()
    {
        ResetSteeringInput();
    }
}
