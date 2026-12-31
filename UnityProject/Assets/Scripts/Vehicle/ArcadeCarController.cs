using UnityEngine;

namespace NeonDrive.Vehicle
{
    public enum DriveLayout { FrontWheelDrive, RearWheelDrive, AllWheelDrive }

    [RequireComponent(typeof(Rigidbody))]
    public sealed class ArcadeCarController : MonoBehaviour
    {
        [Header("Wheel Colliders")]
        public WheelCollider FrontLeft;
        public WheelCollider FrontRight;
        public WheelCollider RearLeft;
        public WheelCollider RearRight;
        public Transform FrontLeftVisual;
        public Transform FrontRightVisual;
        public Transform RearLeftVisual;
        public Transform RearRightVisual;

        [Header("Drivetrain")]
        public DriveLayout Layout = DriveLayout.RearWheelDrive;
        public float Mass = 1250f;
        public float MaxMotorTorque = 420f;
        public float MaxBrakeTorque = 2600f;
        public float MaxSteerAngle = 30f;
        public float FinalDrive = 3.7f;
        public float[] GearRatios = { 3.1f, 2.15f, 1.55f, 1.18f, .92f, .76f };
        public float ReverseRatio = 3.0f;
        public float IdleRpm = 900f;
        public float RedlineRpm = 7200f;
        public AnimationCurve TorqueCurve = AnimationCurve.EaseInOut(0f, .72f, 1f, 1f);

        [Header("Handling")]
        public float FrontAntiRoll = 7200f;
        public float RearAntiRoll = 6800f;
        public float Downforce = 38f;
        public float DriftGrip = .62f;
        public float NormalGrip = 1f;
        public float NitroTorqueMultiplier = 1.65f;
        public float NitroCapacity = 5f;

        public float SpeedKmh { get; private set; }
        public float EngineRpm { get; private set; }
        public int CurrentGear { get; private set; } = 1;
        public float NitroAmount { get; private set; }
        public bool IsDrifting { get; private set; }

        private Rigidbody body;
        private float shiftTimer;
        private float nitroTimer;
        private float throttle;
        private float brake;
        private float steer;
        private bool handbrake;
        private bool nitro;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = Mass;
            body.centerOfMass = new Vector3(0f, -.42f, .05f);
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            NitroAmount = NitroCapacity;
            ConfigureWheel(FrontLeft); ConfigureWheel(FrontRight); ConfigureWheel(RearLeft); ConfigureWheel(RearRight);
        }

        public void SetInput(float gas, float footBrake, float steering, bool handbrakePressed, bool nitroPressed)
        {
            throttle = Mathf.Clamp01(gas);
            brake = Mathf.Clamp01(footBrake);
            steer = Mathf.Clamp(steering, -1f, 1f);
            handbrake = handbrakePressed;
            nitro = nitroPressed;
        }

        private void FixedUpdate()
        {
            if (!AllWheelsValid()) return;
            float dt = Time.fixedDeltaTime;
            SpeedKmh = body.velocity.magnitude * 3.6f;
            shiftTimer = Mathf.Max(0f, shiftTimer - dt);
            UpdateGearbox();
            float ratio = CurrentGear < 0 ? -ReverseRatio : GearRatios[Mathf.Clamp(CurrentGear - 1, 0, GearRatios.Length - 1)];
            float wheelRpm = (FrontLeft.rpm + FrontRight.rpm + RearLeft.rpm + RearRight.rpm) * .25f;
            EngineRpm = Mathf.Clamp(Mathf.Abs(wheelRpm * ratio * FinalDrive), IdleRpm, RedlineRpm);
            float normalizedRpm = Mathf.InverseLerp(IdleRpm, RedlineRpm, EngineRpm);
            float torque = MaxMotorTorque * Mathf.Max(.2f, TorqueCurve.Evaluate(normalizedRpm)) * throttle;
            bool usingNitro = nitro && NitroAmount > 0f && throttle > .2f;
            if (usingNitro) { torque *= NitroTorqueMultiplier; NitroAmount = Mathf.Max(0f, NitroAmount - dt); }
            else NitroAmount = Mathf.Min(NitroCapacity, NitroAmount + dt * .12f);
            float driveTorque = torque * ratio * FinalDrive;
            ApplyDrive(driveTorque);
            float brakeTorque = brake * MaxBrakeTorque;
            FrontLeft.brakeTorque = brakeTorque; FrontRight.brakeTorque = brakeTorque;
            RearLeft.brakeTorque = brakeTorque + (handbrake ? MaxBrakeTorque * 1.8f : 0f);
            RearRight.brakeTorque = brakeTorque + (handbrake ? MaxBrakeTorque * 1.8f : 0f);
            FrontLeft.steerAngle = steer * MaxSteerAngle;
            FrontRight.steerAngle = steer * MaxSteerAngle;
            ApplyAntiRoll(FrontLeft, FrontRight, FrontAntiRoll);
            ApplyAntiRoll(RearLeft, RearRight, RearAntiRoll);
            body.AddForce(-transform.up * (Downforce * body.velocity.sqrMagnitude), ForceMode.Force);
            IsDrifting = handbrake || (Mathf.Abs(steer) > .35f && SpeedKmh > 32f && Mathf.Abs(GetLateralSpeed()) > 2.2f);
            SetRearGrip(IsDrifting ? DriftGrip : NormalGrip);
            UpdateWheelVisuals();
        }

