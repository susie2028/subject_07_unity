// 탈출 성공 화면: 아이디 적고 기록 등록 + 최고 기록 TOP 10 (온라인 순위표, Online/Leaderboard.cs)
//   웹 빌드에서는 한글 입력이 되도록 HTML 입력칸을 그 자리에 겹쳐 띄운다 (Plugins/WebGL/NameInput.jslib)
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Specimen07
{
    // 웹 입력칸 → 게임으로 글자 전달 (jslib 의 SendMessage 가 이 오브젝트 이름으로 부른다)
    public class NameInputBridge : MonoBehaviour
    {
        public const string GO_NAME = "S07NameInput";
        public static System.Action<string> onChanged, onSubmit, onCancel, onBlur;
        public void OnWebNameChanged(string v) { if (onChanged != null) onChanged(v); }
        public void OnWebNameSubmit(string v) { if (onSubmit != null) onSubmit(v); }
        public void OnWebNameCancel(string v) { if (onCancel != null) onCancel(v); }
        public void OnWebNameBlur(string v) { if (onBlur != null) onBlur(v); }
    }

    // 웹에서 입력칸을 누르거나 Enter/Space 로 고르면 HTML 입력칸을 띄운다
    public class WebNameOpener : MonoBehaviour, IPointerClickHandler, ISubmitHandler
    {
        public System.Action open;
        public void OnPointerClick(PointerEventData e) { if (open != null) open(); }
        public void OnSubmit(BaseEventData e) { if (open != null) open(); }
    }

    public partial class Hud
    {
        const int BOARD_N = 10;
        const string NAME_PREF = "specimen07.lbname";
        InputField nameField; Button submitBtn; Text recStatus, boardTitle;
        readonly List<Text[]> boardRows = new List<Text[]>();
        bool recSubmitted, recBusy, webInputOpen;
        string lastEnding = "";

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void NameInput_Open(string go, string value, string placeholder, float x, float y, float w, float h, int maxLen);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void NameInput_Close();
#endif

        void BuildRecords(RectTransform card)
        {
            // 아이디 + 등록 버튼
            var row = Row(card, "NameRow", 14);
            var box = R(row, "Name", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(440, 64)); Fixed(box, 440, 64);
            var bg = Img(box, Data.Hex("#0e0e1e")); bg.raycastTarget = true;
            var ol = box.gameObject.AddComponent<Outline>(); ol.effectColor = FLESH; ol.effectDistance = new Vector2(3, -3);
            var txt = Txt(box, "Text", "", 26, Color.white, TextAnchor.MiddleLeft); txt.supportRichText = false;
            var ph = Txt(box, "Placeholder", "아이디 (최대 " + Leaderboard.NAME_MAX + "자)", 26, MUTED, TextAnchor.MiddleLeft);
            foreach (var t in new[] { txt, ph })
            {
                var rt = t.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
                rt.offsetMin = new Vector2(18, 0); rt.offsetMax = new Vector2(-18, 0);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            nameField = box.gameObject.AddComponent<InputField>();
            nameField.textComponent = txt; nameField.placeholder = ph; nameField.targetGraphic = bg;
            nameField.characterLimit = Leaderboard.NAME_MAX; nameField.lineType = InputField.LineType.SingleLine;
            nameField.onEndEdit.AddListener(v => { if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) SubmitRecord(); });
#if UNITY_WEBGL && !UNITY_EDITOR
            nameField.readOnly = true;   // 웹: 유니티 입력 대신 HTML 입력칸
            box.gameObject.AddComponent<WebNameOpener>().open = OpenWebName;
#endif
            submitBtn = Btn(row, "기록 등록", FLESH, Data.Hex("#170c24"), SubmitRecord, 220, 64);
            recStatus = Txt(row, "Status", "", 22, MUTED, TextAnchor.MiddleLeft); Fixed(recStatus, 300, 64);

            // 순위표
            boardTitle = Txt(card, "BoardTitle", "최고 기록 TOP " + BOARD_N, 26, HAZARD, TextAnchor.UpperLeft, true); Fixed(boardTitle, -1, 36);
            var list = R(card, "Board", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(900, 300)); VStack(list, 0);
            float[] widths = { 70, 340, 140, 200 };
            for (int i = 0; i < BOARD_N; i++)
            {
                var r = Row(list, "R" + i, 0);
                var cells = new Text[4];
                for (int c = 0; c < 4; c++)
                {
                    cells[c] = Txt(r, "C" + c, "", 22, FG, c == 2 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, c == 1 || c == 2);
                    cells[c].horizontalOverflow = HorizontalWrapMode.Overflow; cells[c].supportRichText = false;
                    Fixed(cells[c], widths[c], 30);
                }
                boardRows.Add(cells);
            }

            if (GameObject.Find(NameInputBridge.GO_NAME) == null)
            {
                var bgo = new GameObject(NameInputBridge.GO_NAME); bgo.AddComponent<NameInputBridge>(); DontDestroyOnLoad(bgo);
            }
            NameInputBridge.onChanged = v => { if (nameField != null) nameField.text = Leaderboard.CleanName(v); };
            NameInputBridge.onSubmit = v => { if (nameField != null) nameField.text = Leaderboard.CleanName(v); CloseWebName(); SubmitRecord(); };
            NameInputBridge.onCancel = v => CloseWebName();
            NameInputBridge.onBlur = v => { if (nameField != null) nameField.text = Leaderboard.CleanName(v); CloseWebName(); };
        }

        void OpenWebName()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (recSubmitted || recBusy || nameField == null) return;
            var c = new Vector3[4]; ((RectTransform)nameField.transform).GetWorldCorners(c);
            float sw = Mathf.Max(1, Screen.width), sh = Mathf.Max(1, Screen.height);
            WebGLInput.captureAllKeyboardInput = false;   // 키 입력이 HTML 입력칸으로 가게
            webInputOpen = true;
            NameInput_Open(NameInputBridge.GO_NAME, nameField.text ?? "", "아이디 (최대 " + Leaderboard.NAME_MAX + "자)",
                c[0].x / sw, c[0].y / sh, (c[2].x - c[0].x) / sw, (c[2].y - c[0].y) / sh, Leaderboard.NAME_MAX);
#endif
        }

        void CloseWebName()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!webInputOpen) return;
            webInputOpen = false;
            NameInput_Close();
            WebGLInput.captureAllKeyboardInput = true;
