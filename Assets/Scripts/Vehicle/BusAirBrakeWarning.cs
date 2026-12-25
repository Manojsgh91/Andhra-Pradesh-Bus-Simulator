
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BusAirBrakeWarning : MonoBehaviour
{
    [Header("References")]
    public BusAirBrakeSystem airBrakeSystem;
    public AudioSource warningAudio;

    [Header("Warning Sounds")]
    public AudioClip lowPressureSound;
    public AudioClip emergencyBrakeSound;

    [Header("Warning Lights")]
    public GameObject lowPressureWarningLight;
    public GameObject emergencyWarningLight;

    [Header("Settings")]
    [Range(0f, 1f)]
    public float warningVolume = 0.8f;

    [Min(0.1f)]
    public float warningInterval = 1f;

    [Header("Live Status")]
    public bool lowPressureWarningActive;
    public bool emergencyWarningActive;
    public bool warningSystemConnected;
    public string warningStatus;

    private float warningTimer;
    private AudioClip currentWarning;

    void Awake()
    {
        if (warningAudio == null)
            warningAudio = GetComponent<AudioSource>();

        if (airBrakeSystem == null)
            airBrakeSystem = GetComponent<BusAirBrakeSystem>();

        if (warningAudio != null)
        {
            warningAudio.playOnAwake = false;
            warningAudio.loop = false;
            warningAudio.volume = warningVolume;
            warningAudio.Stop();
        }
    }

    void Update()
    {
        warningSystemConnected = airBrakeSystem != null;

        if (!warningSystemConnected)
        {
            warningStatus = "WARNING SYSTEM DISCONNECTED";
            ResetWarnings();
            return;
        }

        UpdateWarningStatus();
        UpdateWarningLights();
        UpdateWarningSound();
    }

    void UpdateWarningStatus()
    {
        lowPressureWarningActive =
            airBrakeSystem.lowPressureWarningActive;

        emergencyWarningActive =
            airBrakeSystem.emergencyBrakeActive;

        if (emergencyWarningActive)
            warningStatus = "EMERGENCY BRAKE ACTIVE";
        else if (lowPressureWarningActive)
            warningStatus = "LOW AIR PRESSURE";
        else
            warningStatus = "AIR PRESSURE NORMAL";
    }

    void UpdateWarningLights()
    {
        if (lowPressureWarningLight != null)
        {
            lowPressureWarningLight.SetActive(
                lowPressureWarningActive ||
                emergencyWarningActive
            );
        }

        if (emergencyWarningLight != null)
        {
            emergencyWarningLight.SetActive(
                emergencyWarningActive
            );
        }
    }

    void UpdateWarningSound()
    {
        if (warningAudio == null)
            return;

        warningAudio.volume = warningVolume;

        AudioClip selectedSound = null;

        // Emergency warning takes priority.
        if (emergencyWarningActive)
            selectedSound = emergencyBrakeSound;
        else if (lowPressureWarningActive)
            selectedSound = lowPressureSound;

        if (selectedSound == null)
        {
            StopWarningSound();
            return;
        }

        // Restart the warning sequence when its priority changes.
        if (selectedSound != currentWarning)
        {
            warningAudio.Stop();
            currentWarning = selectedSound;
            warningTimer = 0f;
        }

        warningTimer -= Time.deltaTime;

        if (warningTimer <= 0f)
        {
            // Prevent overlapping warning clips.
            if (!warningAudio.isPlaying)
                warningAudio.PlayOneShot(currentWarning);

            warningTimer = Mathf.Max(
                0.1f,
                warningInterval
            );
        }
    }

    void StopWarningSound()
    {
        if (warningAudio != null)
            warningAudio.Stop();

        currentWarning = null;
        warningTimer = 0f;
    }

    void ResetWarnings()
    {
        lowPressureWarningActive = false;
        emergencyWarningActive = false;

        if (lowPressureWarningLight != null)
            lowPressureWarningLight.SetActive(false);

        if (emergencyWarningLight != null)
            emergencyWarningLight.SetActive(false);

        StopWarningSound();
    }

    public void SetWarningVolume(float volume)
    {
        warningVolume = Mathf.Clamp01(volume);

        if (warningAudio != null)
            warningAudio.volume = warningVolume;
    }

    public void SetWarningInterval(float interval)
    {
        warningInterval = Mathf.Max(0.1f, interval);
    }

    void OnDisable()
    {
        ResetWarnings();
    }
}
