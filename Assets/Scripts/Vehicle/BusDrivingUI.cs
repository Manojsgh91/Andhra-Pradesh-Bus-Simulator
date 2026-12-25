
using UnityEngine;

public class BusDrivingUI : MonoBehaviour
{
    [Header("Controllers")]
    public BusController busController;

    [Header("Pedal Controls")]
    public bool acceleratorPressed;
    public bool brakePressed;
    public bool handbrakePressed;

    [Header("Transmission")]
    public bool reverseSelected;

    void Start()
    {
        if (busController == null)
            busController = GetComponent<BusController>();
    }

    void Update()
    {
        if (busController == null)
            return;

        if (busController.autopilotEnabled)
            return;

        busController.SetThrottle(
            acceleratorPressed ? 1f : 0f
        );

        busController.SetBrake(
            brakePressed ? 1f : 0f
        );

        busController.SetHandbrake(
            handbrakePressed ? 1f : 0f
        );
    }

    public void PressAccelerator()
    {
        acceleratorPressed = true;
    }

    public void ReleaseAccelerator()
    {
        acceleratorPressed = false;
    }

    public void PressBrake()
    {
        brakePressed = true;
    }

    public void ReleaseBrake()
    {
        brakePressed = false;
    }

    public void PressHandbrake()
    {
        handbrakePressed = true;
    }

    public void ReleaseHandbrake()
    {
        handbrakePressed = false;
    }

    public void SelectReverse()
    {
        if (busController == null) return;

        if (busController.currentSpeedKmh < 1f)
        {
            busController.SelectGear(
                BusController.Gear.Reverse
            );
        }
    }

    public void SelectNeutral()
    {
        if (busController == null) return;

        busController.SelectGear(
            BusController.Gear.Neutral
        );
    }

    public void SelectDrive()
    {
        if (busController == null) return;

        busController.SelectGear(
            BusController.Gear.First
        );
    }

    public void SelectAutomatic()
    {
        if (busController != null)
            busController.SetAutomaticGearbox();
    }

    public void SelectManual()
    {
        if (busController != null)
            busController.SetManualGearbox();
    }
}
