
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BusWheelPhysics : MonoBehaviour
{
    [Header("Wheel Colliders")]
    public WheelCollider frontLeft;
    public WheelCollider frontRight;
    public WheelCollider rearLeft;
    public WheelCollider rearRight;

    [Header("Wheel Models")]
    public Transform frontLeftModel;
    public Transform frontRightModel;
    public Transform rearLeftModel;
    public Transform rearRightModel;

    [Header("Driving Settings")]
    public float motorTorque = 2500f;
    public float brakeTorque = 5000f;
    public float maxSteeringAngle = 30f;

    [Header("Mobile Controls")]
    [Range(0f, 1f)]
    public float throttle;

    [Range(0f, 1f)]
    public float brake;

    [Range(-1f, 1f)]
    public float steering;

    [Header("Transmission")]
    [Tooltip("1 = forward, -1 = reverse, 0 = neutral")]
    public int driveDirection = 1;

    [Header("Handbrake")]
    [Range(0f, 1f)]
    public float handbrake;

    private Rigidbody busBody;

    public float SpeedKmh
    {
        get
        {
            if (busBody == null) return 0f;
            return busBody.velocity.magnitude * 3.6f;
        }
    }

    public float ForwardSpeedKmh
    {
        get
        {
            if (busBody == null) return 0f;
            return Vector3.Dot(
                busBody.velocity,
                transform.forward
            ) * 3.6f;
        }
    }

    void Awake()
    {
        busBody = GetComponent<Rigidbody>();
        busBody.mass = 12000f;
    }

    void FixedUpdate()
    {
        float direction = Mathf.Clamp(
            driveDirection, -1, 1
        );

        float torque = throttle * motorTorque * direction;
        float braking = brake * brakeTorque;
        float parkingBrake = handbrake * brakeTorque;

        if (rearLeft != null)
        {
            rearLeft.motorTorque = torque;
            rearLeft.brakeTorque = Mathf.Max(
                braking, parkingBrake
            );
        }

        if (rearRight != null)
        {
            rearRight.motorTorque = torque;
            rearRight.brakeTorque = Mathf.Max(
                braking, parkingBrake
            );
        }

        if (frontLeft != null)
        {
            frontLeft.steerAngle =
                steering * maxSteeringAngle;
            frontLeft.brakeTorque = braking;
        }

        if (frontRight != null)
        {
            frontRight.steerAngle =
                steering * maxSteeringAngle;
            frontRight.brakeTorque = braking;
        }

        UpdateWheel(frontLeft, frontLeftModel);
        UpdateWheel(frontRight, frontRightModel);
        UpdateWheel(rearLeft, rearLeftModel);
        UpdateWheel(rearRight, rearRightModel);
    }

    void UpdateWheel(
        WheelCollider collider,
        Transform wheelModel
    )
    {
        if (collider == null || wheelModel == null)
            return;

        Vector3 position;
        Quaternion rotation;

        collider.GetWorldPose(
            out position,
            out rotation
        );

        wheelModel.SetPositionAndRotation(
            position,
            rotation
        );
    }

    public void SetThrottle(float value)
    {
        throttle = Mathf.Clamp01(value);
    }

    public void SetBrake(float value)
    {
        brake = Mathf.Clamp01(value);
    }

    public void SetSteering(float value)
    {
        steering = Mathf.Clamp(value, -1f, 1f);
    }

    public void SetDriveDirection(int direction)
    {
        driveDirection = Mathf.Clamp(direction, -1, 1);
    }

    public void SetHandbrake(float value)
    {
        handbrake = Mathf.Clamp01(value);
    }
}
