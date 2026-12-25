
using UnityEngine;

public class BusMobileControls : MonoBehaviour
{
    public enum SteeringStyle
    {
        SteeringWheel,
        LeftRightButtons
    }

    [Header("Bus Controller")]
    public BusController busController;

    [Header("Steering Settings")]
    public SteeringStyle steeringStyle =
        SteeringStyle.SteeringWheel;

    [Range(0.1f, 1f)]
    public float steeringSensitivity = 0.7f;

    public float steeringSmoothness = 5f;

    [Header("Steering Wheel Input")]
    [Range(-1f, 1f)]
    public float steeringWheelInput;

    [Header("Button Input")]
    public bool leftPressed;
    public bool rightPressed;

    private float targetSteering;

    private const string SteeringPreference =
        "BusSteeringStyle";

    void Start()
    {
        if (busController == null)
            busController = GetComponent<BusController>();

        steeringStyle = (SteeringStyle)
            PlayerPrefs.GetInt(
                SteeringPreference,
                0
            );
    }

    void Update()
    {
        if (busController == null)
            return;

        if (busController.autopilotEnabled)
            return;

        if (steeringStyle ==
            SteeringStyle.SteeringWheel)
        {
            targetSteering =
                steeringWheelInput *
                steeringSensitivity;
        }
        else
        {
            float direction = 0f;

            if (leftPressed)
                direction -= 1f;

            if (rightPressed)
                direction += 1f;

            targetSteering =
                direction * steeringSensitivity;
        }

        float currentSteering =
            Mathf.Lerp(
                busController.steering,
                targetSteering,
                steeringSmoothness *
                Time.deltaTime
            );

        busController.SetSteering(
            currentSteering
        );
    }

    public void SetSteeringWheelMode()
    {
        steeringStyle =
            SteeringStyle.SteeringWheel;

        leftPressed = false;
        rightPressed = false;

        SaveSteeringSetting();
    }

    public void SetButtonSteeringMode()
    {
        steeringStyle =
            SteeringStyle.LeftRightButtons;

        steeringWheelInput = 0f;

        SaveSteeringSetting();
    }

    public void SetSteeringWheelInput(float value)
    {
        steeringWheelInput =
            Mathf.Clamp(value, -1f, 1f);
    }

    public void PressLeft()
    {
        leftPressed = true;
    }

    public void ReleaseLeft()
    {
        leftPressed = false;
    }

    public void PressRight()
    {
        rightPressed = true;
    }

    public void ReleaseRight()
    {
        rightPressed = false;
    }

    public void SetSteeringSensitivity(float value)
    {
        steeringSensitivity =
            Mathf.Clamp(value, 0.1f, 1f);
    }

    void SaveSteeringSetting()
    {
        PlayerPrefs.SetInt(
            SteeringPreference,
            (int)steeringStyle
        );

        PlayerPrefs.Save();
    }
}
