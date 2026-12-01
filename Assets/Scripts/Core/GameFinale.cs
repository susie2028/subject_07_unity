// 엔딩 직전 (헬기가 도착한 뒤 헬리패드에 올라서면): 헬기에서 군인 하나가 걸어와 대화
//   소장 모습   → 군인이 반기며 경례. "헬기는 왜 부르셨습니까?" … 그대로 헬기에 타고 이륙
//   다른 사람   → "넌 누군데 여기 있지?" 의심 → 표본 07이 군인을 먹고 헬기로
//   물건        → "헬리패드 한가운데에 웬 상자가…?" 다가옴 → 먹힘
//   본모습      → "뭐, 뭐야 저건?!" → 먹힘
// 그다음 엔딩 컷씬 (소장으로 탔으면 Hud.EndPages, 군인을 먹고 탔으면 Hud.EndPagesSoldier)
// 대사는 아래 표에서 바꾸면 된다. 아무 키 = 다음 대사, Esc = 건너뛰기.
using System.Collections;
using UnityEngine;

namespace Specimen07
{
    public partial class Game
    {
        const string SOLDIER = "군인";
        // who: 0 = 군인, 1 = 주인공(지금 모습 이름), 2 = 표본 07 (속마음)
        struct FLine { public int who; public string text; public FLine(int w, string t) { who = w; text = t; } }

        static readonly FLine[] FinDirector =
        {
            new FLine(0, "충성! 소장님, 기다리고 있었습니다."),
            new FLine(0, "그런데 이 시간에 헬기는 왜 부르셨습니까?\n보고받은 일정이 없어서요."),
            new FLine(1, "......긴급 출장이네. 자네가 알 필요는 없어."),
            new FLine(0, "아, 알겠습니다! 실례했습니다."),
            new FLine(0, "참, 지하 격리동에서 표본 하나가 사라졌다는 무전이 있었습니다.\n보고는 받으셨습니까?"),
            new FLine(1, "......알고 있네. 이미 처리했지."),
            new FLine(0, "역시 소장님이십니다! 조심히 다녀오십시오!"),
        };
        static readonly FLine[] FinHuman =
        {
            new FLine(0, "거기 멈춰! 여긴 소장님 전용 헬리패드다."),
            new FLine(0, "거기 {0}! 왜 여기 와 있지? 출입 기록에도 없는데."),
            new FLine(1, "아, 그게...... 소장님 심부름으로......"),
            new FLine(0, "소장님한테선 아무 연락도 없었다.\n이리 와 봐. 신분증 좀 보자."),
            new FLine(2, "......귀찮게 됐네."),
        };
        static readonly FLine[] FinObject =
        {
            new FLine(0, "응? 헬리패드 한가운데에 웬 {0}......?"),
            new FLine(0, "아까는 분명 없었는데. 누가 이런 걸 여기다 뒀지?"),
            new FLine(2, "......"),
        };
        static readonly FLine[] FinBody =
        {
            new FLine(0, "뭐, 뭐야 저건?!"),
            new FLine(0, "지하에서 사라졌다던 그 표본인가......? 꼼짝 마!"),
            new FLine(2, "미안. 그 헬기, 내가 좀 써야겠어."),
        };

        Coroutine finaleCo;
        Npc finSoldier;
        public bool PlayerBoarded { get; private set; }   // 헬기에 탐 (주인공 그림 숨김)
        public float HeliLift { get; private set; }        // 0 = 패드 위, 1 = 날아감 (WorldView3D.DrawHeli)
        bool finAteSoldier;

        Vector2 PadCenter { get { var r = G.def.pad.Value; return new Vector2(r.x + r.w / 2f, r.y + r.h / 2f); } }

        void StartFinale()
        {
            mode = Mode.Finale;
            PlayerBoarded = false; HeliLift = 0; finAteSoldier = false;
            var p = S.player; p.eating = null; p.speedNow = 0; p.sprinting = false;
            if (hud != null) hud.SetHudVisible(false);
            if (finaleCo != null) StopCoroutine(finaleCo);
            finaleCo = StartCoroutine(FinaleCo());
        }

