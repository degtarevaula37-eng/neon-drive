using NeonDrive.Input;
using UnityEngine;

namespace NeonDrive.Vehicle
{
    public sealed class CarInputBridge : MonoBehaviour
    {
        public ArcadeCarController Controller;
        public MobileInputManager InputManager;

        private void Update()
        {
            if (Controller != null && InputManager != null)
                Controller.SetInput(InputManager.Gas, InputManager.FootBrake, InputManager.Steering,
                    InputManager.Handbrake, InputManager.Nitro);
        }
    }
}
