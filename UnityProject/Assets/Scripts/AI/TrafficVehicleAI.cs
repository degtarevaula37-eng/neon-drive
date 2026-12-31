using UnityEngine;
using NeonDrive.Vehicle;

namespace NeonDrive.AI
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TrafficVehicleAI : MonoBehaviour
    {
        [Header("Route")]
        public Transform[] Waypoints;
        public float ReachDistance = 7f;
        public bool LoopRoute = true;
        [Header("Driving")]
        public float CruiseSpeedKmh = 72f;
        public float Acceleration = .65f;
        public float BrakeStrength = .8f;
        public float SteeringSensitivity = 1.8f;
        public float ObstacleCheckDistance = 18f;
        public LayerMask ObstacleMask = ~0;

        private Rigidbody body;
        private int waypointIndex;
        private float speedInput;
        private float steerInput;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.centerOfMass = new Vector3(0f, -.4f, 0f);
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private void FixedUpdate()
        {
            if (Waypoints == null || Waypoints.Length == 0) return;
            Transform target = Waypoints[waypointIndex];
            Vector3 local = transform.InverseTransformPoint(target.position);
            if (local.magnitude < ReachDistance)
            {
                waypointIndex++;
                if (waypointIndex >= Waypoints.Length)
                {
                    if (!LoopRoute) { enabled = false; return; }
                    waypointIndex = 0;
                }
                target = Waypoints[waypointIndex];
                local = transform.InverseTransformPoint(target.position);
            }

            float angle = Mathf.Atan2(local.x, Mathf.Max(.1f, local.z)) * Mathf.Rad2Deg;
            steerInput = Mathf.Clamp(angle / 48f * SteeringSensitivity, -1f, 1f);
            float speed = body.velocity.magnitude * 3.6f;
            bool blocked = Physics.SphereCast(transform.position + Vector3.up * .7f, .65f,
                transform.forward, out RaycastHit hit, ObstacleCheckDistance, ObstacleMask,
                QueryTriggerInteraction.Ignore) && hit.transform.root != transform.root;
            float desired = blocked ? 0f : CruiseSpeedKmh;
            speedInput = speed < desired - 3f ? Acceleration : speed > desired + 4f ? -BrakeStrength : 0f;

            body.AddForce(transform.forward * (speedInput >= 0f ? speedInput * 4200f : speedInput * 6500f));
            body.AddTorque(Vector3.up * (steerInput * Mathf.Clamp(speed / 35f, .25f, 1.2f) * 2600f));
            body.AddForce(-transform.up * body.velocity.sqrMagnitude * 22f);
        }

        private void OnDrawGizmosSelected()
        {
            if (Waypoints == null) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < Waypoints.Length; i++)
            {
                if (Waypoints[i] == null) continue;
                Gizmos.DrawSphere(Waypoints[i].position, .7f);
                if (i + 1 < Waypoints.Length && Waypoints[i + 1] != null)
                    Gizmos.DrawLine(Waypoints[i].position, Waypoints[i + 1].position);
            }
        }
    }
}