        IEnumerator FinaleCo()
        {
            var p = S.player;
            var c = PadCenter;
            // 군인: 헬기 문 앞에서 내려 주인공 쪽으로 걸어온다
            var tmp = new Npc { ch = "soldier" };
            var from = Walkable(tmp, c + new Vector2(-1.2f, 0.7f));
            finSoldier = MakeActor("fin_soldier", "soldier", from, Mathf.Atan2(p.y - from.y, p.x - from.x));
            var dir = new Vector2(from.x - p.x, from.y - p.y);
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
            dir.Normalize();
            var stand = Walkable(finSoldier, new Vector2(p.x, p.y) + dir * 1.4f);
            p.face = Mathf.Atan2(from.y - p.y, from.x - p.x);
            yield return new WaitForSeconds(0.6f);
            yield return WalkTo(finSoldier, stand, 8f);
            finSoldier.desFace = Ang(finSoldier, p.x, p.y);
            p.face = Mathf.Atan2(finSoldier.y - p.y, finSoldier.x - p.x);
            yield return new WaitForSeconds(0.3f);

            var f = Data.Forms[p.form];
            bool director = p.form == "director";
            FLine[] lines = director ? FinDirector : f.type == FormType.Human ? FinHuman : f.type == FormType.Object ? FinObject : FinBody;
            string me = f.type == FormType.Body ? ME : f.name;

            // 물건이면 군인이 더 가까이 와서 들여다본다
            if (hud != null)
            {
                hud.ShowDialogue();
                for (int i = 0; i < lines.Length; i++)
                {
                    var l = lines[i];
                    if (f.type == FormType.Object && i == lines.Length - 1)
                    {
                        hud.HideDialogue();
                        yield return WalkTo(finSoldier, Walkable(finSoldier, new Vector2(p.x, p.y) + dir * 0.8f), 3f);
                        finSoldier.desFace = Ang(finSoldier, p.x, p.y);
                        hud.ShowDialogue();
                    }
                    string name = l.who == 0 ? SOLDIER : l.who == 1 ? me : ME;
                    yield return hud.Say(name, null, 0, string.Format(l.text, f.name));
                }
                hud.HideDialogue();
            }

            if (director)
            {
                // 군인은 한 발 물러나 경례, 주인공은 헬기로
                yield return new WaitForSeconds(0.2f);
            }
            else
            {
                // 표본 07이 군인을 삼킨다 → 군인 모습으로
                yield return new WaitForSeconds(0.25f);
                Snd("gulp");
                for (float t = 0; t < 0.35f; t += Time.deltaTime)
                {
                    p.x = Mathf.Lerp(p.x, finSoldier.x, 0.12f); p.y = Mathf.Lerp(p.y, finSoldier.y, 0.12f);
                    yield return null;
                }
                for (int i = 0; i < 18; i++) SpawnParticle(finSoldier.x, finSoldier.y, i % 2 != 0 ? Data.Hex("#a47be6") : Data.Hex("#d4bdfa"), U.Rand(1.5f, 4), U.Rand(0.3f, 0.7f), U.Rand(1.5f, 3));
                RemoveFinSoldier();
                p.srcKind = 0;   // 군인은 같이 타고 간다 (뱉지 않음)
                SetForm("soldier");
                Snd("morph");
                finAteSoldier = true;
                yield return new WaitForSeconds(0.8f);
            }

            // 헬기로 걸어가서 탄다
            var door = c + new Vector2(-0.4f, 0.35f);
            float spd = 3.2f;
            while (Vector2.Distance(new Vector2(p.x, p.y), door) > 0.08f)
            {
                var v = door - new Vector2(p.x, p.y);
                float step = Mathf.Min(v.magnitude, spd * Time.deltaTime);
                p.face = Mathf.Atan2(v.y, v.x);
                p.x += v.normalized.x * step; p.y += v.normalized.y * step;
                p.speedNow = spd;
                if (finSoldier != null) finSoldier.desFace = Ang(finSoldier, p.x, p.y);
                yield return null;
            }
            p.speedNow = 0;
            PlayerBoarded = true;
            Snd("door");
            yield return new WaitForSeconds(0.6f);

            // 이륙
            for (float t = 0; t < 3.2f; t += Time.deltaTime)
            {
                HeliLift = Mathf.SmoothStep(0, 1, t / 3.2f);
                yield return null;
            }
            HeliLift = 1;
            yield return new WaitForSeconds(0.4f);
            finaleCo = null;
            EndFinale();
        }

        void RemoveFinSoldier()
        {
            if (S != null) Fl.npcs.RemoveAll(n => n.id == "fin_soldier");
            finSoldier = null;
        }

        void SkipFinale()
        {
            if (mode != Mode.Finale) return;
            if (finaleCo != null) StopCoroutine(finaleCo);
            finaleCo = null;
            if (S.player.form != "director") finAteSoldier = true;
            EndFinale();
        }

        void EndFinale()
        {
            if (hud != null) hud.HideDialogue();
            RemoveFinSoldier();
            WinGame(finAteSoldier);
        }
    }
}
