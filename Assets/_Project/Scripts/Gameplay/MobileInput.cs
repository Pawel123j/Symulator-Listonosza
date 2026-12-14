using UnityEngine;

namespace Listonosz.Gameplay
{
    /// <summary>
    /// Pomost wejścia dotykowego: <see cref="TouchControls"/> tu zapisuje stan (wektor ruchu, żądanie
    /// interakcji, dane wizualizacji joysticka), a <see cref="PlayerController"/> / <see cref="DeliveryService"/>
    /// i widżety UI tylko odczytują. Dzięki temu sterowanie dotykowe nie tworzy sztywnych referencji
    /// między komponentami — to cienka, współdzielona granica wejścia.
    /// </summary>
    public static class MobileInput
    {
        /// <summary>Wektor ruchu z joysticka dotykowego (znormalizowany do długości &lt;= 1).</summary>
        public static Vector2 Move;

        /// <summary>Czy joystick jest aktualnie aktywny (do wizualizacji).</summary>
        public static bool JoystickActive;

        /// <summary>Punkt zaczepienia joysticka w pikselach ekranu (origin dotyku).</summary>
        public static Vector2 OriginScreen;

        /// <summary>Aktualna pozycja palca w pikselach ekranu.</summary>
        public static Vector2 CurrentScreen;

        /// <summary>Ruch zablokowany poza pracą (briefing, podsumowanie). Ustawia <see cref="GameLoopManager"/>;
        /// domyślnie false, więc scena bez pętli dnia steruje się normalnie.</summary>
        public static bool MovementLocked;

        private static bool _interactQueued;
        private static bool _ignoreHeldTouches;
        private static int _ignoreRequestFrame = -1;

        /// <summary>Prosi sterowanie dotykowe, by zignorowało palce trzymane na ekranie w chwili zmiany stanu
        /// (np. tap, który zamknął briefing, nie może jednocześnie odebrać przesyłki ani ruszyć joysticka).
        /// Kolejne, nowe dotknięcia działają normalnie.</summary>
        public static void IgnoreHeldTouches()
        {
            _ignoreHeldTouches = true;
            _ignoreRequestFrame = Time.frameCount;
            _interactQueued = false;
            Move = Vector2.zero;
            JoystickActive = false;
        }

        /// <summary>Zwraca true raz po <see cref="IgnoreHeldTouches"/> (czyta <see cref="TouchRouter"/>).
        /// <paramref name="includeNewTouches"/> = żądanie padło w tej samej klatce, więc dotyk, który właśnie
        /// się zaczął (np. tap zamykający briefing), też należy do „trzymanych"; dotyk zaczęty w późniejszej
        /// klatce jest już nowym gestem.</summary>
        public static bool ConsumeIgnoreHeldTouches(out bool includeNewTouches)
        {
            bool v = _ignoreHeldTouches;
            includeNewTouches = v && _ignoreRequestFrame == Time.frameCount;
            _ignoreHeldTouches = false;
            return v;
        }

        /// <summary>Zgłasza żądanie interakcji (tap). Pobierane raz przez <see cref="ConsumeInteract"/>.</summary>
        public static void QueueInteract() => _interactQueued = true;

        /// <summary>Zwraca true raz, jeśli było żądanie interakcji, i je czyści.</summary>
        public static bool ConsumeInteract()
        {
            if (!_interactQueued)
            {
                return false;
            }

            _interactQueued = false;
            return true;
        }

        /// <summary>Czyści cały stan wejścia dotykowego.</summary>
        public static void Reset()
        {
            Move = Vector2.zero;
            JoystickActive = false;
            MovementLocked = false;
            _interactQueued = false;
            _ignoreHeldTouches = false;
            _ignoreRequestFrame = -1;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad() => Reset();
    }
}
