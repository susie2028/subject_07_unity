// MainMenu 씬의 버튼 동작. 화면 구성(배경, 로고, 버튼 위치·그림)은 씬에서 직접 마우스로 고치면 된다.
// 버튼의 On Click에 아래 public 함수들이 연결되어 있다. (Inspector → Button → On Click)
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Specimen07
{
    // 메뉴 씬 → 게임 씬으로 넘어갈 때 무엇을 할지 전달
    public static class Launch
    {
        public enum Request { None, New, Continue }
        public static Request request = Request.None;
        public const string MenuScene = "MainMenu";
        public const string GameScene = "Main";    // 게임 씬 (2.5D)
        public static bool MenuSceneInBuild { get { return Application.CanStreamedLevelBeLoaded(MenuScene); } }
    }

    public class MainMenuController : MonoBehaviour
    {
        [Header("버튼")]
        public Button newGameButton;
        public Button continueButton;
        public Button settingsButton;
        public Button quitButton;

        [Header("창")]
        public GameObject settingsPanel;
        public GameObject confirmPanel;

        [Header("설정 값 표시")]
        public Text volumeValue;     // 효과음 %
        public Text musicValue;      // 배경음악 % (비어 있으면 실행할 때 효과음 줄을 복사해서 만듦)
        public Text fullscreenValue;
        public Text minimapValue;

        [Header("이어하기 저장이 없을 때 버튼 글자 색")]
        public Color disabledTextColor = new Color(0.07f, 0.07f, 0.07f, 0.35f);

        // 메인 메뉴 배경음악 (Resources/Sounds/bgm_main_menu, 반복). 크기 = 기본값 × 설정의 배경음악 %
        const float MUSIC_VOL = 0.32f;   // Sfx.cs 의 배경음악 기본 크기와 같게
        AudioSource music;
        float musicCur;

        void StartMusic()
        {
            var clip = Resources.Load<AudioClip>("Sounds/bgm_main_menu");
            if (clip == null) return;
            music = gameObject.AddComponent<AudioSource>();
            music.clip = clip; music.loop = true; music.playOnAwake = false; music.volume = 0;
            music.Play();
        }

        void Start()
        {
            AudioListener.volume = 1f;
            StartMusic();
            EnsureMusicRow();
            UseSlider(volumeValue, () => Settings.SfxVolume, v => { Settings.SfxVolume = v; RefreshSettings(); });
            UseSlider(musicValue, () => Settings.MusicVolume, v => { Settings.MusicVolume = v; RefreshSettings(); });
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.pixelPerfect = true;   // 글자 또렷하게
            // 이 씬의 모든 버튼에 클릭 소리
            foreach (var btn in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)) btn.onClick.AddListener(UiSound.Click);
            // 기본 글꼴(LegacyRuntime)로 된 글자는 한글이 나오는 글꼴로 바꿔 준다
            foreach (var t in GetComponentsInChildren<Text>(true))
            {
                if (t.font == null || t.font.name == "LegacyRuntime" || t.font.name == "Arial") t.font = Fonts.Main;
                if (t.fontStyle == FontStyle.Bold && Fonts.Bold != Fonts.Main) { t.font = Fonts.Bold; t.fontStyle = FontStyle.Normal; }
                t.fontSize = Fonts.Px(t.fontSize);   // 갈무리 픽셀 글꼴: 12의 배수 크기로
            }
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (confirmPanel != null) confirmPanel.SetActive(false);
            bool has = SaveFile.Exists();
            // 메인 버튼 4개: 심플한 띠 모양 (SimpleMenuButton.cs). 이어하기가 없으면 회색 글씨
            if (continueButton != null) continueButton.interactable = has;
            foreach (var b in new[] { newGameButton, continueButton, settingsButton, quitButton })
                if (b != null && b.GetComponent<SimpleMenuButton>() == null) b.gameObject.AddComponent<SimpleMenuButton>().ApplyStyle();   // 씬에 아직 안 입혀졌으면
            if (continueButton != null)
            {
                var label = continueButton.GetComponentInChildren<Text>(true);
                if (label != null && !has && continueButton.GetComponent<SimpleMenuButton>() == null) label.color = disabledTextColor;
            }
            RefreshSettings();
            SetupKeyboard();
            var bg = GameObject.Find("Background");
            if (bg != null) { BuildLabBackground(bg.transform); RefreshLab(bg.transform); }
        }

        // 메인 화면 배경: 실험실 수조 움짤 (Art/Menu/lab_N, 초당 12장 — Tools/make_menu_bg.py). Background 아래 "Lab" 으로 한 번 만든다.
        // 에디터(MainMenuStyle)가 씬을 열 때 만들어 저장하므로 씬 화면에서도 보이고, 혹시 없으면 실행할 때 만든다.
        public const string LAB = "Lab";
        static Sprite[] LabFrames()
        {
            var frames = new System.Collections.Generic.List<Sprite>();
            for (int i = 0; ; i++) { var s = Resources.Load<Sprite>("Art/Menu/lab_" + i); if (s == null) break; frames.Add(s); }
            return frames.ToArray();
        }

        // 씬에 저장된 Lab 의 그림 목록을 지금 있는 파일들로 다시 맞춘다 (그림 장수가 바뀌면 지워진 칸이 하얗게 보이던 문제). 바뀌었으면 true
        public static bool RefreshLab(Transform bg)
        {
            var lab = bg != null ? bg.Find(LAB) : null;
            var anim = lab != null ? lab.GetComponent<FrameAnim>() : null;
            if (anim == null) return false;
            var frames = LabFrames();
            if (frames.Length == 0) return false;
            bool same = anim.frames != null && anim.frames.Length == frames.Length;
            for (int i = 0; same && i < frames.Length; i++) same = anim.frames[i] == frames[i];
            if (same) return false;
            anim.frames = frames;
            var im = lab.GetComponent<Image>(); if (im != null) im.sprite = frames[0];
            return true;
        }

        public static GameObject BuildLabBackground(Transform bg)
        {
            if (bg == null || bg.Find(LAB) != null) return null;
            var frames = LabFrames();
            if (frames.Length == 0) return null;
            var go = new GameObject(LAB, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(bg, false); rt.SetSiblingIndex(0);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var im = go.AddComponent<Image>(); im.sprite = frames[0]; im.raycastTarget = false;
            var anim = go.AddComponent<FrameAnim>(); anim.frames = frames; anim.fps = 12;
            return go;
        }

        // 설정 창: 게임 안 설정(Esc)과 같은 창을 코드로 만든다 (씬에 있던 예전 설정 창은 안 씀)
        SettingsPanel unified;
        SettingsPanel Unified()
        {
            if (unified != null) return unified;
            Transform parent = settingsPanel != null ? settingsPanel.transform.parent : null;
            if (parent == null) { var cv = FindFirstObjectByType<Canvas>(); if (cv != null) parent = cv.transform; }
            if (parent == null) return null;
            unified = Hud.BuildSettingsPanel(parent, "Settings_Unified", () => Settings.Minimap, v => Settings.Minimap = v,
                row => Hud.PanelButton(row, "닫기", OnCloseSettings));
            return unified;
        }

        // 키보드로 메인 버튼 고르기 (위/아래 + Space/Enter). 이어하기가 있으면 처음엔 이어하기
        void SetupKeyboard()
        {
            var any = newGameButton != null ? newGameButton : continueButton;
            if (any != null)
            {
                var host = any.transform.parent.gameObject;
                var nav = host.GetComponent<KeyNav>();
                if (nav == null) nav = host.AddComponent<KeyNav>();
                nav.first = continueButton != null && continueButton.interactable ? continueButton : newGameButton;
                nav.Refresh();
            }
            if (confirmPanel != null && confirmPanel.GetComponent<KeyNav>() == null) confirmPanel.AddComponent<KeyNav>();
        }

        void Update()
        {
            if (music != null)
            {   // 처음엔 살짝 페이드 인, 설정에서 바꾸면 바로 따라감
                float target = MUSIC_VOL * Settings.MusicVolume;
                musicCur = Mathf.MoveTowards(musicCur, target, Time.unscaledDeltaTime * 0.6f);
                if (musicCur > target) musicCur = target;
                music.volume = musicCur;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (settingsPanel != null) settingsPanel.SetActive(false);
                if (unified != null) unified.root.SetActive(false);
                if (confirmPanel != null) confirmPanel.SetActive(false);
            }
        }

        /* ===== 메인 버튼 ===== */
        public void OnNewGame()
        {
            if (SaveFile.Exists() && confirmPanel != null) { confirmPanel.SetActive(true); confirmPanel.transform.SetAsLastSibling(); return; }
            StartNew();
        }
        public void OnConfirmNew() { StartNew(); }
        public void OnCancel() { if (confirmPanel != null) confirmPanel.SetActive(false); }

        void StartNew()
        {
            Launch.request = Launch.Request.New;
            SceneManager.LoadScene(Launch.GameScene);
        }

        public void OnContinue()
        {
            if (!SaveFile.Exists()) return;
            Launch.request = Launch.Request.Continue;
            SceneManager.LoadScene(Launch.GameScene);
        }

        public void OnSettings()
        {
            var u = Unified();
            if (u == null) return;
            if (settingsPanel != null) settingsPanel.SetActive(false);
            u.Open();
        }
        public void OnCloseSettings() { if (settingsPanel != null) settingsPanel.SetActive(false); if (unified != null) unified.root.SetActive(false); }

        public void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /* ===== 설정 ===== */
        public void OnMusicDown() { Settings.MusicVolume = Settings.Step(Settings.MusicVolume, -0.1f); RefreshSettings(); }
        public void OnMusicUp() { Settings.MusicVolume = Settings.Step(Settings.MusicVolume, 0.1f); RefreshSettings(); }

        // 예전에 만든 메인 메뉴 씬(소리 크기 한 줄)도 그대로 쓰도록: 그 줄을 '효과음'으로 바꾸고, 복사해서 '배경음악' 줄을 위에 추가
        // 음량 줄의 −/+ 버튼을 숨기고 그 자리에 끌 수 있는 바를 넣는다 (값 칸 바로 앞)
        void UseSlider(Text value, System.Func<float> get, System.Action<float> set)
        {
            if (value == null) return;
            var row = value.transform.parent;
            foreach (var b in row.GetComponentsInChildren<Button>(true)) b.gameObject.SetActive(false);
            var bar = PixelSlider.Create(row, "Bar", 230, get(), set);
            bar.transform.SetSiblingIndex(value.transform.GetSiblingIndex());
        }

        void EnsureMusicRow()
        {
            if (musicValue != null || volumeValue == null) return;
            Transform row = volumeValue.transform;
            while (row.parent != null && row.parent.GetComponent<VerticalLayoutGroup>() == null) row = row.parent;
            if (row.parent == null) return;
            var copy = Instantiate(row.gameObject, row.parent);
            copy.name = "Row_배경음악";
            copy.transform.SetSiblingIndex(row.GetSiblingIndex());
            foreach (var t in row.GetComponentsInChildren<Text>(true)) if (t.text == "소리 크기") t.text = "효과음";
            var buttons = copy.GetComponentsInChildren<Button>(true);
            foreach (var t in copy.GetComponentsInChildren<Text>(true))
                if (t.text == "소리 크기" || t.text == "효과음") t.text = "배경음악";
            // 값 칸 = 효과음 줄에서 값 칸이 있던 것과 같은 위치 (창이 꺼져 있을 때 복사해서 버튼 안 글자와 헷갈리지 않게 경로로 찾음)
            string path = "";
            for (var t = volumeValue.transform; t != row; t = t.parent) path = t.name + (path == "" ? "" : "/" + path);
            var mv = copy.transform.Find(path);
            if (mv != null) musicValue = mv.GetComponent<Text>();
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].onClick = new Button.ButtonClickedEvent();         // 복사된 연결(효과음) 지우기
                if (i == 0 && buttons.Length > 1) buttons[i].onClick.AddListener(OnMusicDown);
                else buttons[i].onClick.AddListener(OnMusicUp);
            }
        }

        public void OnVolumeDown() { ChangeVolume(-0.1f); }
        public void OnVolumeUp() { ChangeVolume(0.1f); }
        void ChangeVolume(float d)
        {
            Settings.SfxVolume = Settings.Step(Settings.SfxVolume, d);
            RefreshSettings();
        }
        public void OnToggleFullscreen() { Screen.fullScreen = !Screen.fullScreen; Invoke("RefreshSettings", 0.1f); }
        public void OnToggleMinimap() { Settings.Minimap = !Settings.Minimap; RefreshSettings(); }

        void RefreshSettings()
        {
            if (volumeValue != null) volumeValue.text = Settings.Pct(Settings.SfxVolume);
            if (musicValue != null) musicValue.text = Settings.Pct(Settings.MusicVolume);
            if (fullscreenValue != null) fullscreenValue.text = Screen.fullScreen ? "켜짐" : "꺼짐";
            if (minimapValue != null) minimapValue.text = Settings.Minimap ? "켜짐" : "꺼짐";
        }
    }
}
