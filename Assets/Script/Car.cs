using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class CasualCarControllerToggleHandbrake : MonoBehaviour
{
    [Header("Wheels")]
    public WheelCollider frontLeftCollider;
    public Transform frontLeftMesh;
    public WheelCollider frontRightCollider;
    public Transform frontRightMesh;
    public WheelCollider rearLeftCollider;
    public Transform rearLeftMesh;
    public WheelCollider rearRightCollider;
    public Transform rearRightMesh;

    [Header("Drive (casual)")]
    public float motorForce = 2600f;
    public float reverseForce = 2000f;
    public float maxSpeedKmh = 140f;

    [Header("Steering")]
    public float maxSteerAngle = 32f;
    public float steerAtMaxSpeed = 12f;
    public float steerSmooth = 10f;

    [Header("Brakes")]
    public float brakeForce = 6500f;

    [Header("Handbrake (toggle + drift)")]
    public float handbrakeBrakeTorque = 9000f;
    public float rearSideStiffnessNormal = 2.2f;
    public float rearSideStiffnessHandbrake = 0.7f;

    [Header("Stability")]
    public Vector3 centerOfMassOffset = new Vector3(0, -0.4f, 0);
    public float downforce = 20f;

    [Header("Stuck / anti-wall reverse")]
    public float stuckSpeedKmh = 2.0f;
    public float forwardSpeedForBrake = 2f;

    [Header("Engine Audio (2 states)")]
    public AudioSource engineIdleSource;
    public AudioSource engineDriveSource;
    public float idleVolume = 0.35f;
    public float driveMaxVolume = 0.9f;
    public float idlePitch = 1.0f;
    public float driveMinPitch = 0.9f;
    public float driveMaxPitch = 2.0f;
    public float audioSmooth = 8f;
    public float driveStartKmh = 5f;

    Rigidbody rb;

    float throttle;
    float steer;
    float currentSteerAngle;

    bool handbrakeToggled;

    WheelFrictionCurve rearLeftSideBase;
    WheelFrictionCurve rearRightSideBase;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass += centerOfMassOffset;

        if (rearLeftCollider != null) rearLeftSideBase = rearLeftCollider.sidewaysFriction;
        if (rearRightCollider != null) rearRightSideBase = rearRightCollider.sidewaysFriction;

        ApplyHandbrakeState(false);
        InitializeEngineSounds();
    }

    void Update()
    {
        GatherInput();
        HandleEngineSounds();
    }

    void FixedUpdate()
    {
        float speedKmh = rb.linearVelocity.magnitude * 3.6f;

        ApplySteering(speedKmh);
        ApplyMotorAndBrakes(speedKmh);
        ApplyDownforce();
        AnimateWheels();
    }

    void GatherInput()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.spaceKey.wasPressedThisFrame)
        {
            handbrakeToggled = !handbrakeToggled;
            ApplyHandbrakeState(handbrakeToggled);
        }

        float t = 0f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) t += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) t -= 1f;
        throttle = Mathf.Clamp(t, -1f, 1f);

        float s = 0f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) s -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) s += 1f;
        steer = Mathf.Clamp(s, -1f, 1f);
    }

    void ApplySteering(float speedKmh)
    {
        float steerRange = Mathf.Lerp(maxSteerAngle, steerAtMaxSpeed, Mathf.InverseLerp(0f, maxSpeedKmh, speedKmh));
        float target = steer * steerRange;
        currentSteerAngle = Mathf.Lerp(currentSteerAngle, target, Time.fixedDeltaTime * steerSmooth);

        frontLeftCollider.steerAngle = currentSteerAngle;
        frontRightCollider.steerAngle = currentSteerAngle;
    }

    void ApplyMotorAndBrakes(float speedKmh)
    {
        SetAllBrakeTorque(0f);

        if (speedKmh > maxSpeedKmh && throttle > 0f)
        {
            SetRearMotorTorque(0f);
            return;
        }

        Vector3 vel = rb.linearVelocity;
        float forwardSpeed = Vector3.Dot(transform.forward, vel);
        float speedKmhNow = vel.magnitude * 3.6f;
        bool stuck = speedKmhNow < stuckSpeedKmh;

        if (handbrakeToggled)
        {
            rearLeftCollider.brakeTorque = handbrakeBrakeTorque;
            rearRightCollider.brakeTorque = handbrakeBrakeTorque;
        }

        if (throttle > 0.01f)
        {
            SetRearMotorTorque(throttle * motorForce);
            return;
        }

        if (throttle < -0.01f)
        {
            if (forwardSpeed > forwardSpeedForBrake && !stuck)
            {
                ApplyFootBrake(Mathf.Abs(throttle) * brakeForce);
                SetRearMotorTorque(0f);
            }
            else
            {
                SetAllBrakeTorque(0f);
                SetRearMotorTorque(throttle * reverseForce);
            }
            return;
        }

        SetRearMotorTorque(0f);
    }

    void ApplyHandbrakeState(bool enabled)
    {
        if (rearLeftCollider != null)
        {
            var s = rearLeftSideBase;
            s.stiffness = enabled ? rearSideStiffnessHandbrake : rearSideStiffnessNormal;
            rearLeftCollider.sidewaysFriction = s;
        }

        if (rearRightCollider != null)
        {
            var s = rearRightSideBase;
            s.stiffness = enabled ? rearSideStiffnessHandbrake : rearSideStiffnessNormal;
            rearRightCollider.sidewaysFriction = s;
        }
    }

    void SetRearMotorTorque(float torque)
    {
        rearLeftCollider.motorTorque = torque;
        rearRightCollider.motorTorque = torque;

        frontLeftCollider.motorTorque = 0f;
        frontRightCollider.motorTorque = 0f;
    }

    void SetAllBrakeTorque(float torque)
    {
        frontLeftCollider.brakeTorque = torque;
        frontRightCollider.brakeTorque = torque;
        rearLeftCollider.brakeTorque = torque;
        rearRightCollider.brakeTorque = torque;
    }

    void ApplyFootBrake(float brake)
    {
        frontLeftCollider.brakeTorque = brake * 0.7f;
        frontRightCollider.brakeTorque = brake * 0.7f;
        rearLeftCollider.brakeTorque = Mathf.Max(rearLeftCollider.brakeTorque, brake * 0.3f);
        rearRightCollider.brakeTorque = Mathf.Max(rearRightCollider.brakeTorque, brake * 0.3f);
    }

    void ApplyDownforce()
    {
        rb.AddForce(-transform.up * downforce * rb.linearVelocity.magnitude);
    }

    void AnimateWheels()
    {
        AnimateWheel(frontLeftCollider, frontLeftMesh);
        AnimateWheel(frontRightCollider, frontRightMesh);
        AnimateWheel(rearLeftCollider, rearLeftMesh);
        AnimateWheel(rearRightCollider, rearRightMesh);
    }

    void AnimateWheel(WheelCollider col, Transform mesh)
    {
        if (col == null || mesh == null) return;
        col.GetWorldPose(out Vector3 pos, out Quaternion rot);
        mesh.position = pos;
        mesh.rotation = rot;
    }

    void InitializeEngineSounds()
    {
        if (engineIdleSource != null)
        {
            engineIdleSource.loop = true;
            engineIdleSource.volume = idleVolume;
            engineIdleSource.pitch = idlePitch;
            if (!engineIdleSource.isPlaying) engineIdleSource.Play();
        }

        if (engineDriveSource != null)
        {
            engineDriveSource.loop = true;
            engineDriveSource.volume = 0f;
            engineDriveSource.pitch = driveMinPitch;
            if (!engineDriveSource.isPlaying) engineDriveSource.Play();
        }
    }

    void HandleEngineSounds()
    {
        float speedKmh = rb.linearVelocity.magnitude * 3.6f;
        float speedT = Mathf.InverseLerp(driveStartKmh, maxSpeedKmh, speedKmh);

        float throttleT = Mathf.Clamp01(Mathf.Abs(throttle)); 
        float driveT = Mathf.Clamp01(Mathf.Max(speedT, throttleT));

        if (engineIdleSource != null)
        {
            float targetVol = Mathf.Lerp(idleVolume, 0.08f, driveT);
            engineIdleSource.volume = Mathf.Lerp(engineIdleSource.volume, targetVol, Time.deltaTime * audioSmooth);
            engineIdleSource.pitch = Mathf.Lerp(engineIdleSource.pitch, idlePitch, Time.deltaTime * audioSmooth);
        }

        if (engineDriveSource != null)
        {
            float targetVol = driveT * driveMaxVolume;
            float targetPitch = Mathf.Lerp(driveMinPitch, driveMaxPitch, driveT);

            engineDriveSource.volume = Mathf.Lerp(engineDriveSource.volume, targetVol, Time.deltaTime * audioSmooth);
            engineDriveSource.pitch = Mathf.Lerp(engineDriveSource.pitch, targetPitch, Time.deltaTime * audioSmooth);
        }
    }

}
