// UI 전부 (HUD, 미니맵, 말풍선, 타이틀/인트로/엘리베이터/게임오버/클리어 화면).
// 코드로 만들어지므로 씬에 아무것도 없어도 된다. 글꼴은 Resources/Fonts/Main.ttf가 있으면 그걸 쓰고,
// 없으면 컴퓨터에 설치된 한글 글꼴(맑은 고딕 등)을 쓴다.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Specimen07
{
    public static class Fonts
    {
        static Font main, bold;
        // 굵은 글씨는 가짜 굵게(FontStyle.Bold) 대신 진짜 Bold 글꼴 파일을 쓴다 → 뭉개지지 않음
        public static Font Bold
        {
            get
            {
                if (bold == null) { bold = Resources.Load<Font>("Fonts/Bold"); if (bold == null) bold = Main; }
                return bold;
            }
        }
        // 갈무리11은 12px 격자로 그린 픽셀 글꼴 → 12의 배수 크기에서만 픽셀이 고르게 찍힌다 (18 이상은 24, 30 이상은 36 …)
        public static int Px(int size) { return Mathf.Max(12, Mathf.RoundToInt(size / 12f) * 12); }
        public static Font Main
        {
            get
            {
                if (main == null)
                {
                    main = Resources.Load<Font>("Fonts/Main");
                    if (main == null) main = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "AppleGothic", "Noto Sans CJK KR", "Noto Sans KR", "NanumGothic", "Arial" }, 32);
                }
                return main;
            }
        }
    }

    public partial class Hud : MonoBehaviour
    {
        static readonly Color BG = Data.Hex("#0c1115"), PANEL = Data.Hex("#141b21"), FG = Data.Hex("#dde6e3"), MUTED = Data.Hex("#8a9a99"),
                              FLESH = Data.Hex("#a47be6"), HAZARD = Data.Hex("#f3b04a"), ALARM = Data.Hex("#ff5148"), EXIT = Data.Hex("#7fe0b0");

        Game game; Camera cam;
        RectTransform canvasRt;
        // HUD
        GameObject hudRoot;
        Image formIcon; Text formName;
        RectTransform formCard, timerBox; Image timerFill, timerBg; Text timerLabel, timerNum, countdown; float heartT;
        readonly List<Image> cardBoxes = new List<Image>(); readonly List<Text> cardTexts = new List<Text>();
        GameObject pillSeen, pillOdd, pillVent;
        Text floorTag, objective, alarmText, meta, clockText; GameObject alarmBox;
        RawImage mini; Texture2D miniTex; Color32[] miniBase, miniPx; int miniTick;
        Image hintBg; Text hint;
        GameObject alertBox; Text alertText, alertSub; float alertT = -1;
        GameObject pillDark, pillCd; Text pillCdText;
        RectTransform miniLabels; readonly List<KeyValuePair<Zone, Text>> miniZoneLabels = new List<KeyValuePair<Zone, Text>>();
        Text toast; float toastT = -1; Text bannerTitle, bannerSub; float bannerT = -1;
        Image fadeImg, flashImg; float fadeT = -1, flashT = -1;
        Image dangerVig, timerVig;
        readonly List<Image> bubbleBgs = new List<Image>(); readonly List<Text> bubbleTexts = new List<Text>(); readonly List<Text> marks = new List<Text>();
        RectTransform bubbleLayer;
        // 오버레이
        GameObject ovHowTo, ovLift, ovOver, ovClear;
        RectTransform liftList;
        Text overHead, overReason, overTip;
        Text stTime, stDeaths, stAlarms;
        string lastObj = "", lastHint = null, lastForm = null, lastCards = null;

        void Awake()
        {
            game = GetComponent<Game>();
            cam = Camera.main;
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
            }
            var cgo = new GameObject("UI");
            var canvas = cgo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10; canvas.pixelPerfect = true;   // 글자 또렷하게
            var scaler = cgo.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();
            canvasRt = cgo.GetComponent<RectTransform>();
            BuildHud();
            BuildOverlays();
        }

        // 물건으로 변신했을 때 '현재 형태' 아이콘: 먹은 그 모형의 그림 그대로 (책상·서류함·화분·선반 칸 그림), 없으면 직업별 기본 그림
        static readonly Dictionary<string, string> ObjIconFallback = new Dictionary<string, string> {
            { "cabinet", "tile_shelf" }, { "bigplant", "tile_shelf_2" }, { "shelf", "tile_shelf_3" }, { "desk", "tile_table" } };
        static string ObjIconKey(Specimen07.Player p)
        {
            if (!string.IsNullOrEmpty(p.look) && p.look[0] == '@' && (p.srcKind == 2 || p.srcKind == 3))
            {
                int bar = p.look.IndexOf('|'); string k = bar > 1 ? p.look.Substring(1, bar - 1) : p.look.Substring(1);
                if (Art.Has(k)) return k;
            }
            string fb;
            if (ObjIconFallback.TryGetValue(p.form, out fb) && Art.Has(fb)) return fb;
            return "obj_" + p.form;   // 의자·쓰레기통·카트·화분·정수기·상자는 Art.cs 가 그려 준다
        }

        /* ================= 만들기 도우미 ================= */
        static RectTransform R(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }
        static RectTransform Stretch(Transform parent, string name) { var rt = R(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); return rt; }
        static Image Img(RectTransform rt, Color c, string sprite = "ui_panel")
        {
            var im = rt.gameObject.AddComponent<Image>(); im.sprite = Art.Get(sprite); im.color = c; im.raycastTarget = false; return im;
        }
        static Text Txt(Transform parent, string name, string text, int size, Color c, TextAnchor align = TextAnchor.UpperLeft, bool bold = false)
        {
            var rt = R(parent, name, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(400, size * 1.6f));
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Fonts.Main; t.text = text; t.fontSize = Fonts.Px(size); t.color = c; t.alignment = align; t.supportRichText = true; t.raycastTarget = false;
            if (bold) { t.font = Fonts.Bold; t.fontStyle = Fonts.Bold == Fonts.Main ? FontStyle.Bold : FontStyle.Normal; }
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
        static void Shadow(Graphic g) { var s = g.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, 0.6f); s.effectDistance = new Vector2(0, -2); }
        // ★ 모든 버튼 모양: 알약 모양 금속 테두리 버튼 (Art/UI/frame_button, Tools/make_ui_frames.py). 그림 1픽셀 = 화면 3px
        public const float BTN_PX = 3f;
        public const int BTN_FONT = 24;
        static readonly ColorBlock BTN_COLORS = new ColorBlock
        {
            normalColor = new Color(0.86f, 0.86f, 0.9f, 1), highlightedColor = Color.white, selectedColor = Color.white,   // 선택(키보드) = 마우스 올림과 같게
            pressedColor = new Color(0.68f, 0.66f, 0.74f, 1), disabledColor = new Color(0.55f, 0.55f, 0.6f, 0.6f), colorMultiplier = 1, fadeDuration = 0.08f
        };
        // ★ 모든 창(판넬) 바탕: 튜토리얼 카드와 같은 보라 판넬 (Art/UI/frame_panel, Tiled). 그림 1픽셀 = 화면 4px
        public const float PANEL_PX = 4f;
        public static void SkinPanel(Image im)
        {
            var spr = Art.TryLoad("UI/frame_panel");
            if (im == null || spr == null) return;
            im.sprite = spr; im.type = Image.Type.Tiled; im.color = Color.white;
            im.pixelsPerUnitMultiplier = 100f / Art.PPU / PANEL_PX;
        }

        public static void SkinButton(Button b, Image im, Text label)
        {
            var spr = Art.TryLoad("UI/frame_button");
            if (im != null && spr != null)
            {
                im.sprite = spr; im.type = Image.Type.Sliced; im.color = Color.white;
                im.pixelsPerUnitMultiplier = 100f / Art.PPU / BTN_PX;
            }
            if (b != null) { b.transition = Selectable.Transition.ColorTint; b.colors = BTN_COLORS; }
            if (label != null)
            {
                label.color = Data.Hex("#ece6f7"); label.alignment = TextAnchor.MiddleCenter;
                label.font = Fonts.Main; label.fontStyle = FontStyle.Normal; label.fontSize = BTN_FONT;   // 버튼 글씨: 보통 굵기, 24
            }
        }

        static Button Btn(Transform parent, string label, Color bg, Color fg, UnityEngine.Events.UnityAction onClick, float w = 360, float h = 64)
        {
            var rt = R(parent, "Btn_" + label, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(w, h));
            var im = Img(rt, bg); im.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = im; b.onClick.AddListener(UiSound.Click); b.onClick.AddListener(onClick);
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav; // 키보드 Space/Enter가 게임 조작과 겹치지 않게
            var cb = b.colors; cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1); cb.disabledColor = new Color(1, 1, 1, 0.45f); b.colors = cb;
            var t = Txt(rt, "Label", label, 28, fg, TextAnchor.MiddleCenter, true);
            var trt = t.rectTransform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.sizeDelta = Vector2.zero; trt.anchoredPosition = Vector2.zero;
            SkinButton(b, im, t);
            if (bg == FLESH) t.color = Data.Hex("#d9c4ff");   // 강조 버튼은 글자만 보라 쪽으로
            var le = rt.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = w; le.preferredHeight = h;
            return b;
        }
        static VerticalLayoutGroup VStack(RectTransform rt, float spacing, int pad = 0)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>(); v.spacing = spacing; v.padding = new RectOffset(pad, pad, pad, pad);
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false; v.childAlignment = TextAnchor.UpperLeft;
            return v;
        }
        static HorizontalLayoutGroup HStack(RectTransform rt, float spacing)
        {
            var hz = rt.gameObject.AddComponent<HorizontalLayoutGroup>(); hz.spacing = spacing;
            hz.childControlWidth = true; hz.childControlHeight = true; hz.childForceExpandWidth = false; hz.childForceExpandHeight = false; hz.childAlignment = TextAnchor.MiddleLeft;
            return hz;
        }
        static RectTransform Row(Transform parent, string name, float spacing) { var rt = R(parent, name, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(100, 40)); HStack(rt, spacing); return rt; }
        static void Fixed(Component c, float w, float h) { var le = c.gameObject.GetComponent<LayoutElement>(); if (le == null) le = c.gameObject.AddComponent<LayoutElement>(); if (w > 0) le.preferredWidth = w; if (h > 0) le.preferredHeight = h; }

        /* ================= HUD ================= */
        // ★ HUD 배치 (1920x1080 기준). 위치를 바꾸려면 여기 숫자만 고치면 된다.
        //   왼쪽 아래: 현재 형태 카드 + 변신 해제까지 남은 시간 / 오른쪽 위: 설정 / 오른쪽 아래: 현재 층 + 목표 / 왼쪽 위: 지도
        void BuildHud()
        {
            hudRoot = Stretch(canvasRt, "HUD").gameObject;
            var hr = hudRoot.transform;
            Color panel = new Color(10 / 255f, 12 / 255f, 34 / 255f, 0.86f);

            dangerVig = Img(Stretch(hr, "DangerVignette"), new Color(1, 40 / 255f, 40 / 255f, 0), "ui_vignette");
            timerVig = Img(Stretch(hr, "TimerVignette"), new Color(0.64f, 0.48f, 0.9f, 0), "ui_vignette");
            bubbleLayer = Stretch(hr, "Bubbles");

            // ── 왼쪽 아래: 현재 형태 카드
            formCard = R(hr, "FormCard", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(60, 104), new Vector2(230, 190));
            var cardImg = Img(formCard, panel, "ui_round"); cardImg.type = Image.Type.Sliced;
            var lab = Txt(formCard, "Label", "현재 형태", 22, MUTED, TextAnchor.UpperCenter, true);
            lab.rectTransform.anchorMin = new Vector2(0, 1); lab.rectTransform.anchorMax = new Vector2(1, 1); lab.rectTransform.pivot = new Vector2(0.5f, 1);
            lab.rectTransform.anchoredPosition = new Vector2(0, -14); lab.rectTransform.sizeDelta = new Vector2(0, 30);
            formIcon = Img(R(formCard, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(120, 90)), Color.white, "player_blob");
            formIcon.preserveAspect = true;
            formName = Txt(formCard, "Name", "본모습", 26, FG, TextAnchor.LowerCenter, true);
            formName.rectTransform.anchorMin = Vector2.zero; formName.rectTransform.anchorMax = new Vector2(1, 0); formName.rectTransform.pivot = new Vector2(0.5f, 0);
            formName.rectTransform.anchoredPosition = new Vector2(0, 12); formName.rectTransform.sizeDelta = new Vector2(0, 36);

            // ── 왼쪽 아래: 변신 해제까지 남은 시간 (카드 바로 아래, 크게)
            timerBox = R(hr, "Timer", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(60, 34), new Vector2(330, 62));
            timerBg = Img(timerBox, panel, "ui_round"); timerBg.type = Image.Type.Sliced;
            var fillRt = R(timerBox, "Fill", Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero, new Vector2(-12, -12));
            timerFill = Img(fillRt, FLESH, "ui_panel"); timerFill.type = Image.Type.Filled; timerFill.fillMethod = Image.FillMethod.Horizontal; timerFill.fillOrigin = 0;
            timerLabel = Txt(timerBox, "Label", "변신 해제까지", 20, Color.white, TextAnchor.MiddleLeft, true); Shadow(timerLabel);
            timerLabel.rectTransform.anchorMin = Vector2.zero; timerLabel.rectTransform.anchorMax = Vector2.one; timerLabel.rectTransform.sizeDelta = new Vector2(-36, 0);
            timerNum = Txt(timerBox, "Num", "", 36, Color.white, TextAnchor.MiddleRight, true); Shadow(timerNum);
            timerNum.rectTransform.anchorMin = Vector2.zero; timerNum.rectTransform.anchorMax = Vector2.one; timerNum.rectTransform.sizeDelta = new Vector2(-30, 0);

            // ── 카드 위: 출입 카드 / 오른쪽: 상태 표시
            // 출입 카드: 6장을 한 줄로 (가진 카드는 카드 색으로 밝게, 없는 카드는 어둡게)
            const float CW = 62, CH = 46, CG = 7;
            var cards = R(hr, "Cards", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(60, 306), new Vector2(6 * CW + 5 * CG, CH + 26));
            var cardsLab = Txt(cards, "Label", "출입 카드", 17, MUTED, TextAnchor.UpperLeft, true);
            cardsLab.rectTransform.anchorMin = new Vector2(0, 1); cardsLab.rectTransform.anchorMax = new Vector2(1, 1); cardsLab.rectTransform.pivot = new Vector2(0, 1);
            cardsLab.rectTransform.anchoredPosition = Vector2.zero; cardsLab.rectTransform.sizeDelta = new Vector2(0, 22);
            for (int i = 0; i < Data.CardOrder.Length; i++)
            {
                var c = Data.CardOrder[i];
                var box = R(cards, "Card_" + c, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(i * (CW + CG), 0), new Vector2(CW, CH));
                var im = Img(box, panel, "ui_card"); im.type = Image.Type.Sliced;      // 모서리만 살짝 둥근 사각형
                var t = Txt(box, "T", Data.Cards[c].name, 19, MUTED, TextAnchor.MiddleCenter, true);
                t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one; t.rectTransform.sizeDelta = Vector2.zero;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                cardBoxes.Add(im); cardTexts.Add(t);
            }
            var pills = R(hr, "Pills", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(304, 110), new Vector2(200, 120));
            var pv = VStack(pills, 8); pv.childForceExpandWidth = false; pv.childAlignment = TextAnchor.LowerLeft;
            pillSeen = Pill(pills, "시야 안", HAZARD); pillOdd = Pill(pills, "어색한 위치", ALARM); pillVent = Pill(pills, "환풍구 안", Data.Hex("#b9a6ff"));
            pillDark = Pill(pills, "어둠 속에 숨음", Data.Hex("#8fa2ff"));
            pillCd = Pill(pills, "소화 중 3", Data.Hex("#ffb38a")); pillCdText = pillCd.GetComponentInChildren<Text>();

            // ── 왼쪽 위(지도 아래): 체력·스태미너 바
            var bars = R(hr, "Bars", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(BAR_LABEL_W + BAR_W, 76));
            hpFill = Bar(bars, "HP", "체력", 0, "bar_hp");
            stFill = Bar(bars, "Stamina", "스태미너", -40, "bar_stamina");
            hurt = Img(Stretch(canvasRt, "Hurt"), new Color(0.85f, 0.1f, 0.18f, 0)); hurt.sprite = null;

            // ── 왼쪽 위: 지도 (본 곳만)
            var mrt = R(hr, "Minimap", new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-26, -26), new Vector2(MINI_W, MINI_H));   // 오른쪽 위
            mini = mrt.gameObject.AddComponent<RawImage>(); mini.raycastTarget = false;
            miniLabels = Stretch(mrt, "Labels");   // 방 이름 (본 방만)

            // ── 지도 오른쪽 아래: 걸린 시간 (지도를 끄면 그 자리 위로 올라간다)
            clockText = Txt(hr, "Clock", "0:00", 28, Data.Hex("#e6e0f2"), TextAnchor.UpperRight, true);
            clockText.rectTransform.anchorMin = clockText.rectTransform.anchorMax = clockText.rectTransform.pivot = new Vector2(1, 1);
            clockText.rectTransform.sizeDelta = new Vector2(300, 40);
            clockText.raycastTarget = false;

            // ── 오른쪽 위: 기록 (설정은 Esc)
            meta = Txt(hr, "Meta", "", 24, Data.Hex("#c9c3d8"), TextAnchor.UpperRight); meta.gameObject.SetActive(false);   // 기록 문구는 안 띄움
            meta.rectTransform.anchorMin = meta.rectTransform.anchorMax = meta.rectTransform.pivot = new Vector2(1, 1); meta.rectTransform.anchoredPosition = new Vector2(-30, -28); meta.rectTransform.sizeDelta = new Vector2(700, 34);

            // ── 위 가운데: 경보
            alarmBox = R(hr, "Alarm", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(440, 50)).gameObject;
            Img((RectTransform)alarmBox.transform, ALARM, "ui_round").type = Image.Type.Sliced;
            alarmText = Txt(alarmBox.transform, "T", "", 26, Color.white, TextAnchor.MiddleCenter, true);
            alarmText.rectTransform.anchorMin = Vector2.zero; alarmText.rectTransform.anchorMax = Vector2.one; alarmText.rectTransform.sizeDelta = Vector2.zero;

            // ── 위 가운데: 군인 출동 같은 큰 경고 띠
            alertBox = R(hr, "Alert", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(0, 118)).gameObject;
            Img((RectTransform)alertBox.transform, new Color(0.62f, 0.07f, 0.1f, 0.86f));
            alertText = Txt(alertBox.transform, "T", "", 54, Color.white, TextAnchor.MiddleCenter, true); Shadow(alertText);
            alertText.rectTransform.anchorMin = new Vector2(0, 0.38f); alertText.rectTransform.anchorMax = Vector2.one; alertText.rectTransform.sizeDelta = Vector2.zero;
            alertSub = Txt(alertBox.transform, "S", "", 24, Data.Hex("#ffd9d0"), TextAnchor.MiddleCenter);
            alertSub.rectTransform.anchorMin = Vector2.zero; alertSub.rectTransform.anchorMax = new Vector2(1, 0.4f); alertSub.rectTransform.sizeDelta = Vector2.zero;
            alertBox.SetActive(false);

            // ── 오른쪽 아래: 현재 층 + 목표 (글 길이에 맞춰 늘어나는 상자)
            floorTag = AutoBox(hr, "Floor", new Vector2(-30, 100), 30, panel);
            objective = AutoBox(hr, "Objective", new Vector2(-30, 34), 21, panel);

            // ── 아래 가운데: 안내
            // 자막처럼: 크고 굵게, 반투명 띠 위에
            var hrt = R(hr, "Hint", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 118), new Vector2(900, 80));
            hintBg = Img(hrt, new Color(6 / 255f, 7 / 255f, 22 / 255f, 0.62f), "ui_round"); hintBg.type = Image.Type.Sliced;
            hint = Txt(hrt, "T", "", 34, FG, TextAnchor.MiddleCenter, true); Shadow(hint);
            var ho = hint.gameObject.AddComponent<Outline>(); ho.effectColor = new Color(0.02f, 0.02f, 0.08f, 0.9f); ho.effectDistance = new Vector2(2, -2);   // 바탕 없이도 잘 읽히게
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); hint.rectTransform.pivot = new Vector2(0.5f, 0.5f); hint.rectTransform.anchoredPosition = Vector2.zero;

            // ── 화면 가운데: 변신 풀리기 직전 카운트다운
            countdown = Txt(hr, "Countdown", "", 220, new Color(1, 0.35f, 0.42f, 0), TextAnchor.MiddleCenter, true); Shadow(countdown);
            Center(countdown.rectTransform, new Vector2(0.5f, 0.56f), new Vector2(600, 300));

            toast = Txt(canvasRt, "Toast", "", 46, FG, TextAnchor.MiddleCenter, true); Shadow(toast);
            Center(toast.rectTransform, new Vector2(0.5f, 0.8f), new Vector2(1600, 80)); toast.gameObject.SetActive(false);
            bannerTitle = Txt(canvasRt, "BannerTitle", "", 120, Color.white, TextAnchor.MiddleCenter, true); Shadow(bannerTitle);
            Center(bannerTitle.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(1800, 160)); bannerTitle.gameObject.SetActive(false);
            bannerSub = Txt(canvasRt, "BannerSub", "", 32, HAZARD, TextAnchor.MiddleCenter); Shadow(bannerSub);
            Center(bannerSub.rectTransform, new Vector2(0.5f, 0.52f), new Vector2(1600, 60)); bannerSub.gameObject.SetActive(false);
            fadeImg = Img(Stretch(canvasRt, "Fade"), new Color(0, 0, 0, 0)); fadeImg.gameObject.SetActive(false);

            hudRoot.SetActive(false);
        }

        // 오른쪽 아래에 붙는, 글 길이에 맞춰 늘어나는 상자
        Text AutoBox(Transform parent, string name, Vector2 pos, int size, Color bg)
        {
            var rt = R(parent, name, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), pos, new Vector2(200, 56));
            var im = Img(rt, bg, "ui_round"); im.type = Image.Type.Sliced;
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>(); h.padding = new RectOffset(22, 22, 12, 12);
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false; h.childAlignment = TextAnchor.MiddleRight;
            var fit = rt.gameObject.AddComponent<ContentSizeFitter>(); fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var t = Txt(rt, "T", "", size, FG, TextAnchor.MiddleRight, size >= 28);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }
        static void Center(RectTransform rt, Vector2 anchor, Vector2 size) { rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero; rt.sizeDelta = size; }
        GameObject Pill(Transform parent, string text, Color c)
        {
            var rt = R(parent, "Pill_" + text, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(130, 32));
            Img(rt, new Color(BG.r, BG.g, BG.b, 0.9f));
            var t = Txt(rt, "T", text, 18, c, TextAnchor.MiddleCenter, true);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one; t.rectTransform.sizeDelta = Vector2.zero;
            Fixed(rt, t.preferredWidth + 24, 32);
            rt.gameObject.SetActive(false);
            return rt.gameObject;
        }

        /* ================= 오버레이 ================= */
        RectTransform Overlay(string name, out RectTransform card, float width = 1000)
        {
            var ov = Stretch(canvasRt, name);
            var bg = Img(ov, new Color(7 / 255f, 10 / 255f, 12 / 255f, 0.86f)); bg.raycastTarget = true;
            card = R(ov, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 600));
            VStack(card, 22);
            var fit = card.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ov.gameObject.SetActive(false);
            return ov;
        }
        Text Tag(Transform parent, string text)
        {
            var t = Txt(parent, "Tag", text, 18, Data.Hex("#e9dcc0"), TextAnchor.UpperLeft, true);
            return t;
        }

        void BuildOverlays()
        {
            RectTransform card;
            // 게임 방법 (메인 화면 → 설정 → 게임 방법)
            ovHowTo = Overlay("HowTo", out card, 1100).gameObject; ovHowTo.AddComponent<KeyNav>();   // 키보드로 버튼 고르기 (KeyNav.cs)
            Tag(card, "SPECIMEN 07   모방성 유기체   처분 예정 09:00");
            Txt(card, "Title", "표본 <color=#a47be6>07</color>", 150, FG, TextAnchor.UpperLeft, true);
            Txt(card, "Lede", "먹은 것의 모습이 되고, 그 사람의 출입 카드도 내 것이 된다. 지하 격리동에서 깨어나 층을 오르내리며 잠긴 문과 함정을 풀고, 4층 소장실에서 연구소장을 먹은 뒤 옥상 헬기로 빠져나가자.", 26, FG);
            var rules = Row(card, "Rules", 24); rules.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true; rules.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            Rule(rules, "본모습", "B1~1F에서는 누구 눈에 띄어도 끝. 2F부터는 경보가 울리고 경비원과 군인이 달려온다.", FLESH);
            Rule(rules, "물건", "보는 앞에서는 꼼짝 말 것. 제자리가 아니면 의심받는다. 카트만 천천히 굴러갈 수 있다.", HAZARD);
            Rule(rules, "사람", "먹으면 그 사람의 카드를 얻는다. 보는 앞에서도 걷고, 문을 연다. 단, 있으면 안 되는 구역이 있다.", Data.Hex("#8fb4d6"));
            CharTable(card);
            Txt(card, "Keys", "<b>WASD / 방향키</b> 이동     <b>Shift</b> 달리기     <b>E / Space</b> 먹기, 열기, 조작     <b>Q</b> 뱉기     <b>M</b> 지도     <b>R</b> 층 도착 시점부터", 20, MUTED);
            var row = Row(card, "Buttons", 12);
            Btn(row, "닫기", PANEL, FG, () => ovHowTo.SetActive(false), 220, 64);

            // 인트로 = 스토리 컷씬 (HudStory.cs)
            BuildStory();

            // 엘리베이터
            ovLift = Overlay("Lift", out card, 560).gameObject; ovLift.AddComponent<KeyNav>();
            Tag(card, "엘리베이터   층 선택");
            liftList = R(card, "List", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(560, 400));
            VStack(liftList, 8);
            Txt(card, "Skip", "1~5 층 선택   Esc 닫기", 18, MUTED);

            // 게임 오버
            ovOver = Overlay("Over", out card, 1000).gameObject; ovOver.AddComponent<KeyNav>();
            overHead = Txt(card, "Head", "발각", 150, ALARM, TextAnchor.UpperLeft, true);
            overReason = Txt(card, "Reason", "", 34, FG);
            overTip = Txt(card, "Tip", "", 22, MUTED);
            row = Row(card, "Buttons", 14);
            retryText = Btn(row, "층 도착 시점부터 (R)", FLESH, Data.Hex("#170c24"), () => game.Retry(), 440, 70).GetComponentInChildren<Text>();   // 글은 ShowOver 에서 저장된 층 이름으로
            Btn(row, "처음부터", PANEL, FG, () => game.NewRun(), 220, 70);
            Btn(row, "메인 화면", PANEL, FG, () => game.GoToMenu(), 220, 70);

            // 클리어
            ovClear = Overlay("Clear", out card, 1000).gameObject; ovClear.AddComponent<KeyNav>();
            Txt(card, "Head", "탈출 성공", 96, EXIT, TextAnchor.UpperLeft, true);
            var stats = Row(card, "Stats", 60);
            stTime = Stat(stats, "걸린 시간"); stDeaths = Stat(stats, "재시도"); stAlarms = Stat(stats, "경보");
            BuildRecords(card);   // 아이디 적고 기록 등록 + 최고 기록 TOP 10 (HudRecords.cs)
            row = Row(card, "Buttons", 12);
            Btn(row, "처음부터 다시", FLESH, Data.Hex("#170c24"), () => game.NewRun(), 300, 70);
            Btn(row, "메인 화면", PANEL, FG, () => game.GoToMenu(), 220, 70);

            BuildMenu(); // 메인 화면 (HudMenu.cs)

            flashImg = Img(Stretch(canvasRt, "Flash"), new Color(1, 1, 1, 0)); flashImg.gameObject.SetActive(false);
        }
        void Rule(Transform parent, string head, string body, Color c)
        {
            var col = R(parent, "Rule_" + head, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(300, 160));
            VStack(col, 6);
            var line = R(col, "Line", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(300, 3)); Img(line, c); Fixed(line, -1, 3);
            Txt(col, "H", head, 26, FG, TextAnchor.UpperLeft, true);
            Txt(col, "B", body, 19, MUTED);
            Fixed(col, 320, -1);
        }
        void CharTable(Transform parent)
        {
            var tb = R(parent, "Chars", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1000, 200)); VStack(tb, 2);
            string[] heads = { "인물", "시야", "모양", "속도", "움직이는 빈도", "카드" };
            float[] widths = { 200, 100, 120, 100, 200, 120 };
            var hr = Row(tb, "Head", 0);
            for (int i = 0; i < heads.Length; i++) { var t = Txt(hr, "H", heads[i], 17, MUTED, TextAnchor.MiddleLeft, true); Fixed(t, widths[i], 30); }
            foreach (var id in Data.CharOrder)
            {
                var c = Data.Chars[id]; var r = Row(tb, id, 0);
                string card = c.access[c.access.Length - 1];
                string[] cells = { c.name, c.view + "칸", Data.ShapeLabel(c.shape), c.speed.ToString(), c.freq, "<color=#" + ColorUtility.ToHtmlStringRGB(Data.Cards[card].color) + ">■ " + Data.Cards[card].name + "</color>" };
                for (int i = 0; i < cells.Length; i++) { var t = Txt(r, "C", cells[i], 18, i == 0 ? FG : Data.Hex("#b9c6c3"), TextAnchor.MiddleLeft, i == 0); Fixed(t, widths[i], 28); }
            }
        }
        Text Stat(Transform parent, string label)
        {
            var col = R(parent, "Stat_" + label, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(200, 100)); VStack(col, 0); Fixed(col, 200, 100);
            Txt(col, "L", label, 18, MUTED);
            return Txt(col, "V", "0", 48, FG, TextAnchor.UpperLeft, true);
        }

        /* ================= 화면 전환 ================= */
        public void HideAllOverlays() { CloseWebName(); HideMenu(); HidePause(); HideTutorial(); HideDialogue(); ovHowTo.SetActive(false); if (ovStory != null) ovStory.SetActive(false); ovLift.SetActive(false); ovOver.SetActive(false); ovClear.SetActive(false); }
        public void SetHudVisible(bool on) { hudRoot.SetActive(on); }   // 엔딩 대화 동안 체력바·지도 숨김
        public void ShowTitle() { HideAllOverlays(); ShowMenu(); hudRoot.SetActive(false); }
        public void ShowHowTo() { ovHowTo.SetActive(true); ovHowTo.transform.SetAsLastSibling(); }

        public void OnBeginPlay()
        {
            HideAllOverlays();
            hudRoot.SetActive(true);
            mini.gameObject.SetActive(game.showMini);
            lastHint = null; lastForm = null; lastCards = null; lastObj = "";
            Refresh(true);
        }
        public void SetMiniVisible(bool v) { mini.gameObject.SetActive(v); }

        // 체력·스태미너 바: 이름 + 얇은 픽셀 바 (채운 칸 길이로 값 표시)
        RectTransform hpFill, stFill; Image hurt; float hurtA;
        const float BAR_W = 460, BAR_LABEL_W = 132;   // 바 길이, 왼쪽 이름 칸 너비
        // 바: 왼쪽에 이름, 빈 칸(slider_track) 안쪽 테두리 안에 색 칸(bar_hp / bar_stamina)을 채운다
        RectTransform Bar(RectTransform parent, string name, string label, float y, string fillSpr)
        {
            float px = PixelSlider.PX, mul = 100f / Art.PPU / px, h = 7 * px;
            var lt = Txt(parent, name + "Label", label, 24, FG, TextAnchor.MiddleLeft);
            var lrt = lt.rectTransform; lrt.anchorMin = lrt.anchorMax = new Vector2(0, 1); lrt.pivot = new Vector2(0, 1);
            lrt.anchoredPosition = new Vector2(0, y); lrt.sizeDelta = new Vector2(BAR_LABEL_W, h); Shadow(lt); lt.raycastTarget = false;
            var track = R(parent, name, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(BAR_LABEL_W, y), new Vector2(BAR_W, h));
            var ti = Img(track, Color.white); ti.sprite = Art.TryLoad("UI/slider_track"); ti.type = Image.Type.Sliced; ti.pixelsPerUnitMultiplier = mul;
            var area = R(track, "Area", Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            area.offsetMin = new Vector2(2 * px, 2 * px); area.offsetMax = new Vector2(-2 * px, -2 * px);   // 테두리(2픽셀) 안쪽
            var fill = R(area, "Fill", Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var fi = Img(fill, Color.white); fi.sprite = Art.TryLoad("UI/" + fillSpr); fi.type = Image.Type.Sliced; fi.pixelsPerUnitMultiplier = mul;
            return fill;
        }
        public void Hurt() { hurtA = 0.45f; }
        void UpdateBars(float dt)
        {
            if (hpFill == null || game == null || game.S == null) return;
            var p = game.S.player;
            SetFill(hpFill, p.hp / Cfg.hpMax); SetFill(stFill, p.stamina / Cfg.staminaMax);
            stFill.GetComponent<Image>().color = p.winded ? new Color(0.6f, 0.6f, 0.65f) : Color.white;   // 지쳐서 못 뛸 때 회색
            bool healing = p.hp < Cfg.hpMax && p.hurtT > Cfg.hpRegenDelay;   // 회복 중엔 체력 바가 은은하게 깜빡
            hpFill.GetComponent<Image>().color = healing ? Color.Lerp(Color.white, new Color(1f, 0.8f, 0.85f), 0.5f + 0.5f * Mathf.Sin(Time.time * 4)) : Color.white;
            hurtA = Mathf.Max(0, hurtA - dt * 1.2f);
            float low = p.hp < Cfg.hpMax * 0.35f ? 0.08f + 0.05f * Mathf.Sin(Time.time * 6) : 0;   // 체력이 낮으면 화면이 붉게 숨쉰다
            hurt.color = new Color(hurt.color.r, hurt.color.g, hurt.color.b, Mathf.Max(hurtA, low));
        }
        static void SetFill(RectTransform f, float v)
        {
            v = Mathf.Clamp01(v);
            f.gameObject.SetActive(v > 0.01f);
            f.anchorMax = new Vector2(v, 1);
        }

        public void OnFloorChanged()
        {
            var G = game.G;
            floorTag.text = "<color=#b48cf0>" + G.id + "</color>  " + G.name;
            BuildMini();
        }

        public void ShowLift()
        {
            foreach (Transform c in liftList) Destroy(c.gameObject);
            var S = game.S;
            foreach (var e in Data.LiftFloors)
            {
                string fid = e[0], req = e[1];
                bool here = fid == S.floorId, ok = game.HasCard(req);
                string small = here ? "현재 층" : ok ? "" : Data.Cards[req].name + " 카드 필요";
                var b = Btn(liftList, fid, here ? Data.Hex("#1d2a26") : PANEL, FG, () => game.ChooseLift(fid), 640, 72);
                var t = b.GetComponentInChildren<Text>();
                // 버튼 둥근 끝(양쪽 8px×3)을 피해서 안쪽에 맞춤: 왼쪽 층 이름, 오른쪽 작은 안내
                t.alignment = TextAnchor.MiddleLeft; t.fontSize = 24;
                t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
                t.rectTransform.offsetMin = new Vector2(40, 0); t.rectTransform.offsetMax = new Vector2(-40, 0);
                t.text = "<color=#b48cf0>" + fid + "</color>  " + FloorGeo.All[fid].name;
                if (small != "")
                {
                    var st = Txt(b.transform, "Small", small, 24, Data.Hex("#9a96ab"), TextAnchor.MiddleRight);
                    st.rectTransform.anchorMin = Vector2.zero; st.rectTransform.anchorMax = Vector2.one;
                    st.rectTransform.offsetMin = new Vector2(40, 0); st.rectTransform.offsetMax = new Vector2(-40, 0);
                    st.raycastTarget = false;
                }
                b.interactable = !here && ok;
            }
            ovLift.SetActive(true);
            ovLift.GetComponent<KeyNav>().Refresh();   // 버튼을 새로 만들었으니 다시 묶기
        }
        public void HideLift() { ovLift.SetActive(false); }

        public void ShowOver()
        {
            var S = game.S; string head;
            overHead.text = Data.Heads.TryGetValue(S.deathKind, out head) ? head : "발각";
            overReason.text = S.deathReason;
            overTip.text = "";   // 공략 문구는 안 띄움
            if (retryText != null) retryText.text = FloorWord(game.CheckpointFloor) + " 도착 시점부터 (R)";   // 예: 2층 도착 시점부터
            ovOver.SetActive(true);
            hint.transform.parent.gameObject.SetActive(false);
        }
        Text retryText;
        // 층 이름을 말로: B1 → 지하 1층, 2F → 2층
        static string FloorWord(string fid)
        {
            if (string.IsNullOrEmpty(fid)) return "층";
            if (fid.StartsWith("B")) return "지하 " + fid.Substring(1) + "층";
            if (fid.EndsWith("F")) return fid.Substring(0, fid.Length - 1) + "층";
            return fid;
        }
        public void ShowClear()
        {
            var S = game.S;
            stTime.text = Data.FmtTime(S.elapsed); stDeaths.text = game.deaths + "회"; stAlarms.text = S.alarms + "회";
            ovClear.SetActive(true);
            OpenRecords();
            hint.transform.parent.gameObject.SetActive(false);
        }

        /* ================= 연출 ================= */
        public void Toast(string text) { toast.text = text; toastT = 0; toast.gameObject.SetActive(true); }
        public void Banner(string fid, string sub)
        {
            bannerTitle.text = "<color=#a47be6>" + fid + "</color> " + FloorGeo.All[fid].name; bannerSub.text = sub; bannerT = 0;
            bannerTitle.gameObject.SetActive(true); bannerSub.gameObject.SetActive(true);
        }
        public void Alert(string title, string sub) { alertText.text = title; alertSub.text = sub; alertT = 0; alertBox.SetActive(true); }
        public void Fade() { fadeT = 0; fadeImg.gameObject.SetActive(true); }
        public void Flash() { flashT = 0; flashImg.gameObject.SetActive(true); }

        void Update()
        {
            float dt = Time.deltaTime;
            UpdateTutorial(dt);
            UpdateBars(dt);
            if (toastT >= 0)
            {
                toastT += dt; float a = toastT < 0.22f ? toastT / 0.22f : toastT > 1.44f ? 1 - (toastT - 1.44f) / 0.36f : 1;
                toast.color = new Color(FG.r, FG.g, FG.b, Mathf.Clamp01(a));
                toast.rectTransform.anchoredPosition = new Vector2(0, toastT < 0.22f ? -8 * (1 - toastT / 0.22f) : 0);
                if (toastT > 1.8f) { toastT = -1; toast.gameObject.SetActive(false); }
            }
            if (bannerT >= 0)
            {
                bannerT += dt; float a = bannerT < 0.3f ? bannerT / 0.3f : bannerT > 2.25f ? 1 - (bannerT - 2.25f) / 0.75f : 1;
                bannerTitle.color = new Color(1, 1, 1, Mathf.Clamp01(a)); bannerSub.color = new Color(HAZARD.r, HAZARD.g, HAZARD.b, Mathf.Clamp01(a));
                if (bannerT > 3f) { bannerT = -1; bannerTitle.gameObject.SetActive(false); bannerSub.gameObject.SetActive(false); }
            }
            if (alertT >= 0)
            {
                alertT += dt;
                float a = alertT < 0.15f ? alertT / 0.15f : alertT > 3.2f ? 1 - (alertT - 3.2f) / 0.6f : 1;
                var cg = alertBox.GetComponent<CanvasGroup>(); if (cg == null) cg = alertBox.AddComponent<CanvasGroup>();
                cg.alpha = Mathf.Clamp01(a) * (alertT < 1.2f && Mathf.Repeat(alertT, 0.3f) < 0.12f ? 0.55f : 1f);   // 처음엔 깜빡깜빡
                if (alertT > 3.8f) { alertT = -1; alertBox.SetActive(false); }
            }
            if (fadeT >= 0) { fadeT += dt; fadeImg.color = new Color(0, 0, 0, Mathf.Clamp01(1 - fadeT / 0.7f)); if (fadeT > 0.7f) { fadeT = -1; fadeImg.gameObject.SetActive(false); } }
            if (flashT >= 0) { flashT += dt; flashImg.color = new Color(1, 1, 1, Mathf.Clamp01(0.85f * (1 - flashT / 0.5f))); if (flashT > 0.5f) { flashT = -1; flashImg.gameObject.SetActive(false); } }
        }

        /* ================= 매 프레임 갱신 ================= */
        public void Refresh(bool force)
        {
            var S = game.S;
            if (S == null || !hudRoot.activeSelf) return;
            var mode = game.mode;
            if (mode != Mode.Play && mode != Mode.Dying && !force) { UpdateBubbles(); return; }
            var p = S.player; var f = Data.Forms[p.form];

            string kindNow = f.type == FormType.Human ? ViewKit.PlayerKind(p) : f.type == FormType.Object ? ObjIconKey(p) : p.form;
            if (force || lastForm != kindNow)
            {
                lastForm = kindNow;
                formName.text = f.name;
                timerBox.gameObject.SetActive(f.type != FormType.Body);
                bool stand = f.type == FormType.Human && Art.Has("stand_" + kindNow + "_front");
                formIcon.sprite = Art.Get(f.type == FormType.Body ? "player_blob" : stand ? "stand_" + kindNow + "_front" : f.type == FormType.Human ? "char_" + p.form : kindNow);
                formIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, f.type == FormType.Human && !stand ? -90 : 0);
                formIcon.preserveAspect = true;
                if (f.type == FormType.Body) { var fr = Art.Frames("player_idle_down"); if (fr.Count > 0) formIcon.sprite = fr[0]; }
            }
            UpdateTimer(p, f, mode);
            string ck = string.Join(",", S.cards.ToArray());
            if (force || ck != lastCards)
            {
                lastCards = ck;
                for (int i = 0; i < Data.CardOrder.Length; i++)
                {
                    var c = Data.CardOrder[i]; bool on = S.cards.Contains(c);
                    var cc = Data.Cards[c].color;
                    cardBoxes[i].color = on ? cc : new Color(BG.r, BG.g, BG.b, 0.72f);
                    cardTexts[i].color = on ? Data.Hex("#11151a") : new Color(1, 1, 1, 0.3f);
                }
            }
            string ob = game.Objective();
            if (ob != lastObj) { lastObj = ob; objective.text = "목표  " + ob.Replace("<b>", "<color=#a47be6>").Replace("</b>", "</color>"); }
            if (S.alarm != null)
            {
                alarmBox.SetActive(true);
                alarmText.text = "경보   " + (game.AnyLocked() ? "추적 중" : "수색 중") + " " + Mathf.CeilToInt(S.alarm.t);
                alarmBox.GetComponent<Image>().color = Mathf.Repeat(Time.time, 0.8f) < 0.4f ? ALARM : Data.Hex("#8f1f1a");
            }
            else alarmBox.SetActive(false);
            bool hidden = game.PlayerHidden();
            pillSeen.SetActive(mode == Mode.Play && S.anySee);
            pillOdd.SetActive(mode == Mode.Play && f.type == FormType.Object && !game.IsNatural(p));
            pillVent.SetActive(mode == Mode.Play && hidden);
            pillDark.SetActive(mode == Mode.Play && !hidden && game.PlayerInDark());
            bool cd = mode == Mode.Play && (p.eatCd > 0 || p.npcCd > 0);
            pillCd.SetActive(cd);
            if (cd) pillCdText.text = p.eatCd > 0 ? "소화 중 " + Mathf.CeilToInt(p.eatCd) : "사람 소화 중 " + Mathf.CeilToInt(p.npcCd);
            clockText.text = Data.FmtTime(S.elapsed);
            clockText.rectTransform.anchoredPosition = new Vector2(-30, mini.gameObject.activeSelf ? -26 - MINI_H - 10 : -26);
            meta.text = "재시도 " + game.deaths + "회   경보 " + S.alarms + "회   " + Data.FmtTime(S.elapsed);

            // 위험 테두리
            float danger = mode == Mode.Dying ? 1 : Mathf.Max(Mathf.Min(1, S.spot / Cfg.grace), S.Fl.npcs.Exists(n => n.alive && n.lockT > 0) ? 0.6f + 0.3f * Mathf.Sin(S.time * 10) : 0);
            dangerVig.color = new Color(1, 40 / 255f, 40 / 255f, 0.45f * danger);
            float k3 = 0;
            if (mode == Mode.Play && f.type != FormType.Body && p.timer < f.dur * 0.3f) k3 = (1 - p.timer / (f.dur * 0.3f)) * (0.6f + 0.4f * Mathf.Sin(S.time * 8));
            timerVig.color = new Color(1, 90 / 255f, 120 / 255f, 0.45f * k3);

            UpdateBubbles();
            if (game.showMini && ++miniTick % 4 == 0) DrawMini();

            if (mode != Mode.Play) return;
            bool note;
            string h = game.Hint(out note);
            string key = h + note;
            if (key != lastHint)
            {
                lastHint = key;
                var hg = hint.transform.parent.gameObject;
                hg.SetActive(!string.IsNullOrEmpty(h));
                hint.text = h;
                hint.alignment = note ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                hint.color = note ? Data.Hex("#f1e3c4") : FG;
                hintBg.color = new Color(36 / 255f, 30 / 255f, 20 / 255f, 0.9f);
                hintBg.enabled = note;   // 보통 안내는 바탕 없이 글자만 (게시물 읽을 때만 종이 바탕)
                float maxW = 1240;
                var settings = hint.GetGenerationSettings(new Vector2(maxW - 40, 0));
                float pw = Mathf.Min(maxW, hint.cachedTextGeneratorForLayout.GetPreferredWidth(h, settings) / hint.pixelsPerUnit + 64);
                settings = hint.GetGenerationSettings(new Vector2(pw - 40, 0));
                float ph = hint.cachedTextGeneratorForLayout.GetPreferredHeight(h, settings) / hint.pixelsPerUnit + 28;
                hintBg.rectTransform.sizeDelta = new Vector2(pw, ph);
                hint.rectTransform.sizeDelta = new Vector2(pw - 40, ph);   // 글자 칸 = 바탕 칸 (가운데 정렬이 어긋나지 않게)
            }
        }

        // 변신 해제까지 남은 시간: 30% 아래로 떨어지면 빨갛게 맥박 치고 흔들리며 심장 소리, 5초부터는 화면 가운데 큰 숫자
        void UpdateTimer(Player p, FormDef f, Mode mode)
        {
            bool disguised = f.type != FormType.Body && mode == Mode.Play;
            if (!disguised) { countdown.color = new Color(1, 0.35f, 0.42f, 0); timerBox.localScale = Vector3.one; return; }
            float frac = Mathf.Clamp01(p.timer / f.dur), time = Time.time;
            bool urgent = frac < 0.3f;
            timerFill.fillAmount = frac;
            timerFill.color = urgent ? Color.Lerp(ALARM, Color.white, Mathf.PingPong(time * 4, 0.35f)) : Color.Lerp(Data.Hex("#b48cf0"), FLESH, 1 - frac);
            timerNum.text = Mathf.CeilToInt(Mathf.Max(0, p.timer)) + "초";
            if (urgent)
            {
                float beat = 1 - Mathf.Clamp01(p.timer / (f.dur * 0.3f));                // 0 → 1 (점점 빨라짐)
                float pulse = 1 + 0.08f * Mathf.Abs(Mathf.Sin(time * (6 + beat * 10)));
                timerBox.localScale = Vector3.one * pulse;
                timerBox.anchoredPosition = new Vector2(60, 34) + new Vector2(Mathf.Sin(time * 47), Mathf.Cos(time * 39)) * (2 + beat * 4);
                timerNum.fontSize = beat > 0.6f ? 48 : 36;   // 픽셀 글꼴이라 12 단위로만 커진다
                heartT -= Time.deltaTime;
                if (heartT <= 0) { heartT = Mathf.Lerp(1.0f, 0.35f, beat); if (game.sfx != null) game.sfx.Play("heart"); }
            }
            else { timerBox.localScale = Vector3.one; timerBox.anchoredPosition = new Vector2(60, 34); timerNum.fontSize = 36; }
            // 5, 4, 3, 2, 1
            if (p.timer <= 5.0f && p.timer > 0)
            {
                int n = Mathf.CeilToInt(p.timer); float part = n - p.timer;               // 0 → 1 (숫자가 바뀐 뒤 흐른 시간)
                if (countdown.text != n.ToString()) { countdown.text = n.ToString(); if (game.sfx != null) game.sfx.Play("tick"); }
                countdown.color = new Color(1, 0.35f, 0.42f, 0.55f * (1 - part));
                countdown.rectTransform.localScale = Vector3.one * (1.25f - 0.25f * part);
            }
            else countdown.color = new Color(1, 0.35f, 0.42f, 0);
        }

        // 말풍선과 머리 위 ! ? 표시
        void UpdateBubbles()
        {
            var S = game.S; if (S == null) return;
            if (cam == null) cam = Camera.main;
            int bi = 0, mi = 0;
            foreach (var n in S.Fl.npcs)
            {
                if (!n.alive) continue;
                if (game.view == null || !game.view.InView(n.x, n.y, 0)) continue;
                if ((game.mode == Mode.Play || game.mode == Mode.Dying || game.mode == Mode.Pause) && !game.PlayerCanSee(n.x, n.y)) continue;   // 안 보이는 사람은 말풍선도 없음
                Vector2 bubblePos, markPos;   // 머리 위 위치 (2D/2.5D 화면이 각자 계산)
                RectTransformUtility.ScreenPointToLocalPointInRectangle(bubbleLayer, game.view.HeadScreen(n.x, n.y, 0.55f), null, out bubblePos);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(bubbleLayer, game.view.HeadScreen(n.x, n.y, 0.3f), null, out markPos);
                if (n.bubble != null)
                {
                    while (bubbleBgs.Count <= bi)
                    {
                        var rt = R(bubbleLayer, "Bubble", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0), Vector2.zero, new Vector2(200, 34));
                        bubbleBgs.Add(Img(rt, new Color(236 / 255f, 240 / 255f, 238 / 255f, 0.95f)));
                        var t = Txt(rt, "T", "", 19, Data.Hex("#1a2024"), TextAnchor.MiddleCenter, true);
                        t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one; t.rectTransform.sizeDelta = Vector2.zero; t.horizontalOverflow = HorizontalWrapMode.Overflow;
                        bubbleTexts.Add(t);
                    }
                    var bg = bubbleBgs[bi]; var tx = bubbleTexts[bi]; bi++;
                    bg.gameObject.SetActive(true);
                    if (tx.text != n.bubble.text) tx.text = n.bubble.text;
                    float w = Mathf.Min(420, tx.preferredWidth + 26);
                    bg.rectTransform.sizeDelta = new Vector2(w, 34);
                    bg.rectTransform.anchoredPosition = bubblePos;
                    float a = Mathf.Min(1, n.bubble.t * 3);
                    bg.color = new Color(236 / 255f, 240 / 255f, 238 / 255f, 0.95f * a); tx.color = new Color(26 / 255f, 32 / 255f, 36 / 255f, a);
                }
                string mark = ""; Color col = HAZARD; int size = 40;
                if (n.lockT > 0 || (S.spotNpc == n && S.spot > 0)) { mark = n.lockT > 0 ? "!" : "?"; col = n.lockT > 0 ? ALARM : HAZARD; size = 54; }
                else if (n.state == NpcState.Chase || n.state == NpcState.Inspect) mark = "?";
                else if (n.state == NpcState.Flee) { mark = "!!"; col = Data.Hex("#8fd0ff"); }   // 겁먹고 도망치는 중
                if (mark != "" && game.mode != Mode.Title && game.mode != Mode.Intro)
                {
                    while (marks.Count <= mi) { var t = Txt(bubbleLayer, "Mark", "", 40, HAZARD, TextAnchor.LowerCenter, true); Shadow(t); t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); t.rectTransform.pivot = new Vector2(0.5f, 0); t.rectTransform.sizeDelta = new Vector2(80, 70); marks.Add(t); }
                    var m = marks[mi++]; m.gameObject.SetActive(true);
                    m.text = mark; m.color = col; m.fontSize = Fonts.Px(size);
                    m.rectTransform.anchoredPosition = markPos;
                }
            }
            for (int i = bi; i < bubbleBgs.Count; i++) bubbleBgs[i].gameObject.SetActive(false);
            for (int i = mi; i < marks.Count; i++) marks[i].gameObject.SetActive(false);
        }

        /* ================= 미니맵 ================= */
        const int MS = 3;
        const float MINI_W = 380, MINI_H = 240;
        void BuildMini()
        {
            var G = game.G;
            int w = G.w * MS, h = G.h * MS;
            miniTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            miniBase = new Color32[w * h]; miniPx = new Color32[w * h];
            var bg = (Color32)Data.Hex("#07090b");
            for (int i = 0; i < miniBase.Length; i++) miniBase[i] = bg;
            var colMap = new Dictionary<char, Color32>
            {
                { '.', Data.Hex("#2c3841") }, { 'G', Data.Hex("#5f8a99") }, { 'v', Data.Hex("#4b3f6b") }, { 'E', Data.Hex("#7fe0b0") }, { '>', Data.Hex("#7fe0b0") },
                { '<', Data.Hex("#7fe0b0") }, { 'H', Data.Hex("#6b4a52") }, { 'N', Data.Hex("#9c7a52") },
            };
            var other = (Color32)Data.Hex("#1c242a");
            for (int y = 0; y < G.h; y++) for (int x = 0; x < G.w; x++)
            {
                char ch = G.grid[y, x]; if (ch == '#') continue;
                Color32 c; if (!colMap.TryGetValue(ch, out c)) c = other;
                MiniRect(miniBase, x * MS, y * MS, MS, MS, c);
            }
            miniTex.SetPixels32(miniBase); miniTex.Apply();
            mini.texture = miniTex;
            float scale = Mathf.Min(MINI_W / w, MINI_H / h);
            mini.rectTransform.sizeDelta = new Vector2(w * scale, h * scale);
            // 방 이름: 방 가운데에 작은 글씨. 그 방을 본 적이 있어야 보인다
            foreach (Transform c in miniLabels) Destroy(c.gameObject);
            miniZoneLabels.Clear();
            float px = w * scale / G.w;   // 칸 하나의 픽셀 크기
            foreach (var z in G.zones)
            {
                if (!z.label || z.kind == "hall") continue;
                var t = Txt(miniLabels, "Z", z.name, 15, new Color(1, 1, 1, 0.92f), TextAnchor.MiddleCenter, true); Shadow(t);
                t.horizontalOverflow = HorizontalWrapMode.Overflow; t.raycastTarget = false;
                var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2((z.x0 + z.x1 + 1) / 2f * px, -(z.y0 + z.y1 + 1) / 2f * px); rt.sizeDelta = new Vector2(120, 20);
                miniZoneLabels.Add(new KeyValuePair<Zone, Text>(z, t));
            }
        }
        void MiniRect(Color32[] buf, int x, int y, int w, int h, Color32 c)
        {
            int W = game.G.w * MS, H = game.G.h * MS;
            for (int yy = y; yy < y + h; yy++) for (int xx = x; xx < x + w; xx++)
                if (xx >= 0 && yy >= 0 && xx < W && yy < H) buf[(H - 1 - yy) * W + xx] = c;
        }
        // 지도: 주인공이 본 칸만 보인다 (피드백 2). 사람은 표시하지 않음.
        void DrawMini()
        {
            if (miniTex == null) return;
            var S = game.S; var G = game.G; var F = S.Fl;
            var ex = game.Explored(S.floorId);
            var dark = (Color32)Data.Hex("#07090b");
            int W = G.w * MS, H = G.h * MS;
            for (int ty = 0; ty < G.h; ty++) for (int tx = 0; tx < G.w; tx++)
            {
                bool seen = ex[ty * G.w + tx];
                for (int yy = 0; yy < MS; yy++)
                {
                    int row = (H - 1 - (ty * MS + yy)) * W;
                    for (int xx = 0; xx < MS; xx++) { int i = row + tx * MS + xx; miniPx[i] = seen ? miniBase[i] : dark; }
                }
            }
            System.Func<int, int, bool> seenAt = (x, y) => x >= 0 && y >= 0 && x < G.w && y < G.h && ex[y * G.w + x];
            for (int i = 0; i < G.def.doors.Length; i++) { var d = G.def.doors[i]; if (seenAt(d.x, d.y)) MiniRect(miniPx, d.x * MS - 1, d.y * MS - 1, MS + 2, MS + 2, F.doors[i].open ? (Color32)EXIT : (Color32)Data.Cards[d.req].color); }
            foreach (var tr in G.def.traps)
            {
                if (S.trapsOff.Contains(tr.id)) continue;
                var c = tr.kind == "gas" ? new Color32(150, 230, 90, 180) : new Color32(255, 60, 60, 190);
                foreach (var r in tr.rects) if (seenAt(r.x, r.y)) MiniRect(miniPx, r.x * MS, r.y * MS, r.w * MS, r.h * MS, c);
            }
            foreach (var c in G.def.consoles) if (seenAt(c.x, c.y)) MiniRect(miniPx, c.x * MS - 1, c.y * MS - 1, MS + 2, MS + 2, (c.heli ? S.heli != null : S.trapsOff.Contains(c.trap)) ? (Color32)EXIT : (Color32)ALARM);
            foreach (var kv in miniZoneLabels)
            {
                var z = kv.Key; bool any = false;
                for (int yy = z.y0; yy <= z.y1 && !any; yy++) for (int xx = z.x0; xx <= z.x1; xx++) if (ex[yy * G.w + xx]) { any = true; break; }
                kv.Value.gameObject.SetActive(any);
            }
            if (Mathf.Sin(S.time * 8) > -0.4f) MiniRect(miniPx, Mathf.RoundToInt(S.player.x * MS) - 2, Mathf.RoundToInt(S.player.y * MS) - 2, 5, 5, (Color32)FLESH);
            miniTex.SetPixels32(miniPx); miniTex.Apply();
        }
    }
}
