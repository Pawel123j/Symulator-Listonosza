using System.Collections.Generic;
using UnityEngine;

namespace Listonosz.Gameplay
{
    /// <summary>Etap dotyku przekazany do <see cref="TouchRouter"/> (niezależny od Input System).</summary>
    public enum TouchStage
    {
        Began,
        Held,
        Ended,
    }

    /// <summary>
    /// Czysta logika sterowania dotykowego, oddzielona od <see cref="TouchControls"/>, żeby dało się ją
    /// przetestować bez urządzenia: lewa połowa ekranu = pływający joystick (pierwszy palec), prawa
    /// połowa = tap interakcji. Wynik trafia do <see cref="MobileInput"/>. Palce trzymane w chwili
    /// <see cref="MobileInput.IgnoreHeldTouches"/> są ignorowane aż do ich podniesienia.
    /// </summary>
    public sealed class TouchRouter
    {
        private readonly HashSet<int> _ignored = new HashSet<int>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private int _moveId = -1;
        private Vector2 _origin;
        private bool _moveSeen;
        private bool _ignoreHeld;
        private bool _ignoreBegan;

        public TouchRouter(float joystickRadiusPixels = 140f)
        {
            JoystickRadiusPixels = joystickRadiusPixels;
        }

        /// <summary>Promień (px), przy którym wychylenie daje pełną prędkość.</summary>
        public float JoystickRadiusPixels { get; set; }

        /// <summary>Id palca prowadzącego joystick (-1 = brak).</summary>
        public int MoveTouchId => _moveId;

        /// <summary>Początek klatki: odbiera ewentualne żądanie zignorowania trzymanych palców.</summary>
        public void BeginFrame()
        {
            _seen.Clear();
            _moveSeen = false;
            if (MobileInput.ConsumeIgnoreHeldTouches(out bool includeNew))
            {
                _ignoreHeld = true;
                _ignoreBegan = includeNew;
            }
        }

        /// <summary>Jeden aktywny dotyk w tej klatce.</summary>
        public void Feed(int id, TouchStage stage, Vector2 position, float screenWidth)
        {
            _seen.Add(id);

            if ((_ignoreHeld && stage == TouchStage.Held) || (_ignoreBegan && stage == TouchStage.Began))
            {
                _ignored.Add(id);
            }

            if (_ignored.Contains(id))
            {
                if (stage == TouchStage.Ended)
                {
                    _ignored.Remove(id);
                }

                if (id == _moveId)
                {
                    ResetMove();
                }

                return;
            }

            bool leftHalf = position.x < screenWidth * 0.5f;
            if (stage == TouchStage.Began)
            {
                if (leftHalf && _moveId == -1)
                {
                    _moveId = id;
                    _origin = position;
                    MobileInput.JoystickActive = true;
                    MobileInput.OriginScreen = position;
                    MobileInput.CurrentScreen = position;
                }
                else if (!leftHalf)
                {
                    MobileInput.QueueInteract();
                }
            }

            if (id != _moveId)
            {
                return;
            }

            if (stage == TouchStage.Ended)
            {
                ResetMove();
                return;
            }

            _moveSeen = true;
            Vector2 v = (position - _origin) / Mathf.Max(1f, JoystickRadiusPixels);
            if (v.sqrMagnitude > 1f)
            {
                v.Normalize();
            }

            MobileInput.Move = v;
            MobileInput.CurrentScreen = position;
        }

        /// <summary>Koniec klatki: palec joysticka, który zniknął bez „Ended", też zwalnia joystick.</summary>
        public void EndFrame()
        {
            _ignoreHeld = false;
            _ignoreBegan = false;
            _ignored.RemoveWhere(id => !_seen.Contains(id));
            if (_moveId != -1 && !_moveSeen)
            {
                ResetMove();
            }
        }

        /// <summary>Zwalnia joystick (np. przy wyłączeniu komponentu).</summary>
        public void ResetMove()
        {
            _moveId = -1;
            MobileInput.Move = Vector2.zero;
            MobileInput.JoystickActive = false;
        }
    }
}
