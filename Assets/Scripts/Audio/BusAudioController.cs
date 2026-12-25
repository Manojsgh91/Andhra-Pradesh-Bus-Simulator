
using UnityEngine;

public class BusAudioController : MonoBehaviour
{
    public enum HornType
    {
        AirHorn,
        DoubleHorn,
        ElectricHorn,
        CustomHorn
    }

    [Header("Horn Sounds")]
    public AudioClip airHorn;
    public AudioClip doubleHorn;
    public AudioClip electricHorn;
    public AudioClip customHorn;

    public HornType selectedHorn = HornType.AirHorn;

    [Header("Vehicle Sounds")]
    public AudioClip airBrake;
    public AudioClip indicator;
    public AudioClip doorOpen;
    public AudioClip doorClose;

    [Header("Engine Sounds")]
    public AudioClip engineIdle;
    public AudioClip engineAcceleration;
    public BusEngineController engineController;
    public float accelerationSoundRPM = 1000f;

    [Header("Audio Sources")]
    public AudioSource hornSource;
    public AudioSource vehicleSource;
    public AudioSource indicatorSource;
    public AudioSource doorSource;
    public AudioSource airBrakeSource;
    public AudioSource engineSource;

    [Header("Volume Settings")]
    [Range(0f, 1f)]
    public float hornVolume = 1f;

    [Range(0f, 1f)]
    public float engineVolume = 0.8f;

    [Range(0f, 1f)]
    public float vehicleVolume = 0.8f;

    [Range(0f, 1f)]
    public float indicatorVolume = 0.7f;

    [Header("Horn State")]
    public bool hornPressed;

    [Header("Indicator State")]
    public bool indicatorsActive;

    private bool engineSoundPlaying;
    private bool currentAccelerationSound;

    void Awake()
    {
        hornSource = CreateSource(hornSource);
        vehicleSource = CreateSource(vehicleSource);
        indicatorSource = CreateSource(indicatorSource);
        doorSource = CreateSource(doorSource);
        airBrakeSource = CreateSource(airBrakeSource);
        engineSource = CreateSource(engineSource);

        hornSource.loop = false;
        indicatorSource.loop = true;
        engineSource.loop = true;
    }

    void Update()
    {
        UpdateVolumes();
        UpdateEngineSound();
    }

    AudioSource CreateSource(AudioSource source)
    {
        if (source == null)
            source = gameObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;

        return source;
    }

    AudioClip GetSelectedHorn()
    {
        switch (selectedHorn)
        {
            case HornType.AirHorn:
                return airHorn;

            case HornType.DoubleHorn:
                return doubleHorn;

            case HornType.ElectricHorn:
                return electricHorn;

            case HornType.CustomHorn:
                return customHorn;

            default:
                return airHorn;
        }
    }

    public void BlowHorn()
    {
        AudioClip clip = GetSelectedHorn();

        if (clip == null)
        {
            Debug.LogWarning("No horn audio assigned!");
            return;
        }

        hornSource.PlayOneShot(clip, hornVolume);
    }

    public void StartHorn()
    {
        if (hornPressed)
            return;

        AudioClip clip = GetSelectedHorn();

        if (clip == null)
        {
            Debug.LogWarning("No horn audio assigned!");
            return;
        }

        hornPressed = true;
        hornSource.clip = clip;
        hornSource.loop = true;
        hornSource.volume = hornVolume;
        hornSource.Play();
    }

    public void StopHorn()
    {
        hornPressed = false;

        if (hornSource != null)
            hornSource.Stop();

        hornSource.loop = false;
        hornSource.clip = null;
    }

    public void SelectAirHorn()
    {
        selectedHorn = HornType.AirHorn;
    }

    public void SelectDoubleHorn()
    {
        selectedHorn = HornType.DoubleHorn;
    }

    public void SelectElectricHorn()
    {
        selectedHorn = HornType.ElectricHorn;
    }

    public void SelectCustomHorn()
    {
        selectedHorn = HornType.CustomHorn;
    }

    public void PlayAirBrake()
    {
        if (airBrake != null)
            airBrakeSource.PlayOneShot(
                airBrake, vehicleVolume
            );
    }

    public void PlayIndicator()
    {
        if (indicator != null)
            indicatorSource.PlayOneShot(
                indicator, indicatorVolume
            );
    }

    public void SetIndicatorState(bool active)
    {
        indicatorsActive = active;

        if (indicator == null)
            return;

        if (active && !indicatorSource.isPlaying)
        {
            indicatorSource.clip = indicator;
            indicatorSource.loop = true;
            indicatorSource.Play();
        }
        else if (!active)
        {
            indicatorSource.Stop();
            indicatorSource.clip = null;
        }
    }

    public void PlayDoorOpen()
    {
        if (doorOpen != null)
            doorSource.PlayOneShot(
                doorOpen, vehicleVolume
            );
    }

    public void PlayDoorClose()
    {
        if (doorClose != null)
            doorSource.PlayOneShot(
                doorClose, vehicleVolume
            );
    }

    void UpdateEngineSound()
    {
        if (engineController == null)
            return;

        AudioClip targetClip =
            engineController.engineRPM >= accelerationSoundRPM
            ? engineAcceleration
            : engineIdle;

        bool accelerating =
            engineController.engineRPM >= accelerationSoundRPM;

        if (targetClip == null)
        {
            engineSource.Stop();
            engineSoundPlaying = false;
            return;
        }

        if (!engineSoundPlaying ||
            engineSource.clip != targetClip)
        {
            engineSource.clip = targetClip;
            engineSource.loop = true;
            engineSource.volume = engineVolume;
            engineSource.Play();

            engineSoundPlaying = true;
            currentAccelerationSound = accelerating;
        }

        engineSource.pitch = Mathf.Clamp(
            0.8f + engineController.engineRPM / 3000f,
            0.8f,
            1.5f
        );
    }

    void UpdateVolumes()
    {
        if (hornSource != null)
            hornSource.volume = hornVolume;

        if (vehicleSource != null)
            vehicleSource.volume = vehicleVolume;

        if (indicatorSource != null)
            indicatorSource.volume = indicatorVolume;

        if (doorSource != null)
            doorSource.volume = vehicleVolume;

        if (airBrakeSource != null)
            airBrakeSource.volume = vehicleVolume;

        if (engineSource != null)
            engineSource.volume = engineVolume;
    }

    public void SetHornVolume(float volume)
    {
        hornVolume = Mathf.Clamp01(volume);
    }

    public void SetEngineVolume(float volume)
    {
        engineVolume = Mathf.Clamp01(volume);
    }

    public void SetVehicleVolume(float volume)
    {
        vehicleVolume = Mathf.Clamp01(volume);
    }

    public void SetIndicatorVolume(float volume)
    {
        indicatorVolume = Mathf.Clamp01(volume);
    }

    void OnDisable()
    {
        StopHorn();

        if (indicatorSource != null)
            indicatorSource.Stop();

        if (engineSource != null)
            engineSource.Stop();
    }
}
