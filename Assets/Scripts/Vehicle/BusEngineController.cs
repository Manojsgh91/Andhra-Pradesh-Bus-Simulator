
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BusEngineController : MonoBehaviour
{
    [Header("References")]
    public BusWheelPhysics wheelPhysics;
    public BusAirBrakeSystem airBrakeSystem;
    public BusData busData;
    public AudioSource engineAudio;
    public BusController busController;

    [Header("Engine Sounds")]
    public AudioClip starterSound;

    [Header("Engine Settings")]
    public float maxEngineTorque = 1200f;
    public float idleRPM = 600f;
    public float maxRPM = 2200f;
    public float peakTorqueRPM = 1200f;

    [Header("Engine State")]
    public bool engineRunning;
    public bool ignitionOn;
    public bool startingInProgress;
    public float engineStartDelay = 1.5f;

    [Header("Transmission")]
    public int currentGear = 1;
    public float reverseGearRatio = 3f;
    public float finalDrive = 4.1f;
    public float drivetrainEfficiency = 0.85f;
    public float wheelRadius = 0.5f;

    public float[] gearRatios =
    {
        0f, 3.5f, 2.1f, 1.4f, 1f, 0.8f
    };

    [Header("Live Engine Data")]
    public float currentRPM;
    public float speedKmh;
    public float throttle;

    [Header("Safety Status")]
    public bool airBrakeAllowsDriving;
    public bool parkingBrakeReleased;
    public bool engineStartAllowed;
    public string engineStatus;

    private Rigidbody busBody;

    void Awake()
    {
        busBody = GetComponent<Rigidbody>();

        if (wheelPhysics == null)
            wheelPhysics = GetComponent<BusWheelPhysics>();

        if (airBrakeSystem == null)
            airBrakeSystem = GetComponent<BusAirBrakeSystem>();

        if (engineAudio == null)
            engineAudio = GetComponent<AudioSource>();

        if (busController == null)
            busController = GetComponent<BusController>();

        if (wheelPhysics != null)
            wheelPhysics.useExternalEngineTorque = true;

        currentRPM = 0f;
    }

    void Start()
    {
        if (busData != null && busData.engineSound != null)
            engineAudio.clip = busData.engineSound;

        engineAudio.loop = true;
        engineAudio.playOnAwake = false;
        engineAudio.Stop();

        if (airBrakeSystem != null)
            airBrakeSystem.SetEngineRunning(false);
    }

    void Update()
    {
        if (busBody == null || wheelPhysics == null)
            return;

        speedKmh = busBody.velocity.magnitude * 3.6f;

        SyncGear();
        UpdateSafetyStatus();

        if (engineRunning)
        {
            UpdateEngine();
            UpdateEngineSound();
        }
        else
        {
            currentRPM = 0f;
            throttle = 0f;
            wheelPhysics.SetEngineTorque(0f);
        }
    }

    void SyncGear()
    {
        if (busController != null)
            currentGear = (int)busController.currentGear;
    }

    void UpdateSafetyStatus()
    {
        airBrakeAllowsDriving = wheelPhysics.AirPressureReady;
        parkingBrakeReleased = !wheelPhysics.ParkingBrakeApplied;

        engineStartAllowed =
            !engineRunning &&
            !startingInProgress &&
            speedKmh <= 1f &&
            currentGear == 0 &&
            wheelPhysics.ParkingBrakeApplied;

        if (engineRunning)
            engineStatus = "ENGINE RUNNING";
        else if (startingInProgress)
            engineStatus = "STARTING ENGINE";
        else if (currentGear != 0)
            engineStatus = "SELECT NEUTRAL";
        else if (!wheelPhysics.ParkingBrakeApplied)
            engineStatus = "APPLY PARKING BRAKE";
        else
            engineStatus = "ENGINE STOPPED";
    }

    bool CanProduceDriveTorque()
    {
        if (!engineRunning)
            return false;

        if (!wheelPhysics.AirPressureReady)
            return false;

        if (wheelPhysics.ParkingBrakeApplied)
            return false;

        if (airBrakeSystem != null &&
            airBrakeSystem.emergencyBrakeActive)
            return false;

        return true;
    }

    void UpdateEngine()
    {
        float ratio = 0f;

        if (currentGear == -1)
        {
            ratio = reverseGearRatio;
        }
        else if (currentGear > 0 && gearRatios != null &&
                 currentGear < gearRatios.Length)
        {
            ratio = gearRatios[currentGear];
        }

        float driverThrottle = wheelPhysics.throttle;
        float safeMaxRPM = Mathf.Max(idleRPM + 1f, maxRPM);
        float targetRPM = idleRPM;

        if (currentGear != 0 && ratio > 0f)
        {
            float safeWheelRadius = Mathf.Max(0.1f, wheelRadius);

            float wheelRPM =
                speedKmh / 3.6f /
                (2f * Mathf.PI * safeWheelRadius) * 60f;

            targetRPM = wheelRPM * ratio * finalDrive;

            if (speedKmh < 1f)
            {
                targetRPM = idleRPM +
                    driverThrottle *
                    (safeMaxRPM - idleRPM) * 0.25f;
            }
        }

        currentRPM = Mathf.Clamp(
            Mathf.Lerp(
                currentRPM,
                targetRPM,
                Time.deltaTime * 5f
            ),
            idleRPM,
            safeMaxRPM
        );

        float torqueFactor = Mathf.Clamp01(
            1f - Mathf.Abs(currentRPM - peakTorqueRPM) /
            safeMaxRPM
        );

        float engineTorque =
            maxEngineTorque *
            (0.65f + torqueFactor * 0.35f);

        float wheelTorque = 0f;

        if (currentGear != 0 &&
            ratio > 0f &&
            CanProduceDriveTorque())
        {
            wheelTorque =
                engineTorque * ratio *
                finalDrive * drivetrainEfficiency;
        }

        wheelPhysics.SetEngineTorque(wheelTorque);
    }

    void UpdateEngineSound()
    {
        if (engineAudio == null)
            return;

        if (engineAudio.clip != null && !engineAudio.isPlaying)
            engineAudio.Play();

        float rpmRatio = Mathf.Clamp01(
            currentRPM / Mathf.Max(1f, maxRPM)
        );

        engineAudio.pitch = Mathf.Lerp(0.8f, 1.5f, rpmRatio);
        engineAudio.volume = Mathf.Lerp(0.2f, 0.9f, rpmRatio);
    }

    public bool StartEngine()
    {
        if (engineRunning || startingInProgress)
            return false;

        if (busBody == null || wheelPhysics == null)
            return false;

        speedKmh = busBody.velocity.magnitude * 3.6f;

        SyncGear();

        if (speedKmh > 1f)
        {
            engineStatus = "BUS MUST BE STOPPED";
            return false;
        }

        if (currentGear != 0)
        {
            engineStatus = "SELECT NEUTRAL BEFORE STARTING";
            Debug.LogWarning(engineStatus);
            return false;
        }

        if (!wheelPhysics.ParkingBrakeApplied)
        {
            engineStatus = "APPLY PARKING BRAKE BEFORE STARTING";
            Debug.LogWarning(engineStatus);
            return false;
        }

        ignitionOn = true;
        startingInProgress = true;

        if (starterSound != null)
            engineAudio.PlayOneShot(starterSound);

        Invoke(
            nameof(CompleteEngineStart),
            Mathf.Max(0.1f, engineStartDelay)
        );

        return true;
    }

    void CompleteEngineStart()
    {
        if (!ignitionOn || !startingInProgress)
            return;

        startingInProgress = false;
        ignitionOn = false;
        engineRunning = true;
        currentRPM = idleRPM;

        if (airBrakeSystem != null)
            airBrakeSystem.SetEngineRunning(true);

        Debug.Log("Engine started. Air compressor activated.");
    }

    public void StopEngine()
    {
        ignitionOn = false;
        startingInProgress = false;
        engineRunning = false;
        throttle = 0f;
        currentRPM = 0f;

        CancelInvoke(nameof(CompleteEngineStart));

        if (wheelPhysics != null)
            wheelPhysics.SetEngineTorque(0f);

        if (engineAudio != null)
            engineAudio.Stop();

        if (airBrakeSystem != null)
            airBrakeSystem.SetEngineRunning(false);

        engineStatus = "ENGINE STOPPED";

        Debug.Log("Bus engine stopped.");
    }

    public void SetThrottle(float value)
    {
        throttle = engineRunning
            ? Mathf.Clamp01(value)
            : 0f;
    }

    public void ShiftUp()
    {
        int nextGear = Mathf.Clamp(currentGear + 1, 0, 5);

        if (busController != null)
            busController.SelectGear((BusController.Gear)nextGear);
        else
            currentGear = nextGear;
    }

    public void ShiftDown()
    {
        int nextGear = Mathf.Clamp(currentGear - 1, -1, 5);

        if (busController != null)
            busController.SelectGear((BusController.Gear)nextGear);
        else
            currentGear = nextGear;
    }

    public void SetNeutral()
    {
        if (busController != null)
            busController.SelectGear(BusController.Gear.Neutral);
        else
            currentGear = 0;

        if (wheelPhysics != null)
            wheelPhysics.SetEngineTorque(0f);
    }
}
