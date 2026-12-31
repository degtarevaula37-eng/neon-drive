using UnityEngine;

namespace NeonDrive.Vehicle
{
    public sealed class FollowCarCamera : MonoBehaviour
    {
        public Transform Target;
        public Vector3 Offset = new Vector3(0f, 4.5f, -8f);

        private void LateUpdate()
        {
            if (Target == null) return;
            Vector3 desired = Target.TransformPoint(Offset);
            transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * 5f);
            transform.LookAt(Target.position + Vector3.up * .8f);
        }
    }
}
