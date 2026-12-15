using Listonosz.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Listonosz.UI
{
    /// <summary>
    /// Podpowiedź interakcji: pokazuje akcję dostępną w zasięgu (np. „Dostarcz", „Odbierz przesyłki").
    /// To cienki widok stanu rozgrywki — subskrybuje zdarzenie <see cref="DeliveryService.InteractableChanged"/>
    /// i czyta <see cref="IInteractable.InteractionPrompt"/>. Uwaga: domenowe zdarzenia dostaw nadal lecą
    /// kanałami SO (patrz ADR-0001/0004); tu czytamy stan bezpośrednio, bo to lokalny wskaźnik czasu rzeczywistego.
    /// </summary>
    public sealed class InteractionPromptHud : MonoBehaviour
    {
        [Tooltip("Serwis dostaw (na obiekcie gracza) — źródło bieżącego obiektu w zasięgu.")]
        [SerializeField] private DeliveryService deliveryService;

        [Tooltip("Jak długo (s) widać komunikat po interakcji, np. „Nie masz przesyłki na ten adres\".")]
        [Min(0.5f)]
        [SerializeField] private float noticeSeconds = 2.5f;

        private Text _label;
        private IInteractable _current;
        private string _notice;
        private float _noticeLeft;

        private void Awake() => BuildUi();

        private void OnEnable()
        {
            if (deliveryService != null)
            {
                deliveryService.InteractableChanged += OnInteractableChanged;
                deliveryService.Notice += OnNotice;
                OnInteractableChanged(deliveryService.CurrentInteractable);
            }
        }

        private void OnDisable()
        {
            if (deliveryService != null)
            {
                deliveryService.InteractableChanged -= OnInteractableChanged;
                deliveryService.Notice -= OnNotice;
            }
        }

        private void Update()
        {
            if (_noticeLeft <= 0f)
            {
                return;
            }

            _noticeLeft -= Time.deltaTime;
            if (_noticeLeft <= 0f)
            {
                _notice = null;
                Refresh();
            }
        }

        // Komunikat po interakcji — jedyna informacja zwrotna np. przy błędnym adresie, więc musi być
        // widoczna na telefonie, a nie tylko w Console.
        private void OnNotice(string message)
        {
            _notice = message;
            _noticeLeft = noticeSeconds;
            Refresh();
        }

        private void OnInteractableChanged(IInteractable interactable)
        {
            _current = interactable;
            Refresh();
        }

        private void Refresh()
        {
            if (_label == null)
            {
                return;
            }

            string prompt = _current != null
                ? $"{_current.InteractionPrompt}\n(dotknij prawa strone ekranu / E)"
                : string.Empty;
            _label.text = string.IsNullOrEmpty(_notice)
                ? prompt
                : (prompt.Length > 0 ? $"{_notice}\n{prompt}" : _notice);
        }

        private void BuildUi()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            var canvasGo = new GameObject("InteractionPrompt_Canvas");
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var go = new GameObject("Prompt");
            go.transform.SetParent(canvas.transform, false);

            _label = go.AddComponent<Text>();
            _label.font = font;
            _label.fontSize = 30;
            _label.color = Color.white;
            _label.alignment = TextAnchor.LowerCenter;
            _label.horizontalOverflow = HorizontalWrapMode.Overflow;
            _label.verticalOverflow = VerticalWrapMode.Overflow;
            _label.raycastTarget = false;
            _label.supportRichText = false;

            RectTransform rt = _label.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(900f, 160f);
            rt.anchoredPosition = new Vector2(0f, 180f);

            _label.text = string.Empty;
        }
    }
}
