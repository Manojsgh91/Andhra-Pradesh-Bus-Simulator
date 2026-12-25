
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

    private float warningTimer;
    private AudioClip currentWarning;

    void Awake()
    {
        if (warningAudio == null)
            warningAudio = GetComponent<AudioSource>();

        if (airBrakeSystem == null)
            airBrakeSystem =
                GetComponent<BusAirBrakeSystem>();

        warningAudio.playOnAwake = false;
        warningAudio.loop = false;
    }

    void Update()
    {
        if (airBrakeSystem == null)
            return;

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
            lowPressureWarningLight.SetActive(
                lowPressureWarningActive
            );

        if (emergencyWarningLight != null)
            emergencyWarningLight.SetActive(
                emergencyWarningActive
            );
    }

    void UpdateWarningSound()
    {
        AudioClip selectedSound = null;

        if (emergencyWarningActive)
            selectedSound = emergencyBrakeSound;
        else if (lowPressureWarningActive)
            selectedSound = lowPressureSound;

        if (selectedSound == null)
        {
            warningAudio.Stop();
            currentWarning = null;
            warningTimer = 0f;
            return;
        }

        if (selectedSound != currentWarning)
        {
            currentWarning = selectedSound;
            warningTimer = warningInterval;
        }

        warningTimer -= Time.deltaTime;

        if (warningTimer <= 0f)
        {
            warningAudio.PlayOneShot(
                currentWarning,
                warningVolume
            );

            warningTimer = warningInterval;
        }
    }

    public void SetWarningVolume(float volume)
    {
        warningVolume = Mathf.Clamp01(volume);
    }

    void OnDisable()
    {
        if (warningAudio != null)
            warningAudio.Stop();
    }
}
