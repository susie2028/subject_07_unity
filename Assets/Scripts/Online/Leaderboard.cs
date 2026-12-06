// 최고 기록 순위표 (Unity Gaming Services · Leaderboards)
//   - 모든 플레이어가 같은 순위표를 본다 (itch.io 웹 빌드 포함)
//   - 점수 = 클리어까지 걸린 시간(초). 대시보드에서 순위표를 "오름차순(작을수록 위)", "최고 기록 유지(Keep Best)"로 만들어야 한다
//   - 플레이어는 익명 로그인 (브라우저/PC 하나 = 한 사람). 적은 아이디는 메타데이터 name 에 담아 보여 준다
// 처음 한 번 설정 (README_순위표.md 참고):
//   1) Edit > Project Settings > Services 에서 Unity Cloud 프로젝트 연결
//   2) cloud.unity.com > Leaderboards 에서 ID "subject07_clear" 순위표 만들기 (Sort: Ascending, Update: Keep Best)
// 연결이 안 되어 있으면 게임은 그대로 돌아가고 순위표 칸에 "기록 서버에 연결할 수 없어요"만 뜬다.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Leaderboards;

namespace Specimen07
{
    public static class Leaderboard
    {
        public const string ID = "subject07_clear";
        public const int NAME_MAX = 10;

        public class Row { public int rank; public string name; public double seconds; public string ending; public bool mine; }

        [Serializable] class Meta { public string name; public string ending; public int deaths; public int alarms; }

        static Task readyTask;

        static async Task EnsureReady()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        static Task Ready()
        {
            if (readyTask == null || readyTask.IsFaulted || readyTask.IsCanceled) readyTask = EnsureReady();
            return readyTask;
        }

        public static string CleanName(string s)
        {
            if (s == null) return "";
            s = s.Replace("\n", " ").Replace("\r", " ").Replace("\t", " ").Trim();
            while (s.Contains("  ")) s = s.Replace("  ", " ");
            if (s.Length > NAME_MAX) s = s.Substring(0, NAME_MAX);
            return s;
        }

        // 기록 올리기 → 끝나면 done(성공 여부, 내 순위(1부터, 모르면 0))
        public static async void Submit(string name, double seconds, string ending, int deaths, int alarms, Action<bool, int> done)
        {
            try
            {
                await Ready();
                var meta = new Meta { name = CleanName(name), ending = ending, deaths = deaths, alarms = alarms };
                var e = await LeaderboardsService.Instance.AddPlayerScoreAsync(ID, Math.Round(seconds, 2), new AddPlayerScoreOptions { Metadata = meta });
                if (done != null) done(true, e != null ? e.Rank + 1 : 0);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[순위표] 기록 올리기 실패: " + ex.Message);
                if (done != null) done(false, 0);
            }
        }

        // 위에서부터 n명 → done(목록, 실패하면 null)
        public static async void Top(int n, Action<List<Row>> done)
        {
            try
            {
                await Ready();
                var page = await LeaderboardsService.Instance.GetScoresAsync(ID, new GetScoresOptions { Limit = n, IncludeMetadata = true });
                string me = AuthenticationService.Instance.PlayerId;
                var list = new List<Row>();
                foreach (var e in page.Results)
                {
                    Meta m = null;
                    try { if (!string.IsNullOrEmpty(e.Metadata)) m = JsonUtility.FromJson<Meta>(e.Metadata); } catch { }
                    string nm = m != null && !string.IsNullOrEmpty(m.name) ? m.name : StripTag(e.PlayerName);
                    list.Add(new Row { rank = e.Rank + 1, name = nm, seconds = e.Score, ending = m != null ? m.ending : null, mine = e.PlayerId == me });
                }
                if (done != null) done(list);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[순위표] 불러오기 실패: " + ex.Message);
                if (done != null) done(null);
            }
        }

        static string StripTag(string s) { if (string.IsNullOrEmpty(s)) return "익명"; int i = s.LastIndexOf('#'); return i > 0 ? s.Substring(0, i) : s; }

        // 엔딩 이름 (순위표에 작게)
        public static string EndingLabel(string who)
        {
            switch (who)
            {
                case "director": return "소장";
                case "soldier": return "군인";
                case "guard": return "경비원";
                case "cleaner": return "청소부";
                case "senior": return "고위 연구원";
                case null: case "": return "";
                default: return who.StartsWith("researcher") ? "연구원" : "본모습";
            }
        }
    }
}
