using CityBuilder.Buildings;
using CityBuilder.Core;
using CityBuilder.Maps;
using CityBuilder.Research;
using UnityEngine;
using UnityEngine.UI;

namespace CityBuilder.UI
{
    /// <summary>
    /// A bubble over the Laboratory while something is being researched (the user, 2026-12-09: «над лабораторией
    /// должен быть баблик, чтобы видеть что исследование идёт»): the lab's picture in a disc, a ring filling with the
    /// oldest research's progress and its time left under it; a tap opens the research window. Grey and still while
    /// that research stands (fewer scientists than researches). One overlay bubble placed over the lab each frame,
    /// as CrystalMines does; sandbox only (no lab anywhere else). Card: Design/features/research-laboratory.md.
    /// </summary>
    public class LabBubble : MonoBehaviour
    {
        private const float Diameter = 92f;
        private const float AboveRoof = 0.45f;
        private const float TickSeconds = 0.25f;

        [SerializeField] private Sprite labIcon;

        private Canvas _canvas;
        private RectTransform _canvasRect;
        private RectTransform _bubble;
        private Image _disc;
        private Image _ring;
        private Image _icon;
        private Text _label;
        private BuildingInstance _lab;
        private float _height;
        private float _tick;

        private void Awake()
        {
            var go = new GameObject("LabBubbleCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = -5; // over the world, under the HUD
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _canvasRect = (RectTransform)go.transform;
            MakeBubble();
            _bubble.gameObject.SetActive(false);
        }

        private void MakeBubble()
        {
            var go = new GameObject("LabBubble", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_canvasRect, false);
            _bubble = (RectTransform)go.transform;
            _bubble.sizeDelta = new Vector2(Diameter, Diameter);
            _disc = go.GetComponent<Image>();
            _disc.sprite = NodeYieldBubble.CircleSprite();
            _disc.color = new Color(0.24f, 0.15f, 0.08f, 0.88f);
            var button = go.GetComponent<Button>();
            button.targetGraphic = _disc;
            button.onClick.AddListener(Open);

            var ring = new GameObject("Ring", typeof(RectTransform), typeof(Image));
            ring.transform.SetParent(_bubble, false);
            var ringRect = (RectTransform)ring.transform;
            ringRect.sizeDelta = new Vector2(Diameter - 8f, Diameter - 8f);
            _ring = ring.GetComponent<Image>();
            _ring.sprite = NodeYieldBubble.CircleSprite();
            _ring.type = Image.Type.Filled;
            _ring.fillMethod = Image.FillMethod.Radial360;
            _ring.fillOrigin = (int)Image.Origin360.Top;
            _ring.fillClockwise = true;
            _ring.color = new Color(0.45f, 0.85f, 0.35f, 0.9f);
            _ring.raycastTarget = false;

            var inner = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            inner.transform.SetParent(_bubble, false);
            ((RectTransform)inner.transform).sizeDelta = new Vector2(Diameter - 22f, Diameter - 22f);
            var innerImage = inner.GetComponent<Image>();
            innerImage.sprite = NodeYieldBubble.CircleSprite();
            innerImage.color = new Color(0.96f, 0.89f, 0.72f, 1f);
            innerImage.raycastTarget = false;

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(_bubble, false);
            ((RectTransform)icon.transform).sizeDelta = new Vector2(Diameter * 0.62f, Diameter * 0.62f);
            _icon = icon.GetComponent<Image>();
            _icon.sprite = labIcon;
            _icon.preserveAspect = true;
            _icon.raycastTarget = false;

            var label = new GameObject("Time", typeof(RectTransform), typeof(Text), typeof(Outline));
            label.transform.SetParent(_bubble, false);
            var labelRect = (RectTransform)label.transform;
            labelRect.sizeDelta = new Vector2(Diameter * 1.6f, 34f);
            labelRect.anchoredPosition = new Vector2(0f, -Diameter * 0.55f);
            _label = label.GetComponent<Text>();
            _label.font = UiTheme.Heavy;
            _label.fontSize = 26;
            _label.alignment = TextAnchor.MiddleCenter;
            _label.color = Color.white;
            _label.raycastTarget = false;
            label.GetComponent<Outline>().effectColor = new Color(0.2f, 0.1f, 0.03f, 1f);
        }

        private void Open()
        {
            if (_lab == null) return;
            var panel = FindAnyObjectByType<ResearchPanelController>(FindObjectsInactive.Include);
            if (panel != null) panel.Show(_lab);
        }

        private void Update()
        {
            _tick -= Time.unscaledDeltaTime;
            if (_tick > 0f) return;
            _tick = TickSeconds;
            var research = ResearchManager.Instance;
            var lab = research != null ? research.Laboratory : null;
            var topic = research != null ? research.Current : null;
            var show = lab != null && topic != null && !lab.IsBot;
            if (_bubble.gameObject.activeSelf != show) _bubble.gameObject.SetActive(show);
            if (!show) { _lab = null; return; }
            if (_lab != lab)
            {
                _lab = lab;
                _height = HarvestProgressBar.MeasuredHeightOf(lab.transform) + AboveRoof;
            }
            var total = Mathf.Max(0.1f, ResearchManager.TotalSeconds(topic));
            var left = research.RemainingSeconds(topic);
            var paused = research.IsPaused(topic);
            _ring.fillAmount = Mathf.Clamp01(1f - left / total);
            _ring.color = paused ? new Color(0.6f, 0.6f, 0.6f, 0.9f) : new Color(0.45f, 0.85f, 0.35f, 0.9f);
            var seconds = Mathf.CeilToInt(left);
            _label.text = seconds >= 3600 ? $"{seconds / 3600}:{seconds % 3600 / 60:00}:{seconds % 60:00}" : $"{seconds / 60}:{seconds % 60:00}";
        }

        private void LateUpdate()
        {
            var camera = Camera.main;
            var hidden = camera == null || ModalGate.IsBlocked || _lab == null;
            if (_canvas.enabled == hidden) _canvas.enabled = !hidden;
            if (hidden || !_bubble.gameObject.activeSelf) return;
            var screen = camera.WorldToScreenPoint(_lab.transform.position + Vector3.up * _height);
            if (screen.z <= 0f)
            {
                _bubble.localScale = Vector3.zero;
                return;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out var local);
            _bubble.anchoredPosition = local + new Vector2(0f, 5f * Mathf.Sin(Time.unscaledTime * 2.4f));
            _bubble.localScale = Vector3.one;
        }
    }
}
