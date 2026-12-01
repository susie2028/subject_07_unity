// 인게임 대화창: 아래쪽 보라 판넬(frame_panel) + 왼쪽 위 이름표(frame_tab) + 오른쪽 아래 ▼ 버튼(dlg_next)
// 말하는 사람 그림(Art/Portrait/<이름>.png)은 대화창 위에 서 있고, 안 말하는 쪽은 어둡게.
// 쓰는 법 (Game 코루틴에서):  yield return hud.Say("고위 연구원", "senior_1", -1, "대사");
//   side: -1 왼쪽, 1 오른쪽, 0 그림 없음(혼잣말)
// 넘기기: 아무 키/클릭 = 글자 다 보이기 → 다음 대사
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Specimen07
{
    public partial class Hud
    {
        // ★ 배치 (1920×1080 기준)
        const float DLG_W = 1560, DLG_H = 240;     // 대화창 크기
        const float DLG_BOTTOM = 36;               // 화면 아래에서 띄우는 거리
        const float DLG_PX = 4f;                   // 판넬·이름표 그림 1픽셀 = 화면 4px
        const float DLG_TAB_W = 380;               // 이름표 너비 (높이는 그림 16px × DLG_PX)
        const int DLG_FONT = 36, DLG_NAME_FONT = 36;
        const float DLG_TYPE = 0.035f;             // 글자 하나 나오는 간격 (초)
        const float PORTRAIT_SCALE = 2.6f;         // 인물 그림 1픽셀 = 화면 몇 px
        const float PORTRAIT_X = 370;              // 인물 그림 가운데의 화면 가장자리에서 거리
        const float PORTRAIT_BOTTOM = 70;          // 인물 그림 발끝 높이 (대화창 뒤로 다리가 살짝 가려짐)
        static readonly Color DIM = new Color(0.38f, 0.36f, 0.46f, 1);

        GameObject ovDlg;
        Image dlgPortL, dlgPortR, dlgNext;
        RectTransform dlgTab;
        Text dlgName, dlgText;
        bool dlgKey;
        public bool DialogueOpen { get { return ovDlg != null && ovDlg.activeSelf; } }

        void BuildDialogue()
        {
            var root = Stretch(canvasRt, "Dialogue");
            // 클릭으로도 넘기기 (화면 전체)
            var hit = Img(Stretch(root, "Hit"), new Color(0, 0, 0, 0)); hit.sprite = null; hit.raycastTarget = true;
            hit.gameObject.AddComponent<Button>().onClick.AddListener(() => dlgKey = true);

            // 인물 그림 (대화창보다 뒤)
            dlgPortL = Portrait(root, "PortraitL", -1);
            dlgPortR = Portrait(root, "PortraitR", 1);

            float ppuMul = 100f / Art.PPU / DLG_PX;
            var box = R(root, "Box", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, DLG_BOTTOM), new Vector2(DLG_W, DLG_H));
            var bim = Img(box, Color.white, "UI/frame_panel"); bim.type = Image.Type.Tiled; bim.pixelsPerUnitMultiplier = ppuMul;

            // 이름표: 판넬 위 테두리에 걸치게 (왼쪽)
            dlgTab = R(box, "Tab", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(40, -14), new Vector2(DLG_TAB_W, 16 * DLG_PX));
            var tim = Img(dlgTab, Color.white, "UI/frame_tab"); tim.type = Image.Type.Sliced; tim.pixelsPerUnitMultiplier = ppuMul;
            dlgName = Txt(dlgTab, "Name", "", DLG_NAME_FONT, Color.white, TextAnchor.MiddleLeft, true);
            Fill(dlgName.rectTransform, 52, 16, 0, 2); Shadow(dlgName);

            dlgText = Txt(box, "Text", "", DLG_FONT, FG, TextAnchor.UpperLeft);
            Fill(dlgText.rectTransform, 64, 130, 74, 30); dlgText.lineSpacing = 1.2f;

            var nx = R(box, "Next", new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 26), new Vector2(15 * DLG_PX, 15 * DLG_PX));
            dlgNext = Img(nx, Color.white, "UI/dlg_next");

            var skip = Txt(root, "Skip", "Esc 건너뛰기", 24, new Color(1, 1, 1, 0.4f), TextAnchor.UpperRight);
            var srt = skip.rectTransform; srt.anchorMin = srt.anchorMax = new Vector2(1, 1); srt.pivot = new Vector2(1, 1);
            srt.anchoredPosition = new Vector2(-48, -40); srt.sizeDelta = new Vector2(400, 40);

            ovDlg = root.gameObject;
            ovDlg.SetActive(false);
        }

        Image Portrait(Transform root, string name, int side)
        {
            var rt = R(root, name, new Vector2(side < 0 ? 0 : 1, 0), new Vector2(side < 0 ? 0 : 1, 0), new Vector2(0.5f, 0),
                new Vector2(side < 0 ? PORTRAIT_X : -PORTRAIT_X, PORTRAIT_BOTTOM), new Vector2(100, 100));
            var im = rt.gameObject.AddComponent<Image>(); im.raycastTarget = false; im.enabled = false;
            return im;
        }

        // 그림 파일에서 왼쪽을 보고 있는 인물 (대화창 오른쪽에 서는 쪽으로 미리 뒤집어 둠). 반대쪽에 서면 다시 뒤집는다
        static bool FacesLeft(string key) { return key.StartsWith("researcher") || key.StartsWith("soldier"); }
        const float PORTRAIT_MAX_H = 300;   // 그림이 이보다 크면(소장 그림 등) 이 높이로 줄여서 다른 인물과 비슷한 크기로

        void SetPortrait(Image im, string key, bool speaking)
        {
            if (string.IsNullOrEmpty(key)) { im.enabled = false; return; }
            var sp = Art.TryLoad("Portrait/" + key);
            if (sp == null) { im.enabled = false; return; }
            im.sprite = sp; im.enabled = true;
            float sc = PORTRAIT_SCALE * Mathf.Min(1, PORTRAIT_MAX_H / sp.rect.height);
            im.rectTransform.sizeDelta = new Vector2(sp.rect.width, sp.rect.height) * sc;
            bool leftSide = im == dlgPortL;
            im.rectTransform.localScale = new Vector3(leftSide == FacesLeft(key) ? -1 : 1, 1, 1);   // 왼쪽 인물은 오른쪽을, 오른쪽 인물은 왼쪽을 보게
            im.color = speaking ? Color.white : DIM;
            im.transform.SetSiblingIndex(speaking ? 2 : 1);   // 말하는 쪽이 앞 (대화창보다는 뒤)
        }

        // 양쪽 인물을 정해 둔다 (말하는 쪽만 밝게). key가 null이면 그쪽은 비움
        string portL, portR;
        public void SetCast(string left, string right) { portL = left; portR = right; }

        public void ShowDialogue()
        {
            if (ovDlg == null) BuildDialogue();
            ovDlg.SetActive(true); ovDlg.transform.SetAsLastSibling();
            dlgText.text = ""; dlgName.text = ""; dlgNext.enabled = false;
            dlgPortL.enabled = dlgPortR.enabled = false;
        }
        public void HideDialogue() { if (ovDlg != null) ovDlg.SetActive(false); }

        // Game.HandleKeys 에서 부른다
        public void DialogueInput() { dlgKey = true; }
        bool TakeDlgKey() { bool k = dlgKey; dlgKey = false; return k; }

        // 대사 하나: 이름표·인물 바꾸고 → 글자 타자 → 넘기기 입력까지 기다림
        // side: -1 왼쪽 인물이 말함, 1 오른쪽, 0 그림 없이 (혼잣말). expr = 이번 표정 그림 (Art/Portrait/expr)
        public IEnumerator Say(string name, string expr, int side, string text)
        {
            if (ovDlg == null || !ovDlg.activeSelf) ShowDialogue();
            if (side < 0) portL = expr; else if (side > 0) portR = expr;
            SetPortrait(dlgPortL, side == 0 ? null : portL, side < 0);
            SetPortrait(dlgPortR, side == 0 ? null : portR, side > 0);
            dlgName.text = name;
            dlgTab.sizeDelta = new Vector2(Mathf.Max(DLG_TAB_W, 110 + name.Length * DLG_NAME_FONT), dlgTab.sizeDelta.y);
            dlgNext.enabled = false;
            TakeDlgKey();
            // 말하는 인물 살짝 튀어오름
            var speaker = side < 0 ? dlgPortL : side > 0 ? dlgPortR : null;
            Vector2 basePos = speaker != null ? speaker.rectTransform.anchoredPosition : Vector2.zero;

            int shown = 0; float acc = 0, t = 0;
            while (shown < text.Length)
            {
                if (TakeDlgKey()) { shown = text.Length; break; }
                acc += Time.unscaledDeltaTime; t += Time.unscaledDeltaTime;
                while (acc >= DLG_TYPE && shown < text.Length)
                {
                    acc -= DLG_TYPE;
                    if (text[shown] == '<') { int e = text.IndexOf('>', shown); shown = e < 0 ? text.Length : e + 1; }
                    else
                    {
                        char ch = text[shown++];
                        if (ch != ' ' && ch != '\n' && ch != '.' && shown % 2 == 1) game.sfx.Play("blip");
                        if (ch == '.' || ch == '?' || ch == '!') acc -= 0.06f;   // 문장부호에서 살짝 쉼
                    }
                }
                dlgText.text = Visible(text, shown);
                if (speaker != null) speaker.rectTransform.anchoredPosition = basePos + new Vector2(0, Mathf.Max(0, Mathf.Sin(Mathf.Min(t, 0.25f) / 0.25f * Mathf.PI)) * 10);
                yield return null;
            }
            if (speaker != null) speaker.rectTransform.anchoredPosition = basePos;
            dlgText.text = text;
            dlgNext.enabled = true;
            float bt = 0;
            var nrt = dlgNext.rectTransform; var np = new Vector2(-30, 26);
            while (!TakeDlgKey())
            {
                bt += Time.unscaledDeltaTime;
                nrt.anchoredPosition = np + new Vector2(0, Mathf.Round(Mathf.Abs(Mathf.Sin(bt * 4f)) * 2) * DLG_PX * 0.5f * -1);
                yield return null;
            }
            nrt.anchoredPosition = np;
            dlgNext.enabled = false;
            game.sfx.Play("blip");
        }
    }
}
