// 오프닝 (스토리 컷씬 다음, 게임 시작 전): 수조 안의 표본 07
//   1) 수조 옆에 연구원이 서 있고, 고위 연구원이 걸어 들어온다
//   2) 대화창: 폐기 처분 지시가 내려왔다는 이야기
//   3) 둘이 나가면 혼잣말 → 유리 쨍그랑 → 게임 시작
// 대사는 아래 Talk / Alone 표에서 바꾸면 된다. 아무 키 = 다음 대사, Esc = 건너뛰기.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Specimen07
{
    public partial class Game
    {
        // side: -1 = 고위 연구원 (왼쪽), 1 = 연구원 (오른쪽). expr = Art/Portrait/ 의 표정 그림
        //   senior_1 말함 / 2 손가락 모으고 음흉 / 3 크게 웃음 / 4 손가락질 / 5 시약 들고 / 6 안경 올림
        //   (연구원 그림은 왼쪽을 보게 좌우 반전해 둠. 원본: Tools/art_src/portrait)
        //   researcher_1 서류 끌어안음 / 2 손가락 들고 설명 / 3 기겁 / 4 고민 / 5 풀죽음 / 6 커피
        struct Line { public int side; public string expr, text; public Line(int s, string e, string t) { side = s; expr = e; text = t; } }
        const string SENIOR = "고위 연구원", JUNIOR = "연구원", ME = "표본 07";

        static readonly Line[] Talk =
        {
            new Line(-1, "senior_1",     "자네, 아직 퇴근 안 했나?"),
            new Line( 1, "researcher_1", "아, 박사님! 07번 관찰 일지 마무리하고 있었습니다."),
            new Line(-1, "senior_6",     "그 일지라면 이제 안 써도 되네."),
            new Line( 1, "researcher_4", "네? 형태 복제 실험은 아직 절반도 안 끝났는데요?"),
            new Line(-1, "senior_2",     "방금 위에서 지시가 내려왔어.\n07번은 오늘 자정에 <color=#ff6a6a>폐기 처분</color>일세."),
            new Line( 1, "researcher_3", "폐, 폐기요?!\n혹시 지난주 커피머신 실종 사건 때문입니까?"),
            new Line(-1, "senior_4",     "쉿! 그건 없던 일이네.\n서류에서도, 자네 기억에서도."),
            new Line( 1, "researcher_5", "......알겠습니다."),
            new Line(-1, "senior_5",     "너무 아쉬워 말게. 샘플은 충분히 떠 뒀으니\n08번은 금방 다시 만들 수 있어."),
            new Line(-1, "senior_3",     "크흐흐. 자, 가세.\n자정 전에 처리반 서류부터 올려야 하니까."),
            new Line( 1, "researcher_2", "네, 네! 바로 가겠습니다!"),
        };
        static readonly string[] Alone =
        {
            "......",
            "폐기...... 처분?",
            "자정까지 얌전히 기다려 줄 생각은 없어.",
            "여기서 나가야 해.",
        };

        // 위치: 주인공 수조 기준 (칸)
        // 대화창과 같은 쪽에 서게: 고위 연구원 = 왼쪽, 연구원 = 오른쪽
        static readonly Vector2 SENIOR_STAND = new Vector2(-1.9f, 1.5f);  // 수조 왼쪽 아래
        static readonly Vector2 JUNIOR_STAND = new Vector2(1.9f, 1.5f);   // 수조 오른쪽 아래
        static readonly Vector2 ENTRY = new Vector2(0.5f, 8f);            // 걸어 들어오고 나가는 곳 (이 근처 걸을 수 있는 칸)

        Coroutine openingCo, opWalk;
        Npc opSenior, opJunior;

        // 스토리 컷씬이 끝나면 (Game.FinishIntro)
        void StartOpening()
        {
            deaths = 0;
            tutSeen.Clear(); tutSpitT = 0;
            lastVia = "start";
            runInSession = true; pausedFromPlay = false;
            NewGame();
            mode = Mode.Opening;   // 먼저 바꿔 둬야 바닥에 깨진 수조 자국이 안 그려짐
            EnterFloorVisual();
            if (view != null) view.SetSealedTank(true);
            if (openingCo != null) StopCoroutine(openingCo);
            openingCo = StartCoroutine(OpeningCo());
        }

        Vector2 TankPos { get { var t = G.def.tank ?? G.def.Arrive("start"); return new Vector2(t.x, t.y); } }

        Npc MakeActor(string id, string ch, Vector2 at, float face)
        {
            var n = new Npc { id = id, ch = ch, label = Data.Chars[ch].name, pal = ch, x = at.x, y = at.y, face = face, desFace = face, route = new RouteWp[0], temp = true, scripted = true };
            Fl.npcs.Add(n);
            return n;
        }

        // 원하는 곳에서 가장 가까운 걸을 수 있는 칸 가운데
        Vector2 Walkable(Npc n, Vector2 want)
        {
            for (int r = 0; r <= 4; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;
                        int x = U.Floor(want.x) + dx, y = U.Floor(want.y) + dy;
                        if (x < 0 || y < 0 || x >= G.w || y >= G.h || NpcSolid(n, x, y)) continue;
                        return r == 0 ? want : new Vector2(x + 0.5f, y + 0.5f);
                    }
            return want;
        }

        IEnumerator WalkTo(Npc n, Vector2 to, float maxT)
        {
            n.path = FindPath(n, n.x, n.y, to.x, to.y) ?? new List<Vector2>();
            n.path.Add(to);
            float t = 0;
            while (n.path != null && n.path.Count > 0 && t < maxT)
            {
                MoveAlong(n, Mathf.Min(0.05f, Time.deltaTime), NpcSpeed(n));
                t += Time.deltaTime;
                yield return null;
            }
            if (n.path != null && n.path.Count > 0) { n.x = to.x; n.y = to.y; }
            n.path = null;
        }

        static float Ang(Npc from, float x, float y) { return Mathf.Atan2(y - from.y, x - from.x); }

        IEnumerator OpeningCo()
        {
            var tank = TankPos;
            // 연구원: 처음부터 수조 옆에서 커피 마시며 수조를 보고 있음
            var tmp = new Npc { ch = "researcher" };
            var jStand = Walkable(tmp, tank + JUNIOR_STAND);
            opJunior = MakeActor("op_junior", "researcher", jStand, Mathf.Atan2(tank.y - jStand.y, tank.x - jStand.x));
            opJunior.pal = "researcher_g";   // 대화창 그림처럼 갈색 머리 + 안경 (Tools/make_junior_glasses.py)
            var entry = Walkable(opJunior, tank + ENTRY);
            var sStand = Walkable(opJunior, tank + SENIOR_STAND);
            opSenior = MakeActor("op_senior", "senior", entry, -Mathf.PI / 2);

            yield return new WaitForSeconds(1.2f);
            // 고위 연구원 뚜벅뚜벅
            yield return WalkTo(opSenior, sStand, 12f);
            opSenior.desFace = Ang(opSenior, tank.x, tank.y);
            yield return new WaitForSeconds(0.6f);
            opSenior.desFace = Ang(opSenior, opJunior.x, opJunior.y);
            opJunior.desFace = Ang(opJunior, opSenior.x, opSenior.y);
            yield return new WaitForSeconds(0.3f);

            if (hud != null)
            {
                hud.ShowDialogue();
                hud.SetCast("senior_1", "researcher_6");
                foreach (var l in Talk)
                {
                    // '07번'을 말할 땐 수조 쪽을 본다
                    var who = l.side < 0 ? opSenior : opJunior;
                    who.desFace = l.text.Contains("07번") ? Ang(who, tank.x, tank.y) : Ang(who, (l.side < 0 ? opJunior : opSenior).x, (l.side < 0 ? opJunior : opSenior).y);
                    yield return hud.Say(l.side < 0 ? SENIOR : JUNIOR, l.expr, l.side, l.text);
                }
                hud.HideDialogue();
            }

            // 둘이 나간다 (고위 연구원 먼저, 연구원이 따라감)
            opWalk = StartCoroutine(WalkTo(opSenior, entry, 12f));
            yield return new WaitForSeconds(0.5f);
            opJunior.desFace = Ang(opJunior, tank.x, tank.y);   // 한 번 뒤돌아보고
            yield return new WaitForSeconds(0.6f);
            yield return WalkTo(opJunior, entry, 12f);
            yield return opWalk;
            opWalk = null;
            RemoveActors();
            yield return new WaitForSeconds(0.8f);

            // 혼잣말
            if (hud != null)
            {
                hud.ShowDialogue();
                foreach (var s in Alone) yield return hud.Say(ME, null, 0, s);
                hud.HideDialogue();
            }
            yield return new WaitForSeconds(0.25f);
            openingCo = null;
            BreakOut();
        }

        void RemoveActors()
        {
            if (S != null) Fl.npcs.RemoveAll(n => n.scripted);
            opSenior = opJunior = null;
        }

        // Esc: 오프닝 건너뛰기
        void SkipOpening()
        {
            if (mode != Mode.Opening) return;
            if (openingCo != null) StopCoroutine(openingCo);
            openingCo = null;
            if (opWalk != null) StopCoroutine(opWalk);
            opWalk = null;
            if (hud != null) hud.HideDialogue();
            BreakOut();
        }

        // 유리 쨍그랑 → 게임 시작
        void BreakOut()
        {
            RemoveActors();
            if (view != null) view.SetSealedTank(false);
            Snd("glass");
            if (hud != null) hud.Flash();
            SaveCheckpoint();
            BeginPlay();
            if (view != null) view.BuildFloor(G);   // 이제 바닥에 유리 파편(깨진 수조 자국)이 보이게
            Later(0.9f, () => { if (mode == Mode.Play && S.floorId == "B1") if (hud != null) hud.Banner("B1", G.def.sub); });
            var st = TankPos;
            for (int i = 0; i < 26; i++) SpawnParticle(st.x, st.y, i % 3 != 0 ? Data.Hex("#9fd8d6") : Data.Hex("#a47be6"), U.Rand(2, 6), U.Rand(0.5f, 1.1f), U.Rand(1.5f, 3.5f));
            Toast("쨍그랑.");
        }
    }
}
