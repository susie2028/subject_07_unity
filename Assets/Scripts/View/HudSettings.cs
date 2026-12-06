// 설정 창 (게임 안 Esc 설정, Main 씬 타이틀 설정, MainMenu 씬 설정이 모두 이것 하나로 같은 모양)
//   배경음악 / 효과음: 끌 수 있는 픽셀 바 + %
//   미니맵 / 튜토리얼: 누르면 켜짐 ↔ 꺼짐 이 바뀌는 버튼
//   맨 아래 버튼 줄은 부르는 쪽에서 채운다 (addButtons)
// 키보드: 위/아래로 줄 이동, 바에서 왼쪽/오른쪽으로 크기 조절, Space/Enter 누르기 (KeyNav.cs)
using UnityEngine;
using UnityEngine.UI;

namespace Specimen07
{
    public class SettingsPanel
    {
        public GameObject root;
        public Text musicValue, sfxValue;
        public PixelToggle miniToggle, tutToggle;
        public Slider musicBar, sfxBar;
        public Image miniImage;
        public System.Func<bool> getMini;

        public void Refresh()
        {
            if (musicBar != null) musicBar.SetValueWithoutNotify(Mathf.Round(Settings.MusicVolume * 10));
            if (sfxBar != null) sfxBar.SetValueWithoutNotify(Mathf.Round(Settings.SfxVolume * 10));
            if (musicValue != null) musicValue.text = Settings.Pct(Settings.MusicVolume);
            if (sfxValue != null) sfxValue.text = Settings.Pct(Settings.SfxVolume);
            if (miniToggle != null) miniToggle.Set(getMini != null && getMini(), false);
            if (tutToggle != null) tutToggle.Set(Settings.Tutorials, false);
        }

        public void Open()
        {
            Refresh();
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }
    }

    public partial class Hud
    {
        const float SET_LABEL_W = 200, SET_BAR_W = 230, SET_VALUE_W = 96;

        public static SettingsPanel BuildSettingsPanel(Transform parent, string name, System.Func<bool> getMini, System.Action<bool> setMini, System.Action<RectTransform> addButtons)
        {
            var sp = new SettingsPanel { getMini = getMini };
            sp.root = ModalPanel(parent, name, "설정", 640);
            var card = sp.root.transform.Find("Card");
            sp.musicValue = VolumeLine(card, "배경음악", () => Settings.MusicVolume, v => { Settings.MusicVolume = v; sp.Refresh(); }, out sp.musicBar);
            sp.sfxValue = VolumeLine(card, "효과음", () => Settings.SfxVolume, v => { Settings.SfxVolume = v; sp.Refresh(); }, out sp.sfxBar);

            // 미니맵: 켜기/끄기 스위치. 오른쪽 끝을 위 줄들의 % 칸 오른쪽 끝에 맞춤
            var row = Row(card, "Row_미니맵", 16);
            var l = Txt(row, "L", "미니맵", 26, FG, TextAnchor.MiddleLeft); Fixed(l, SET_LABEL_W, 56);   // 이름은 줄 가운데 높이에 (바·버튼과 같은 선)
            float rowW = SET_LABEL_W + 16 + SET_BAR_W + 16 + SET_VALUE_W;
            var pad = R(row, "Pad", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(10, 10));
            Fixed(pad, rowW - SET_LABEL_W - 16 - PixelToggle.Width - 16, 10);
            sp.miniToggle = PixelToggle.Create(row, "MiniToggle", getMini != null && getMini(), v => { if (setMini != null) setMini(v); });

            // 튜토리얼: 켜기/끄기 스위치 (미니맵과 같은 모양)
            var trow = Row(card, "Row_튜토리얼", 16);
            var tl = Txt(trow, "L", "튜토리얼", 26, FG, TextAnchor.MiddleLeft); Fixed(tl, SET_LABEL_W, 56);
            var tpad = R(trow, "Pad", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(10, 10));
            Fixed(tpad, rowW - SET_LABEL_W - 16 - PixelToggle.Width - 16, 10);
            sp.tutToggle = PixelToggle.Create(trow, "TutToggle", Settings.Tutorials, v => Settings.Tutorials = v);

            var btnRow = Row(card, "Buttons", 12);
            if (addButtons != null) addButtons(btnRow);
            sp.root.AddComponent<KeyNav>();
            sp.Refresh();
            return sp;
        }

        // 다른 씬(MainMenu)에서 창 버튼 만들 때
        public static Button PanelButton(Transform row, string label, UnityEngine.Events.UnityAction onClick, float w = 220, float h = 60) { return Btn(row, label, PANEL, FG, onClick, w, h); }

        // 음량 줄: 이름 + 끌 수 있는 바 + %
        static Text VolumeLine(Transform card, string label, System.Func<float> get, System.Action<float> set, out Slider bar)
        {
            var row = Row(card, "Row_" + label, 16);
            var l = Txt(row, "L", label, 26, FG, TextAnchor.MiddleLeft); Fixed(l, SET_LABEL_W, 56);
            bar = PixelSlider.Create(row, "Bar", SET_BAR_W, get(), set);
            Text value = Txt(row, "V", "", 26, Data.Hex("#b48cf0"), TextAnchor.MiddleRight, true); Fixed(value, SET_VALUE_W, 56);
            return value;
        }
    }
}
