
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BusEngineController : MonoBehaviour
{
    [Header("References")]
    public BusWheelPhysics wheelPhysics;
    public BusData busData;
    public AudioSource engineAudio;

    [Header("Engine Settings")]
    public float maxEngineTorque = 1200f;
    public float idleRPM = 600f;
    public float maxRPM = 2200f;
    public float peakTorqueRPM = 1200f;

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

    void Start()
    {
        busBody = GetComponent<Rigidbody>();

        if (wheelPhysics == null)
            wheelPhysics = GetComponent<BusWheelPhysics>();

        if (engineAudio == null)
            engineAudio = GetComponent<AudioSource>();

        if (busData != null &&
            busData.engineSound != null)
        {
            engineAudio.clip = busData.engineSound;
        }

        if (engineAudio != null &&
            engineAudio.clip != null)
        {
            engineAudio.loop = true;
            engineAudio.Play();
        }

        currentRPM = idleRPM;
    }

    void Update()
    {
        if (busBody == null || wheelPhysics == null)
            return;

        speedKmh = busBody.velocity.magnitude * 3.6f;

        UpdateEngine();
        UpdateEngineSound();
    }

    void UpdateEngine()
    {
        float ratio = gearRatios[
            Mathf.Clamp(currentGear, 0, gearRatios.Length - 1)
        ];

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
            Mathf.Lerp(currentRPM, targetRPM, Time.deltaTime * 5f),
            idleRPM,
            maxRPM
        );

        float torqueFactor = Mathf.Clamp01(
            1f - Mathf.Abs(currentRPM - peakTorqueRPM) / maxRPM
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

    public void SetThrottle(float value)
    {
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
    }
}
