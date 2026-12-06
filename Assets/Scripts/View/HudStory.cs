// 스토리 컷씬 (새 게임 = Pages, 탈출 성공 = EndingPages): 검은 화면 + 가운데 그림(얇은 테두리) + 아래 글자가 타자 치듯 나온다.
// 그림: Assets/Resources/Art/Story/story_1.png ~ (원본은 Tools/art_src/story)
// 글은 아래 Pages 표에서 바꾸면 된다. 다 끝나면 수조 유리가 깨지면서 게임 시작 (Game.FinishIntro).
//
// 조작: 아무 키/클릭 = 글자 다 보이기 → 다음 장면, Esc = 전부 건너뛰기. 가만히 있어도 PAGE_HOLD초 뒤 넘어간다.
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Specimen07
{
    public class StoryPage
    {
        public string image, text;
    }

    public partial class Hud
    {
        // <color=#b79cf0>…</color> = 보라 강조, <size=48>…</size> = 크게
        public static readonly StoryPage[] Pages =
        {
            new StoryPage { image = "Story/story_1",
                text = "깊은 지하의 한 연구소에서\n한 고위 연구원이 새로운 생명체를 만들어 냈다." },
            new StoryPage { image = "Story/story_2",
                text = "그는 그것에게 이름 대신 번호를 붙였다.\n<color=#b79cf0><size=48>표본 07</size></color>" },
            new StoryPage { image = "Story/story_3",
                text = "표본은 아무도 모르게 지하 격리동으로 옮겨졌다.\n상자 안에 무엇이 들었는지, 묻는 사람은 없었다." },
            new StoryPage { image = "Story/story_4",
                text = "그리고 그날부터\n표본 07은 차가운 수조 안에 갇히게 되었다." },
        };

        // 엔딩: 헬기 탈출 (Art/Story/end_*.png, 원본 Tools/art_src/ending). 끝나면 걸린 시간·재시도·경보 카드
        //   who = 헬리패드에 무슨 모습으로 왔는지 (GameFinale.EndingKind)
        //   "director"  소장 모습 → 군인이 경례, 소장으로 탑승
        //   "researcher" / "cleaner" / "guard" → 군인을 먹고 군인으로 탑승, 원래 모습의 사람은 패드에 기절
        //   "soldier" → 군인 모습으로 왔을 때: 헬기 안 → 남은 군인이 서서 올려다봄
        //   그 밖(본모습·물건·고위 연구원) → 군인으로 탑승 (남겨진 사람 그림 없음)
        const string END_LAST = "\n그리고 <color=#b79cf0>표본 07</color>의 행방은 아무도 알지 못한다.";
        static readonly StoryPage EndInside = new StoryPage { image = "Story/end_inside_soldier",
            text = "이륙하고 얼마 지나지 않아\n군인의 장갑 끝이 보랏빛으로 녹아내리기 시작했다." };

        public static StoryPage[] EndingPages(string who)
        {
            switch (who)
            {
                case "director":
                    return new[]
                    {
                        new StoryPage { image = "Story/end_dir_1", text = "연구소장의 얼굴을 한 그것이 헬기에 오르자\n군인은 아무것도 묻지 않고 경례했다." },
                        new StoryPage { image = "Story/end_dir_2", text = "이륙하고 얼마 지나지 않아\n소장의 손끝이 보랏빛으로 녹아내리기 시작했다." },
                        new StoryPage { image = "Story/end_dir_3", text = "그날 밤 떠난 헬기는 끝내 돌아오지 않았다." + END_LAST },
                    };
                case "researcher":
                    return new[]
                    {
                        new StoryPage { image = "Story/end_board_researcher", text = "군인 하나가 말없이 헬기에 올랐다.\n헬리패드에는 정신을 잃은 연구원만 남았다." },
                        EndInside,
                        new StoryPage { image = "Story/end_after_researcher", text = "정신을 차린 연구원이 본 것은\n멀어지는 헬기의 불빛뿐이었다." + END_LAST },
                    };
                case "cleaner":
                    return new[]
                    {
                        new StoryPage { image = "Story/end_board_cleaner", text = "군인 하나가 말없이 헬기에 올랐다.\n헬리패드에는 정신을 잃은 청소부만 남았다." },
                        EndInside,
                        new StoryPage { image = "Story/end_after_cleaner", text = "정신을 차린 청소부가 본 것은\n멀어지는 헬기의 불빛뿐이었다." + END_LAST },
                    };
                case "guard":
                    return new[]
                    {
                        new StoryPage { image = "Story/end_board_guard", text = "군인 하나가 말없이 헬기에 올랐다.\n헬리패드에는 정신을 잃은 경비원만 남았다." },
                        EndInside,
                        new StoryPage { image = "Story/end_after_guard", text = "정신을 차린 경비원이 본 것은\n멀어지는 헬기의 불빛뿐이었다." + END_LAST },
                    };
                case "soldier":   // 군인 모습으로 와서 기다리던 군인을 먹음 → 원래 군인은 패드에 남아 헬기를 올려다본다
                    return new[]
                    {
                        EndInside,
                        new StoryPage { image = "Story/end_dir_3", text = "정신을 차린 군인이 본 것은\n멀어지는 헬기의 불빛뿐이었다." + END_LAST },
                    };
                default:
                    return new[]
                    {
                        new StoryPage { image = "Story/end_inside_soldier", text = "그날 밤, 군인 한 명을 태운 헬기가\n조용히 연구소를 떠났다." },
                        new StoryPage { image = "Story/end_dir_3", text = "그 헬기는 끝내 돌아오지 않았다." + END_LAST },
                    };
            }
        }

        // ★ 배치 (1920×1080 기준)
        const float STORY_W = 1024, STORY_H = 576;   // 그림 크기 (그림 파일과 같게 두면 1:1로 또렷)
        const float STORY_Y = 110;                   // 그림을 화면 가운데에서 얼마나 위로
        const float STORY_TEXT_GAP = 48;             // 그림 아래 ~ 글 사이
        const int STORY_FONT = 36;
        const float STORY_TYPE = 0.045f;             // 글자 하나 나오는 간격 (초)
        const float PAGE_HOLD = 4.5f;                // 글이 다 나온 뒤 저절로 넘어가기까지 (초)
        const float STORY_FADE = 0.45f;

        GameObject ovStory;
        Image storyImg, storyFrame;
        Text storyText, storyNext;
        CanvasGroup storyGroup;
        Coroutine storyCo;
        System.Action storyDone;
        public bool StoryPlaying { get { return ovStory != null && ovStory.activeSelf; } }
        bool storyKey;      // 이번 프레임에 넘기기 입력이 들어왔는지

        void BuildStory()
        {
            var ov = Stretch(canvasRt, "Story");
            var bg = Img(ov, new Color(0, 0, 0, 1)); bg.sprite = null; bg.raycastTarget = true;
            ov.gameObject.AddComponent<Button>().onClick.AddListener(() => storyKey = true);   // 클릭으로도 넘김
            var page = Stretch(ov, "Page");
            storyGroup = page.gameObject.AddComponent<CanvasGroup>();
            storyGroup.interactable = false; storyGroup.blocksRaycasts = false;

            // 얇은 밝은 테두리 (레퍼런스처럼 그림 바깥 2px)
            var fr = R(page, "Frame", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, STORY_Y), new Vector2(STORY_W + 8, STORY_H + 8));
            storyFrame = Img(fr, new Color(0.82f, 0.8f, 0.9f, 1)); storyFrame.sprite = null;
            var inner = R(fr, "Gap", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(STORY_W + 4, STORY_H + 4));
            Img(inner, new Color(0, 0, 0, 1)).sprite = null;
            var pic = R(fr, "Picture", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(STORY_W, STORY_H));
            storyImg = Img(pic, Color.white); storyImg.preserveAspect = false;

            // 글 (그림 바로 아래, 가운데 정렬)
            float textTop = STORY_Y - STORY_H / 2 - 4 - STORY_TEXT_GAP;
            storyText = Txt(page, "Text", "", STORY_FONT, Data.Hex("#ecebf4"), TextAnchor.UpperCenter);
            var trt = storyText.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f); trt.pivot = new Vector2(0.5f, 1);
            trt.anchoredPosition = new Vector2(0, textTop); trt.sizeDelta = new Vector2(STORY_W + 200, 200);
            storyText.lineSpacing = 1.25f;

            // 다음 표시 ▼ (깜빡임) + 건너뛰기 안내
            storyNext = Txt(ov, "Next", "▼", 24, new Color(0.82f, 0.8f, 0.9f, 1), TextAnchor.MiddleCenter);
            var nrt = storyNext.rectTransform; nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0); nrt.pivot = new Vector2(0.5f, 0);
            nrt.anchoredPosition = new Vector2(0, 44); nrt.sizeDelta = new Vector2(80, 40);
            var skip = Txt(ov, "Skip", "Esc 건너뛰기", 24, new Color(1, 1, 1, 0.35f), TextAnchor.LowerRight);
            var srt = skip.rectTransform; srt.anchorMin = srt.anchorMax = new Vector2(1, 0); srt.pivot = new Vector2(1, 0);
            srt.anchoredPosition = new Vector2(-48, 40); srt.sizeDelta = new Vector2(400, 40);

            ovStory = ov.gameObject;
            ovStory.SetActive(false);
        }

        public void ShowIntro()
        {
            game.sfx.Init();
            HideMenu();
            PlayStory(Pages, () => game.FinishIntro());
        }

        // 탈출 성공: 엔딩 컷씬 → 결과 카드
        public void ShowEnding(string who)
        {
            lastEnding = who ?? "";
            PlayStory(EndingPages(who), () => { HideIntro(); ShowClear(); });
        }

        void PlayStory(StoryPage[] pages, System.Action done)
        {
            if (ovStory == null) BuildStory();
            ovStory.SetActive(true); ovStory.transform.SetAsLastSibling();
            storyDone = done;
            if (storyCo != null) StopCoroutine(storyCo);
            storyCo = StartCoroutine(StoryCo(pages));
        }

        void EndStory()
        {
            if (storyCo != null) StopCoroutine(storyCo);
            storyCo = null;
            var d = storyDone; storyDone = null;
            if (d != null) d();
        }

        public void HideIntro()
        {
            if (storyCo != null) StopCoroutine(storyCo);
            storyCo = null;
            if (ovStory != null) ovStory.SetActive(false);
        }

        // Game.HandleKeys 에서 부른다 (컷씬 중 키 입력)
        public void StoryInput(bool skipAll)
        {
            if (skipAll) { EndStory(); return; }
            storyKey = true;
        }

        // 입력이 들어왔는지 확인하고 지운다
        bool TakeKey() { bool k = storyKey; storyKey = false; return k; }

        IEnumerator StoryCo(StoryPage[] Pages)
        {
            storyGroup.alpha = 0; storyNext.enabled = false;
            yield return new WaitForSecondsRealtime(0.3f);
            for (int p = 0; p < Pages.Length; p++)
            {
                var pg = Pages[p];
                var sp = Art.TryLoad(pg.image);
                storyImg.sprite = sp; storyImg.enabled = sp != null;
                storyText.text = "";
                storyNext.enabled = false;
                TakeKey();
                // 그림 서서히 나타남
                for (float t = 0; t < STORY_FADE; t += Time.unscaledDeltaTime) { storyGroup.alpha = t / STORY_FADE; yield return null; }
                storyGroup.alpha = 1;
                // 글자 타자 (리치 텍스트 태그는 한 번에 넘긴다)
                string full = pg.text;
                int shown = 0;
                float acc = 0;
                while (shown < full.Length)
                {
                    if (TakeKey()) { shown = full.Length; break; }
                    acc += Time.unscaledDeltaTime;
                    while (acc >= STORY_TYPE && shown < full.Length)
                    {
                        acc -= STORY_TYPE;
                        if (full[shown] == '<') { int e = full.IndexOf('>', shown); shown = e < 0 ? full.Length : e + 1; }
                        else
                        {
                            char ch = full[shown++];
                            if (ch != ' ' && ch != '\n' && shown % 2 == 1) game.sfx.Play("blip");
                            if (ch == '\n') acc -= 0.25f;   // 줄 바뀔 때 잠깐 쉼
                        }
                    }
                    storyText.text = Visible(full, shown);
                    yield return null;
                }
                storyText.text = full;
                // 다음으로: 키 입력 또는 PAGE_HOLD초
                storyNext.enabled = true;
                for (float t = 0; t < PAGE_HOLD; t += Time.unscaledDeltaTime)
                {
                    storyNext.color = new Color(0.82f, 0.8f, 0.9f, Mathf.PingPong(t * 1.6f, 1) * 0.8f + 0.2f);
                    if (TakeKey()) break;
                    yield return null;
                }
                storyNext.enabled = false;
                // 서서히 사라짐
                for (float t = 0; t < STORY_FADE; t += Time.unscaledDeltaTime) { storyGroup.alpha = 1 - t / STORY_FADE; yield return null; }
                storyGroup.alpha = 0;
                yield return new WaitForSecondsRealtime(0.15f);
            }
            storyCo = null;
            EndStory();
        }

        // 앞에서 n글자까지 보이게. 열린 리치 텍스트 태그는 닫아 준다 (안 그러면 태그가 글자로 보임)
        static string Visible(string full, int n)
        {
            string s = full.Substring(0, n);
            var open = new System.Collections.Generic.List<string>();
            int i = 0;
            while ((i = s.IndexOf('<', i)) >= 0)
            {
                int e = s.IndexOf('>', i); if (e < 0) break;
                string tag = s.Substring(i + 1, e - i - 1);
                if (tag.StartsWith("/")) { if (open.Count > 0) open.RemoveAt(open.Count - 1); }
                else { int eq = tag.IndexOf('='); open.Add(eq < 0 ? tag : tag.Substring(0, eq)); }
                i = e + 1;
            }
            for (int k = open.Count - 1; k >= 0; k--) s += "</" + open[k] + ">";
            return s;
        }
    }
}