#endif
        }

        // 탈출 성공 화면이 열릴 때
        void OpenRecords()
        {
            recSubmitted = false; recBusy = false;
            if (nameField != null)
            {
                nameField.interactable = true;
                nameField.text = Leaderboard.CleanName(PlayerPrefs.GetString(NAME_PREF, ""));
            }
            if (submitBtn != null) submitBtn.interactable = true;
            SetRecStatus("", MUTED);
            LoadBoard();
        }

        void SetRecStatus(string s, Color c) { if (recStatus != null) { recStatus.text = s; recStatus.color = c; } }

        void SubmitRecord()
        {
            if (recSubmitted || recBusy || nameField == null) return;
            string name = Leaderboard.CleanName(nameField.text);
            if (name.Length == 0) { SetRecStatus("아이디를 적어 주세요", ALARM); return; }
            recBusy = true; SetRecStatus("등록하는 중…", MUTED);
            PlayerPrefs.SetString(NAME_PREF, name); PlayerPrefs.Save();
            var S = game.S;
            Leaderboard.Submit(name, S.elapsed, lastEnding, game.deaths, S.alarms, (ok, rank) =>
            {
                if (this == null) return;
                recBusy = false;
                if (!ok) { SetRecStatus("기록 서버에 연결할 수 없어요", ALARM); return; }
                recSubmitted = true;
                nameField.interactable = false; submitBtn.interactable = false;
                SetRecStatus(rank > 0 ? "등록 완료! 내 최고 기록 " + rank + "위" : "등록 완료!", EXIT);
                LoadBoard();
            });
        }

        void LoadBoard()
        {
            foreach (var r in boardRows) foreach (var t in r) t.text = "";
            if (boardRows.Count > 0) { boardRows[0][1].text = "불러오는 중…"; boardRows[0][1].color = MUTED; }
            Leaderboard.Top(BOARD_N, list =>
            {
                if (this == null || boardRows.Count == 0) return;
                foreach (var r in boardRows) foreach (var t in r) t.text = "";
                if (list == null) { boardRows[0][1].text = "기록 서버에 연결할 수 없어요"; boardRows[0][1].color = MUTED; return; }
                if (list.Count == 0) { boardRows[0][1].text = "아직 기록이 없어요. 첫 기록을 남겨 보세요!"; boardRows[0][1].color = MUTED; return; }
                for (int i = 0; i < boardRows.Count && i < list.Count; i++)
                {
                    var e = list[i]; var cells = boardRows[i];
                    Color c = e.mine ? FLESH : i == 0 ? HAZARD : FG;
                    cells[0].text = e.rank + "위"; cells[1].text = e.name; cells[2].text = Data.FmtTime((float)e.seconds);
                    cells[3].text = string.IsNullOrEmpty(e.ending) ? "" : "  " + Leaderboard.EndingLabel(e.ending) + " 엔딩";
                    for (int k = 0; k < 4; k++) cells[k].color = k == 3 ? (e.mine ? FLESH : MUTED) : c;
                }
            });
        }
    }
}
