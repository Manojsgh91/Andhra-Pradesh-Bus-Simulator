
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
    [Range(0f, 1f)] public float throttle;
    [Range(0f, 1f)] public float brake;
    [Range(-1f, 1f)] public float steering;

    [Header("Transmission")]
    [Tooltip("1 = forward, -1 = reverse, 0 = neutral")]
    public int driveDirection = 1;

    [Header("Engine Torque Input")]
    public bool useExternalEngineTorque = true;
    public float suppliedEngineTorque;

    [Header("Handbrake")]
    [Range(0f, 1f)] public float handbrake;

    [Header("Pneumatic Air Brake")]
    public BusAirBrakeSystem airBrakeSystem;
    public bool useAirBrakeSystem = true;
    public float minimumDrivePressure = 6.5f;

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

    public bool AirPressureReady
    {
        get
        {
            if (!useAirBrakeSystem || airBrakeSystem == null)
                return true;

            return airBrakeSystem.airPressureReady;
        }
    }

    public bool ParkingBrakeApplied
    {
        get
        {
            if (!useAirBrakeSystem || airBrakeSystem == null)
                return handbrake > 0.5f;

            return airBrakeSystem.parkingBrakeApplied;
        }
    }

    void Awake()
    {
        busBody = GetComponent<Rigidbody>();
        busBody.mass = 12000f;

        if (airBrakeSystem == null)
            airBrakeSystem = GetComponent<BusAirBrakeSystem>();
    }

    void FixedUpdate()
    {
        float direction = Mathf.Clamp(
            driveDirection, -1, 1
        );

        float allowedThrottle = throttle;
        float serviceBrakeDemand = brake;
        float parkingBrakeDemand = handbrake;

        if (useAirBrakeSystem && airBrakeSystem != null)
        {
            airBrakeSystem.SetServiceBrake(brake);

            if (handbrake > 0.5f)
                airBrakeSystem.ApplyParkingBrake();

            if (!airBrakeSystem.airPressureReady ||
                airBrakeSystem.emergencyBrakeActive)
            {
                allowedThrottle = 0f;
            }

            float pressureFactor = Mathf.Clamp01(
                airBrakeSystem.AveragePressure /
                minimumDrivePressure
            );

            serviceBrakeDemand *= pressureFactor;

            parkingBrakeDemand =
                airBrakeSystem.EffectiveBrakeDemand;

            if (airBrakeSystem.emergencyBrakeActive)
            {
                serviceBrakeDemand = 1f;
                parkingBrakeDemand = 1f;
            }
        }

        float torque;

        if (useExternalEngineTorque)
        {
            torque = suppliedEngineTorque * direction;

            if (allowedThrottle <= 0f)
                torque = 0f;
        }
        else
        {
            torque = allowedThrottle *
                     motorTorque * direction;
        }

        float braking =
            serviceBrakeDemand * brakeTorque;

        float parkingBraking =
            parkingBrakeDemand * brakeTorque;

        if (rearLeft != null)
        {
            rearLeft.motorTorque = torque;
            rearLeft.brakeTorque = Mathf.Max(
                braking, parkingBraking
            );
        }

        if (rearRight != null)
        {
            rearRight.motorTorque = torque;
            rearRight.brakeTorque = Mathf.Max(
                braking, parkingBraking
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
            position, rotation
        );
    }

    public void SetEngineTorque(float value)
    {
        suppliedEngineTorque = Mathf.Max(0f, value);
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

        if (useAirBrakeSystem && airBrakeSystem != null &&
            handbrake > 0.5f)
        {
            airBrakeSystem.ApplyParkingBrake();
        }
    }

    public bool ReleaseParkingBrake()
    {
        if (!useAirBrakeSystem || airBrakeSystem == null)
        {
            handbrake = 0f;
            return true;
        }

        bool released =
            airBrakeSystem.ReleaseParkingBrake();

        if (released)
            handbrake = 0f;

        return released;
    }

    public void ApplyParkingBrake()
    {
        handbrake = 1f;

        if (useAirBrakeSystem && airBrakeSystem != null)
            airBrakeSystem.ApplyParkingBrake();
    }
}