        private void UpdateGearbox()
        {
            if (shiftTimer > 0f) return;
            if (SpeedKmh < 2f && brake > .4f && throttle < .1f) { CurrentGear = -1; return; }
            if (CurrentGear < 1) CurrentGear = 1;
            float rpm = EngineRpm;
            if (rpm > RedlineRpm * .94f && CurrentGear < GearRatios.Length) { CurrentGear++; shiftTimer = .22f; }
            else if (rpm < RedlineRpm * .38f && CurrentGear > 1) { CurrentGear--; shiftTimer = .28f; }
        }

        private void ApplyDrive(float torque)
        {
            float front = Layout == DriveLayout.FrontWheelDrive ? 1f : Layout == DriveLayout.AllWheelDrive ? .5f : 0f;
            float rear = 1f - front;
            FrontLeft.motorTorque = torque * front * .5f; FrontRight.motorTorque = torque * front * .5f;
            RearLeft.motorTorque = torque * rear * .5f; RearRight.motorTorque = torque * rear * .5f;
        }

        private void ApplyAntiRoll(WheelCollider left, WheelCollider right, float force)
        {
            bool groundedL = left.GetGroundHit(out WheelHit hitL);
            bool groundedR = right.GetGroundHit(out WheelHit hitR);
            float travelL = groundedL ? (-left.transform.InverseTransformPoint(hitL.point).y - left.radius) / left.suspensionDistance : 1f;
            float travelR = groundedR ? (-right.transform.InverseTransformPoint(hitR.point).y - right.radius) / right.suspensionDistance : 1f;
            float antiRollForce = (travelL - travelR) * force;
            if (groundedL) body.AddForceAtPosition(left.transform.up * -antiRollForce, left.transform.position);
            if (groundedR) body.AddForceAtPosition(right.transform.up * antiRollForce, right.transform.position);
        }

        private void SetRearGrip(float multiplier)
        {
            WheelFrictionCurve l = RearLeft.sidewaysFriction; l.stiffness = multiplier; RearLeft.sidewaysFriction = l;
            WheelFrictionCurve r = RearRight.sidewaysFriction; r.stiffness = multiplier; RearRight.sidewaysFriction = r;
        }

        private float GetLateralSpeed() => Vector3.Dot(body.velocity, transform.right);

        private void UpdateWheelVisuals()
        {
            UpdateWheel(FrontLeft, FrontLeftVisual); UpdateWheel(FrontRight, FrontRightVisual);
            UpdateWheel(RearLeft, RearLeftVisual); UpdateWheel(RearRight, RearRightVisual);
        }

        private static void UpdateWheel(WheelCollider collider, Transform visual)
        {
            if (collider != null && visual != null) { collider.GetWorldPose(out Vector3 p, out Quaternion q); visual.SetPositionAndRotation(p, q); }
        }

        private static void ConfigureWheel(WheelCollider wheel)
        {
            if (wheel == null) return;
            JointSpring spring = wheel.suspensionSpring; spring.spring = 35000f; spring.damper = 4500f; spring.targetPosition = .5f; wheel.suspensionSpring = spring;
            WheelFrictionCurve forward = wheel.forwardFriction; forward.extremumSlip = .4f; forward.extremumValue = 1f; forward.asymptoteSlip = .8f; forward.asymptoteValue = .75f; forward.stiffness = 1.15f; wheel.forwardFriction = forward;
            WheelFrictionCurve sideways = wheel.sidewaysFriction; sideways.extremumSlip = .22f; sideways.extremumValue = 1f; sideways.asymptoteSlip = .55f; sideways.asymptoteValue = .78f; sideways.stiffness = 1.1f; wheel.sidewaysFriction = sideways;
        }

        private bool AllWheelsValid() => FrontLeft != null && FrontRight != null && RearLeft != null && RearRight != null;
    }
}
