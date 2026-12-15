using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Listonosz.Gameplay
{
    /// <summary>
    /// Sterowanie dotykowe (mobile) czytane bezpośrednio z <see cref="Touchscreen"/> — bez EventSystem
    /// ani On-Screen Controls. Ten komponent tylko tłumaczy dotyki Input System na <see cref="TouchStage"/>;
    /// decyzje (lewa połowa = joystick, prawa = tap interakcji, ignorowanie palców trzymanych przy
    /// zmianie stanu dnia) podejmuje testowalny <see cref="TouchRouter"/>. Działa równolegle z klawiaturą/padem.
    /// </summary>
    public sealed class TouchControls : MonoBehaviour
    {
        [Tooltip("Promień (w pikselach), przy którym wychylenie joysticka daje pełną prędkość.")]
        [Min(20f)]
        [SerializeField] private float joystickRadiusPixels = 140f;

        private readonly TouchRouter _router = new TouchRouter();

        private void OnDisable() => _router.ResetMove();

        private void Update()
        {
            Touchscreen ts = Touchscreen.current;
            if (ts == null)
            {
                return; // brak ekranu dotykowego (np. desktop bez symulacji) — gra steruje się klawiaturą
            }

            _router.JoystickRadiusPixels = joystickRadiusPixels;
            _router.BeginFrame();
            float width = Screen.width;

            foreach (TouchControl touch in ts.touches)
            {
                UnityEngine.InputSystem.TouchPhase phase = touch.phase.ReadValue();
                TouchStage stage;
                switch (phase)
                {
                    case UnityEngine.InputSystem.TouchPhase.Began:
                        stage = TouchStage.Began;
                        break;
                    case UnityEngine.InputSystem.TouchPhase.Moved:
                    case UnityEngine.InputSystem.TouchPhase.Stationary:
                        stage = TouchStage.Held;
                        break;
                    case UnityEngine.InputSystem.TouchPhase.Ended:
                    case UnityEngine.InputSystem.TouchPhase.Canceled:
                        stage = TouchStage.Ended;
                        break;
                    default:
                        continue;
                }

                _router.Feed(touch.touchId.ReadValue(), stage, touch.position.ReadValue(), width);
            }

            _router.EndFrame();
        }
    }
}
