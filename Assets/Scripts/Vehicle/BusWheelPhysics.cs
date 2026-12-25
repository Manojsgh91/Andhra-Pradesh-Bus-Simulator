
using UnityEngine;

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

    private Rigidbody busBody;

    void Awake()
    {
        busBody = GetComponent<Rigidbody>();

        if (busBody != null)
        {
            busBody.mass = 12000f;
        }
    }

    void FixedUpdate()
    {
        if (frontLeft == null ||
            frontRight == null ||
            rearLeft == null ||
            rearRight == null)
            return;

        float torque = throttle * motorTorque;
        float braking = brake * brakeTorque;

        rearLeft.motorTorque = torque;
        rearRight.motorTorque = torque;

        frontLeft.steerAngle =
            steering * maxSteeringAngle;

        frontRight.steerAngle =
            steering * maxSteeringAngle;

        frontLeft.brakeTorque = braking;
        frontRight.brakeTorque = braking;
        rearLeft.brakeTorque = braking;
        rearRight.brakeTorque = braking;

        UpdateWheel(frontLeft, frontLeftModel);
        UpdateWheel(frontRight, frontRightModel);
        UpdateWheel(rearLeft, rearLeftModel);
        UpdateWheel(rearRight, rearRightModel);
    }

    void UpdateWheel(
        WheelCollider collider,
        Transform wheelModel)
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
}
