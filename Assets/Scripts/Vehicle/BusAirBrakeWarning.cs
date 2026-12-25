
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

    public float warningInterval = 1f;

    [Header("Live Status")]
    public bool lowPressureWarningActive;
    public bool emergencyWarningActive;
    public bool warningSystemConnected;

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
        }
    }

    void Update()
    {
        warningSystemConnected = airBrakeSystem != null;

        if (!warningSystemConnected)
        {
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

        AudioClip selectedSound = null;

        // Emergency warning always has priority.
        if (emergencyWarningActive)
            selectedSound = emergencyBrakeSound;
        else if (lowPressureWarningActive)
            selectedSound = lowPressureSound;

        if (selectedSound == null)
        {
            StopWarningSound();
            return;
        }

        if (selectedSound != currentWarning)
        {
            currentWarning = selectedSound;
            warningTimer = 0f;
            warningAudio.Stop();
        }

        warningTimer -= Time.deltaTime;

        if (warningTimer <= 0f)
        {
            warningAudio.PlayOneShot(
                currentWarning,
                warningVolume
            );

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
