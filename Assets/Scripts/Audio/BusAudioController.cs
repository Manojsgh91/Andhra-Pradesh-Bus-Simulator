
using UnityEngine;

public class BusAudioController : MonoBehaviour
{
    [Header("Horn Sounds")]
    public AudioClip airHorn;
    public AudioClip doubleHorn;
    public AudioClip electricHorn;
    public AudioClip customHorn;

    [Header("Vehicle Sounds")]
    public AudioClip airBrake;
    public AudioClip indicator;
    public AudioClip doorOpen;
    public AudioClip doorClose;

    [Header("Audio Sources")]
    public AudioSource hornSource;
    public AudioSource vehicleSource;

    [Header("Settings")]
    [Range(0f, 1f)]
    public float hornVolume = 1f;

    public enum HornType
    {
        AirHorn,
        DoubleHorn,
        ElectricHorn,
        CustomHorn
    }

    public HornType selectedHorn = HornType.AirHorn;

    void Awake()
    {
        if (hornSource == null)
            hornSource = gameObject.AddComponent<AudioSource>();

        if (vehicleSource == null)
            vehicleSource = gameObject.AddComponent<AudioSource>();

        hornSource.playOnAwake = false;
        vehicleSource.playOnAwake = false;
    }

    public void BlowHorn()
    {
        AudioClip selectedClip = GetSelectedHorn();

        if (selectedClip == null)
        {
            Debug.LogWarning("No horn audio assigned!");
            return;
        }

        hornSource.PlayOneShot(selectedClip, hornVolume);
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

    public void PlayAirBrake()
    {
        PlayVehicleSound(airBrake);
    }

    public void PlayIndicator()
    {
        PlayVehicleSound(indicator);
    }

    public void PlayDoorOpen()
    {
        PlayVehicleSound(doorOpen);
    }

    public void PlayDoorClose()
    {
        PlayVehicleSound(doorClose);
    }

    void PlayVehicleSound(AudioClip clip)
    {
        if (clip != null)
        {
            vehicleSource.PlayOneShot(clip);
        }
    }

    public void SetHornVolume(float volume)
    {
        hornVolume = Mathf.Clamp01(volume);
    }
}
