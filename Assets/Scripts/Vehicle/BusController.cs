
using UnityEngine;

public class BusController : MonoBehaviour
{
    [Header("Bus Settings")]
    public float acceleration = 5f;
    public float braking = 12f;
    public float maxSpeed = 25f;
    public float steeringSpeed = 60f;

    [Header("Controls")]
    public float throttle;
    public float brake;
    public float steering;

    private float currentSpeed;

    void FixedUpdate()
    {
        float input = Mathf.Clamp01(throttle);
        float stop = Mathf.Clamp01(brake);

        currentSpeed += input * acceleration * Time.fixedDeltaTime;
        currentSpeed -= stop * braking * Time.fixedDeltaTime;

        currentSpeed = Mathf.Clamp(currentSpeed, 0f, maxSpeed);

        transform.Translate(
            Vector3.forward * currentSpeed * Time.fixedDeltaTime,
            Space.Self
        );

        if (currentSpeed > 0.1f)
        {
            transform.Rotate(
                Vector3.up,
                steering * steeringSpeed *
                Time.fixedDeltaTime *
                (currentSpeed / maxSpeed)
            );
        }
    }

    public void SetThrottle(float value)
    {
        throttle = value;
    }

    public void SetBrake(float value)
    {
        brake = value;
    }

    public void SetSteering(float value)
    {
        steering = Mathf.Clamp(value, -1f, 1f);
    }
}
