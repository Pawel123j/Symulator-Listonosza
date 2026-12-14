using Listonosz.Core;
using Listonosz.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Listonosz.Gameplay
{
    /// <summary>
    /// Pętla „dnia pracy" jako maszyna stanów (DayStart → Working → DayEnd). Prowadzi czas pracy i wynik
    /// (punkty wg priorytetu przesyłki + bonus za szybkość), kończy dzień po osiągnięciu celu lub gdy
    /// skończy się czas. Zmiany stanu rozgłasza kanałem SO. Niedostarczone na koniec dnia → nieudane.
    /// </summary>
    public sealed class GameLoopManager : MonoBehaviour
    {
        private const string BestScoreKey = "Listonosz.BestScore";

        [Header("Konfiguracja dnia")]
        [Tooltip("Baza przesyłek na dany dzień (źródło celu, gdy dailyGoal = 0).")]
        [SerializeField] private DeliveryDatabaseSO dayDatabase;

        [Tooltip("Liczba dostaw do zaliczenia (0 = wszystkie z bazy dnia).")]
        [Min(0)]
        [SerializeField] private int dailyGoal = 0;

        [Tooltip("Czas pracy w sekundach.")]
        [Min(10f)]
        [SerializeField] private float dayDurationSeconds = 300f;

        [Tooltip("Czy od razu przejść do pracy, pomijając ekran startu.")]
        [SerializeField] private bool autoStartWork = false;

        [Tooltip("Ile sekund ekran briefingu/podsumowania ignoruje dotyk (chroni przed przypadkowym " +
                 "pominięciem wyniku tapem z rozgrywki). Enter/Start działają od razu.")]
        [Min(0f)]
        [SerializeField] private float tapAdvanceDelaySeconds = 0.75f;

        [Header("Kanały")]
        [SerializeField] private DeliveryEventChannelSO onCompleted;
        [SerializeField] private GameStateEventChannelSO onStateChanged;

        [Header("Powiązania (opcjonalne)")]
        [Tooltip("Serwis dostaw — na koniec dnia oznacza niesione przesyłki jako nieudane.")]
        [SerializeField] private DeliveryService deliveryService;

        private GameState _state = GameState.DayStart;
        private int _completed;
        private int _score;
        private int _combo;
        private int _bestScore;
        private float _timeRemaining;
        private float _stateAge;
        private int _baseScore;
        private int _timeBonus;
        private int _comboBonus;
        private int _maxCombo;
        private DayReport _lastReport;
        private InputAction _advanceAction;
        private InputAction _tapAdvanceAction;

        /// <summary>Bieżący stan dnia.</summary>
        public GameState State => _state;

        /// <summary>Cel dnia (liczba dostaw); przy dailyGoal = 0 to liczność bazy dnia.</summary>
        public int Goal => dailyGoal > 0 ? dailyGoal : (dayDatabase != null ? dayDatabase.Count : 0);

        /// <summary>Liczba zaliczonych dostaw w bieżącym dniu.</summary>
        public int CompletedCount => _completed;

        /// <summary>Aktualny wynik punktowy.</summary>
        public int Score => _score;

        public int BestScore => _bestScore;

        public int Combo => _combo;

        /// <summary>Pozostały czas pracy w sekundach.</summary>
        public float TimeRemaining => _timeRemaining;

        /// <summary>Całkowity czas dnia w sekundach.</summary>
        public float DayDuration => dayDurationSeconds;

        /// <summary>Baza przesyłek bieżącego dnia (do briefingu).</summary>
        public DeliveryDatabaseSO DayDatabase => dayDatabase;

        /// <summary>Podsumowanie ostatniego zakończonego dnia (ważne w stanie DayEnd).</summary>
        public DayReport LastReport => _lastReport;

        /// <summary>Czy tap/klik przejdzie dalej z briefingu lub podsumowania (po krótkiej blokadzie).</summary>
        public bool CanAdvanceByTap => _state != GameState.Working && _stateAge >= tapAdvanceDelaySeconds;

        public int StarRating
        {
            get
            {
                if (Goal <= 0 || _completed <= 0)
                {
                    return 0;
                }

                float completion = _completed / (float)Goal;
                if (completion >= 1f && _timeRemaining >= dayDurationSeconds * 0.33f)
                {
                    return 3;
                }

                if (completion >= 0.8f)
                {
                    return 2;
                }

                return 1;
            }
        }

        private void Awake()
        {
            _bestScore = PlayerPrefs.GetInt(BestScoreKey, 0);

            _advanceAction = new InputAction("Advance", InputActionType.Button);
            _advanceAction.AddBinding("<Keyboard>/enter");
            _advanceAction.AddBinding("<Keyboard>/numpadEnter");
            _advanceAction.AddBinding("<Gamepad>/start");
            _advanceAction.performed += OnAdvance;

            // Tap/klik — ekrany dnia na mobile. Osobna akcja, bo działa dopiero po tapAdvanceDelaySeconds.
            _tapAdvanceAction = new InputAction("AdvanceTap", InputActionType.Button);
            _tapAdvanceAction.AddBinding("<Pointer>/press");
            _tapAdvanceAction.performed += OnTapAdvance;
        }

        private void OnEnable()
        {
            if (onCompleted != null)
            {
                onCompleted.OnEventRaised += HandleCompleted;
            }

            _advanceAction?.Enable();
            _tapAdvanceAction?.Enable();
        }

        private void OnDisable()
        {
            if (onCompleted != null)
            {
                onCompleted.OnEventRaised -= HandleCompleted;
            }

            _advanceAction?.Disable();
            _tapAdvanceAction?.Disable();
        }

        private void OnDestroy()
        {
            if (_advanceAction != null)
            {
                _advanceAction.performed -= OnAdvance;
                _advanceAction.Dispose();
            }

            if (_tapAdvanceAction != null)
            {
                _tapAdvanceAction.performed -= OnTapAdvance;
                _tapAdvanceAction.Dispose();
            }

            MobileInput.MovementLocked = false;
        }

        private void Start()
        {
            StartDay();
        }

        private void Update()
        {
            _stateAge += Time.deltaTime;
            if (_state != GameState.Working)
            {
                return;
            }

            _timeRemaining -= Time.deltaTime;
            if (_timeRemaining <= 0f)
            {
                _timeRemaining = 0f;
                EndDay();
            }
        }

        /// <summary>Rozpoczyna nowy dzień: zeruje licznik, wynik i czas, wchodzi w stan DayStart.</summary>
        public void StartDay()
        {
            if (deliveryService != null)
            {
                deliveryService.ResetForNewDay();
            }

            _completed = 0;
            _score = 0;
            _combo = 0;
            _baseScore = 0;
            _timeBonus = 0;
            _comboBonus = 0;
            _maxCombo = 0;
            _timeRemaining = dayDurationSeconds;
            SetState(GameState.DayStart);

            string day = dayDatabase != null ? dayDatabase.DayLabel : "?";
            Debug.Log($"[Listonosz] Start dnia '{day}' - cel: {Goal} dostaw, czas: {dayDurationSeconds:0}s.", this);

            if (autoStartWork)
            {
                BeginWork();
            }
        }

        /// <summary>Przechodzi z briefingu do pracy (uruchamia stoper).</summary>
        public void BeginWork()
        {
            if (_state != GameState.DayStart)
            {
                return;
            }

            _timeRemaining = dayDurationSeconds;
            SetState(GameState.Working);
            Debug.Log($"[Listonosz] Praca rozpoczeta - czas: {dayDurationSeconds:0}s.", this);
        }

        /// <summary>Kończy dzień: niedostarczone oznacza jako nieudane i pokazuje podsumowanie.</summary>
        public void EndDay()
        {
            if (_state == GameState.DayEnd)
            {
                return;
            }

            int failedInBag = 0;
            if (deliveryService != null)
            {
                failedInBag = deliveryService.CarriedCount;
                deliveryService.FailAllCarried();
            }

            bool newBest = _score > _bestScore;
            if (newBest)
            {
                _bestScore = _score;
                PlayerPrefs.SetInt(BestScoreKey, _bestScore);
                PlayerPrefs.Save();
            }

            _lastReport = new DayReport(dayDatabase != null ? dayDatabase.DayLabel : string.Empty, Goal, _completed,
                failedInBag, _score, _baseScore, _timeBonus, _comboBonus, _maxCombo, _bestScore, newBest,
                StarRating, _timeRemaining, dayDurationSeconds);

            SetState(GameState.DayEnd);
            Debug.Log($"[Listonosz] Koniec dnia. Zaliczone: {_completed}/{Goal}. Wynik: {_score}.", this);
        }

        private void HandleCompleted(DeliverySO delivery)
        {
            if (_state != GameState.Working)
            {
                return;
            }

            _completed++;
            _combo++;
            _maxCombo = Mathf.Max(_maxCombo, _combo);

            int baseScore = ScoreFor(delivery);
            int timeBonus = Mathf.RoundToInt(_timeRemaining * 0.25f);
            int comboBonus = Mathf.Min((_combo - 1) * 25, 150);
            _baseScore += baseScore;
            _timeBonus += timeBonus;
            _comboBonus += comboBonus;
            _score += baseScore + timeBonus + comboBonus;

            if (Goal > 0 && _completed >= Goal)
            {
                EndDay();
            }
        }

        private static int ScoreFor(DeliverySO delivery)
        {
            if (delivery == null)
            {
                return 100;
            }

            switch (delivery.Priority)
            {
                case DeliveryPriority.High: return 150;
                case DeliveryPriority.Low: return 70;
                default: return 100;
            }
        }

        private void OnTapAdvance(InputAction.CallbackContext ctx)
        {
            if (CanAdvanceByTap)
            {
                OnAdvance(ctx);
            }
        }

        private void OnAdvance(InputAction.CallbackContext _)
        {
            switch (_state)
            {
                case GameState.DayStart:
                    BeginWork();
                    break;
                case GameState.DayEnd:
                    StartDay(); // restart pętli — nowy dzień
                    break;
            }
        }

        private void SetState(GameState next)
        {
            if (deliveryService != null)
            {
                deliveryService.InteractionsEnabled = next == GameState.Working;
            }

            // Poza pracą listonosz stoi; palec trzymany w chwili zmiany (tap zamykający briefing, joystick
            // przy końcu czasu) nie może przenieść się do kolejnego ekranu jako ruch ani interakcja.
            MobileInput.MovementLocked = next != GameState.Working;
            MobileInput.IgnoreHeldTouches();

            _stateAge = 0f;
            _state = next;
            onStateChanged?.Raise(next);
        }
    }
}
