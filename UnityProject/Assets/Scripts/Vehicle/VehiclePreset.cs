using UnityEngine;

namespace NeonDrive.Vehicle
{
    [CreateAssetMenu(menuName = "Neon Drive/Vehicle Preset", fileName = "VehiclePreset")]
    public sealed class VehiclePreset : ScriptableObject
    {
        public string DisplayName = "Street Sport";
        public DriveLayout Layout = DriveLayout.RearWheelDrive;
        [Min(600f)] public float Mass = 1250f;
        [Min(100f)] public float MaxMotorTorque = 420f;
        [Min(1000f)] public float MaxBrakeTorque = 2600f;
        [Range(15f, 45f)] public float MaxSteerAngle = 30f;
        [Range(1.5f, 5f)] public float FinalDrive = 3.7f;
        [Range(.3f, 1f)] public float DriftGrip = .62f;
        [Range(1f, 2.5f)] public float NitroTorqueMultiplier = 1.65f;
        [Min(1f)] public float NitroCapacity = 5f;

        public void ApplyTo(ArcadeCarController car)
        {
            if (car == null) return;
            car.Layout = Layout;
            car.Mass = Mass;
            car.MaxMotorTorque = MaxMotorTorque;
            car.MaxBrakeTorque = MaxBrakeTorque;
            car.MaxSteerAngle = MaxSteerAngle;
            car.FinalDrive = FinalDrive;
            car.DriftGrip = DriftGrip;
            car.NitroTorqueMultiplier = NitroTorqueMultiplier;
            car.NitroCapacity = NitroCapacity;
        }
    }
}