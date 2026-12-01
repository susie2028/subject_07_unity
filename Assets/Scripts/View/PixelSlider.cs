// 음량 바: 얇은 픽셀 바 + 금속 손잡이 (Art/UI/slider_track, slider_fill, slider_knob — Tools/make_ui_frames.py).
// 0~10 칸(10% 단위)으로 끌거나 눌러서 바꾼다. 게임 안 설정 창과 메인 메뉴 설정 창에서 같이 쓴다.
using UnityEngine;
using UnityEngine.UI;

namespace Specimen07
{
    public static class PixelSlider
    {
        static Image Piece(Transform p, string n, string spr, Vector2 aMin, Vector2 aMax, Vector2 size, Image.Type type, float mul)
        {
            var rt = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(p, false); rt.anchorMin = aMin; rt.anchorMax = aMax; rt.sizeDelta = size; rt.anchoredPosition = Vector2.zero;
            var im = rt.gameObject.AddComponent<Image>(); im.sprite = Art.TryLoad("UI/" + spr); im.type = type; im.pixelsPerUnitMultiplier = mul;
            return im;
        }
        public const float PX = 3f;   // 그림 1픽셀 = 화면 3px (버튼과 같음)

        public static Slider Create(Transform parent, string name, float width, float value01, System.Action<float> onChange)
        {
            float mul = 100f / Art.PPU / PX;
            float barH = 7 * PX, knobW = 7 * PX, knobH = 9 * PX;
            var root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.sizeDelta = new Vector2(width, knobH);
            var le = root.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = width; le.preferredHeight = knobH; le.minWidth = width;

            // 빈 칸 (가운데 가로줄)
            var track = Piece(root, "Track", "slider_track", new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, barH), Image.Type.Sliced, mul);
            // 채운 칸
            var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(root, false); fillArea.anchorMin = new Vector2(0, 0.5f); fillArea.anchorMax = new Vector2(1, 0.5f); fillArea.sizeDelta = new Vector2(0, barH);
            var fill = Piece(fillArea, "Fill", "slider_fill", Vector2.zero, new Vector2(0, 1), Vector2.zero, Image.Type.Sliced, mul);
            fill.rectTransform.sizeDelta = new Vector2(0, 0);
            // 손잡이
            var handleArea = new GameObject("Handle Area", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(root, false); handleArea.anchorMin = Vector2.zero; handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(knobW / 2, 0); handleArea.offsetMax = new Vector2(-knobW / 2, 0);
            var knob = Piece(handleArea, "Knob", "slider_knob", new Vector2(0, 0), new Vector2(0, 1), new Vector2(knobW, 0), Image.Type.Simple, mul);

            var s = root.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform; s.handleRect = knob.rectTransform; s.targetGraphic = knob;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0; s.maxValue = 10; s.wholeNumbers = true;
            s.transition = Selectable.Transition.ColorTint;
            var cb = s.colors; cb.normalColor = new Color(0.9f, 0.9f, 0.95f); cb.highlightedColor = Color.white; cb.pressedColor = new Color(0.75f, 0.72f, 0.82f); s.colors = cb;
            s.SetValueWithoutNotify(Mathf.Round(value01 * 10));
            s.onValueChanged.AddListener(v => onChange(v / 10f));
            return s;
        }
    }
}

namespace Specimen07
{
    // 켜기/끄기 스위치 (Art/UI/toggle_track_off·on, toggle_knob — Tools/make_toggle.py). 누르면 손잡이가 반대쪽으로 미끄러지고 켜지면 보라.
    // 키보드: 골라서 Space/Enter, 또는 왼쪽 = 끄기 / 오른쪽 = 켜기
    public class PixelToggle : MonoBehaviour, UnityEngine.EventSystems.ISelectHandler, UnityEngine.EventSystems.IDeselectHandler, UnityEngine.EventSystems.IMoveHandler
    {
        public const int TRACK_W = 26, TRACK_H = 13, KNOB = 9, INSET = 2;   // 그림 픽셀
        static readonly Color NORMAL = new Color(0.88f, 0.88f, 0.94f), SELECTED = Color.white;
        RectTransform knob; Image knobImg, trackImg; Sprite onSpr, offSpr; float k; bool value, sel;
        System.Action<bool> onChange;

        public static float Width { get { return TRACK_W * PixelSlider.PX; } }

        public static PixelToggle Create(Transform parent, string name, bool on, System.Action<bool> onChange)
        {
            float px = PixelSlider.PX, mul = 100f / Art.PPU / px;
            var root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false); root.sizeDelta = new Vector2(TRACK_W * px, TRACK_H * px);
            var le = root.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = le.minWidth = TRACK_W * px; le.preferredHeight = TRACK_H * px;
            var ti = root.gameObject.AddComponent<Image>(); ti.pixelsPerUnitMultiplier = mul; ti.raycastTarget = true;
            var kn = new GameObject("Knob", typeof(RectTransform)).GetComponent<RectTransform>();
            kn.SetParent(root, false); kn.anchorMin = kn.anchorMax = new Vector2(0, 1); kn.pivot = new Vector2(0, 1); kn.sizeDelta = new Vector2(KNOB * px, KNOB * px);
            var ki = kn.gameObject.AddComponent<Image>(); ki.sprite = Art.TryLoad("UI/toggle_knob"); ki.raycastTarget = false;

            var pt = root.gameObject.AddComponent<PixelToggle>();
            pt.knob = kn; pt.knobImg = ki; pt.trackImg = ti; pt.onChange = onChange;
            pt.onSpr = Art.TryLoad("UI/toggle_track_on"); pt.offSpr = Art.TryLoad("UI/toggle_track_off");
            pt.value = on; pt.k = on ? 1 : 0; pt.Apply();
            var b = root.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.targetGraphic = ti;
            b.onClick.AddListener(UiSound.Click); b.onClick.AddListener(() => pt.Set(!pt.value, true));
            return pt;
        }

        public bool Value { get { return value; } }
        public void Set(bool on, bool notify)
        {
            if (value == on) return;
            value = on;
            if (notify && onChange != null) onChange(on);
        }

        void Apply()
        {
            float px = PixelSlider.PX, e = k * k * (3 - 2 * k);
            float x = INSET + Mathf.Round(e * (TRACK_W - KNOB - INSET * 2));   // 그림 픽셀 단위로 움직임
            knob.anchoredPosition = new Vector2(x * px, -INSET * px);
            trackImg.sprite = k >= 0.5f ? onSpr : offSpr;
            trackImg.color = knobImg.color = sel ? SELECTED : NORMAL;
        }

        void Update()
        {
            float target = value ? 1 : 0;
            if (k != target) k = Mathf.MoveTowards(k, target, Time.unscaledDeltaTime * 7f);
            Apply();
        }

        public void OnSelect(UnityEngine.EventSystems.BaseEventData e) { sel = true; }
        public void OnDeselect(UnityEngine.EventSystems.BaseEventData e) { sel = false; }
        public void OnMove(UnityEngine.EventSystems.AxisEventData e)
        {
            if (e.moveDir == UnityEngine.EventSystems.MoveDirection.Left && value) { Set(false, true); UiSound.Click(); }
            else if (e.moveDir == UnityEngine.EventSystems.MoveDirection.Right && !value) { Set(true, true); UiSound.Click(); }
        }
    }
}
