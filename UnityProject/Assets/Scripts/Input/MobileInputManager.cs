using UnityEngine;
using UnityEngine.EventSystems;

namespace NeonDrive.Input
{
    public enum MobileControl { Throttle, Brake, Left, Right, Handbrake, Nitro }

    public sealed class MobileInputManager : MonoBehaviour
    {
        public bool UseAccelerometer;
        public float SteeringSensitivity = 2.2f;
        private bool throttle, brake, left, right, handbrake, nitro;
        public float Gas => throttle ? 1f : 0f;
        public float FootBrake => brake ? 1f : 0f;
        public float Steering => UseAccelerometer ? Mathf.Clamp(Input.acceleration.x * SteeringSensitivity, -1f, 1f) : (right ? 1f : 0f) - (left ? 1f : 0f);
        public bool Handbrake => handbrake;
        public bool Nitro => nitro;

        public void SetPressed(MobileControl control, bool pressed)
        {
            switch (control)
            {
                case MobileControl.Throttle: throttle = pressed; break;
                case MobileControl.Brake: brake = pressed; break;
                case MobileControl.Left: left = pressed; break;
                case MobileControl.Right: right = pressed; break;
                case MobileControl.Handbrake: handbrake = pressed; break;
                case MobileControl.Nitro: nitro = pressed; break;
            }
        }

        private void Update()
        {
            if (Application.isMobilePlatform) return;
            throttle = UnityEngine.Input.GetKey(KeyCode.W) || UnityEngine.Input.GetKey(KeyCode.UpArrow);
            brake = UnityEngine.Input.GetKey(KeyCode.S) || UnityEngine.Input.GetKey(KeyCode.DownArrow);
            left = UnityEngine.Input.GetKey(KeyCode.A) || UnityEngine.Input.GetKey(KeyCode.LeftArrow);
            right = UnityEngine.Input.GetKey(KeyCode.D) || UnityEngine.Input.GetKey(KeyCode.RightArrow);
            handbrake = UnityEngine.Input.GetKey(KeyCode.Space);
            nitro = UnityEngine.Input.GetKey(KeyCode.LeftShift);
        }
    }

    public sealed class MobileControlButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public MobileControl Control;
        private MobileInputManager manager;
        private void Awake() { manager = FindObjectOfType<MobileInputManager>(); }
        public void OnPointerDown(PointerEventData eventData) { if (manager != null) manager.SetPressed(Control, true); }
        public void OnPointerUp(PointerEventData eventData) { if (manager != null) manager.SetPressed(Control, false); }
        public void OnPointerExit(PointerEventData eventData) { if (manager != null) manager.SetPressed(Control, false); }
        private void OnDisable() { if (manager != null) manager.SetPressed(Control, false); }
    }
}
