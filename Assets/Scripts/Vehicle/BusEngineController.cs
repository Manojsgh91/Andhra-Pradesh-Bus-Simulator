
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BusEngineController : MonoBehaviour
{
    [Header("References")]
    public BusWheelPhysics wheelPhysics;
    public BusAirBrakeSystem airBrakeSystem;
    public BusData busData;
    public AudioSource engineAudio;

    [Header("Engine Settings")]
    public float maxEngineTorque = 1200f;
    public float idleRPM = 600f;
    public float maxRPM = 2200f;
    public float peakTorqueRPM = 1200f;

    [Header("Engine State")]
    public bool engineRunning;
    public bool ignitionOn;
    public float engineStartDelay = 1.5f;
    private float startTimer;

    [Header("Transmission")]
    public int currentGear = 1;
    public float finalDrive = 4.1f;
    public float drivetrainEfficiency = 0.85f;
    public float wheelRadius = 0.5f;

    public float[] gearRatios =
    {
        0f,
        3.5f,
        2.1f,
        1.4f,
        1.0f,
        0.8f
    };

    [Header("Live Engine Data")]
    public float currentRPM;
    public float speedKmh;
    public float throttle;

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

        currentRPM = 0f;
    }

    void Start()
    {
        if (busData != null &&
            busData.engineSound != null)
        {
            engineAudio.clip = busData.engineSound;
        }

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

        if (engineRunning)
        {
            UpdateEngine();
            UpdateEngineSound();
        }
        else
        {
            currentRPM = 0f;
            throttle = 0f;
            wheelPhysics.SetThrottle(0f);
            wheelPhysics.motorTorque = 0f;
        }
    }

    void UpdateEngine()
    {
        int safeGear = Mathf.Clamp(
            currentGear,
            0,
            gearRatios.Length - 1
        );

        float ratio = gearRatios[safeGear];

        float targetRPM = idleRPM;

        if (currentGear > 0 && ratio > 0f)
        {
            float wheelRPM =
                speedKmh / 3.6f /
                (2f * Mathf.PI * wheelRadius) * 60f;

            targetRPM =
                wheelRPM * ratio * finalDrive;

            if (speedKmh < 1f)
            {
                targetRPM = idleRPM +
                    throttle * (maxRPM - idleRPM) * 0.25f;
            }
        }

        currentRPM = Mathf.Clamp(
            Mathf.Lerp(
                currentRPM,
                targetRPM,
                Time.deltaTime * 5f
            ),
            idleRPM,
            maxRPM
        );

        float torqueFactor = Mathf.Clamp01(
            1f - Mathf.Abs(
                currentRPM - peakTorqueRPM
            ) / maxRPM
        );

        float engineTorque =
            maxEngineTorque *
            (0.65f + torqueFactor * 0.35f);

        wheelPhysics.motorTorque =
            currentGear == 0
            ? 0f
            : engineTorque * ratio *
              finalDrive * drivetrainEfficiency;

        wheelPhysics.SetThrottle(
            currentGear == 0 ? 0f : throttle
        );
    }

    void UpdateEngineSound()
    {
        if (engineAudio == null) return;

        if (engineAudio.clip != null &&
            !engineAudio.isPlaying)
        {
            engineAudio.Play();
        }

        engineAudio.pitch = Mathf.Lerp(
            0.8f,
            1.5f,
            currentRPM / maxRPM
        );

        engineAudio.volume = Mathf.Lerp(
            0.2f,
            0.9f,
            currentRPM / maxRPM
        );
    }

    public bool StartEngine()
    {
        if (engineRunning)
            return true;

        if (speedKmh > 1f)
        {
            Debug.LogWarning(
                "Cannot start engine while bus is moving."
            );
            return false;
        }

        if (ignitionOn)
            return false;

        ignitionOn = true;
        startTimer = 0f;

        engineAudio.PlayOneShot(
            engineAudio.clip
        );

        Invoke(nameof(CompleteEngineStart), engineStartDelay);

        return true;
    }

    void CompleteEngineStart()
    {
        if (!ignitionOn) return;

        engineRunning = true;
        currentRPM = idleRPM;

        if (airBrakeSystem != null)
            airBrakeSystem.SetEngineRunning(true);

        Debug.Log("Bus engine started. Air compressor active.");
    }

    public void StopEngine()
    {
        ignitionOn = false;
        engineRunning = false;
        throttle = 0f;
        currentRPM = 0f;

        CancelInvoke(nameof(CompleteEngineStart));

        if (wheelPhysics != null)
        {
            wheelPhysics.SetThrottle(0f);
            wheelPhysics.motorTorque = 0f;
        }

        if (engineAudio != null)
            engineAudio.Stop();

        if (airBrakeSystem != null)
            airBrakeSystem.SetEngineRunning(false);

        Debug.Log("Bus engine stopped.");
    }

    public void SetThrottle(float value)
    {
        if (!engineRunning)
        {
            throttle = 0f;
            return;
        }

        throttle = Mathf.Clamp01(value);
    }

    public void ShiftUp()
    {
        currentGear = Mathf.Clamp(
            currentGear + 1,
            0,
            gearRatios.Length - 1
        );
    }

    public void ShiftDown()
    {
        currentGear = Mathf.Clamp(
            currentGear - 1,
            0,
            gearRatios.Length - 1
        );
    }

    public void SetNeutral()
    {
        currentGear = 0;
        if (wheelPhysics != null)
            wheelPhysics.SetThrottle(0f);
    }
}
