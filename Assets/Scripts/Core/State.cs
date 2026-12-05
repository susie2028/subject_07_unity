// 게임 진행 상태. 체크포인트(층 도착 시점)를 위해 모두 깊은 복사(Clone)가 된다.
using System.Collections.Generic;
using UnityEngine;

namespace Specimen07
{
    public enum NpcState { Patrol, Inspect, Chase, Flee }   // Flee: 주인공을 보고 겁먹어 도망치는 중 (연구원·청소부 등)

    public class Bubble { public string text; public float t; }
    public class Inspect { public float x, y, t; public bool staring; public string end; }
    public class Search { public float x, y, t, baseFace; public bool looking; }

    public class Npc
    {
        public string id, ch, label, pal;
        public float x, y, face, desFace;
        public RouteWp[] route;
        public int wp;
        public List<Vector2> path;
        public float wait, lookT;
        public bool alive = true;
        public NpcState state = NpcState.Patrol;
        public Bubble bubble;
        public float chatT, cool;
        public Vector2? lastInspect;
        public Inspect inspect;
        public bool seesPlayer, frozen, temp;
        public bool scripted;                  // 오프닝 연출용 인물: AI 없이 GameOpening.cs가 직접 움직임
        public float lockT, aim, repath, shoutCool, fleeT;
        public float hearT;                    // 주인공이 가까이서 소리를 낸 시간 (hearDelay를 넘으면 돌아본다)
        public float stunT, stunYaw;           // 변신이 풀려 뱉어진 뒤 기절해 누워 있는 시간 · 누운 방향(도)
        public bool Stunned { get { return stunT > 0; } }
        public Search search;

        public CharDef C { get { return Data.Chars[ch]; } }

        public static Npc Make(NpcDef d, bool temp)
        {
            return new Npc
            {
                id = d.id, ch = d.ch, label = d.label, pal = d.pal ?? d.ch,
                x = d.x, y = d.y, face = Data.Rad(d.face), desFace = Data.Rad(d.face),
                route = d.route ?? new RouteWp[0], chatT = Random.Range(4f, 10f), temp = temp,
            };
        }

        public Npc Clone()
        {
            var n = (Npc)MemberwiseClone();
            n.path = path == null ? null : new List<Vector2>(path);
            n.bubble = bubble == null ? null : new Bubble { text = bubble.text, t = bubble.t };
            n.inspect = inspect == null ? null : (Inspect)inspect.MemberwiseCloneShallow();
            n.search = search == null ? null : new Search { x = search.x, y = search.y, t = search.t, looking = search.looking };
            return n;
        }
    }

    static class InspectExt
    {
        public static Inspect MemberwiseCloneShallow(this Inspect i) { return new Inspect { x = i.x, y = i.y, t = i.t, staring = i.staring, end = i.end }; }
    }

    public class WorldObj
    {
        public string form; public float x, y, rot; public bool alive = true; public float respawnT;
        public string look;                    // 붙박이 가구를 옮겨 놓은 것: 그 칸 모양 그대로 ("@그림이름|칸글자", 없으면 form 모형)
        public WorldObj Clone() { return (WorldObj)MemberwiseClone(); }
    }

    public class DoorState { public bool open; public float temp; }
    // 먹힌 붙박이 가구 칸 (책상·선반). 시간이 지나면 다시 놓인다
    public class EatenTile { public int x, y; public char ch; public float respawnT; public EatenTile Clone() { return (EatenTile)MemberwiseClone(); } }
    public class Missing { public float t, x, y; public string label; public bool done; }

    public class FloorState
    {
        public List<Npc> npcs = new List<Npc>();
        public List<WorldObj> objects = new List<WorldObj>();
        public List<DoorState> doors = new List<DoorState>();
        public int wary;
        public List<Missing> missing = new List<Missing>();
        public List<EatenTile> tiles = new List<EatenTile>();

        public static FloorState New(FloorGeo g)
        {
            var f = new FloorState();
            foreach (var d in g.def.npcs) f.npcs.Add(Npc.Make(d, false));
            foreach (var o in g.def.objects) f.objects.Add(new WorldObj { form = o.form, x = o.x, y = o.y, rot = o.rot });
            foreach (var d in g.def.doors) f.doors.Add(new DoorState());
            return f;
        }

        public FloorState Clone()
        {
            var f = new FloorState { wary = wary };
            foreach (var n in npcs) f.npcs.Add(n.Clone());
            foreach (var o in objects) f.objects.Add(o.Clone());
            foreach (var d in doors) f.doors.Add(new DoorState { open = d.open, temp = d.temp });
            foreach (var m in missing) f.missing.Add(new Missing { t = m.t, x = m.x, y = m.y, label = m.label, done = m.done });
            foreach (var t in tiles) f.tiles.Add(t.Clone());
            return f;
        }
    }

    public class EatTarget
    {
        public bool isNpc; public Npc npc; public WorldObj obj; public string form;
        public string look;                    // 붙박이 가구: 그 칸 모양 (Game.TileLook)
        public EatenTile tile;                 // 붙박이 가구를 먹을 때 (obj 대신)
        public Vector2 land;                   // 큰 가구로 변신한 뒤 설 자리
        public bool IsTile { get { return tile != null; } }
        public float X { get { return isNpc ? npc.x : tile != null ? tile.x + 0.5f : obj.x; } }
        public float Y { get { return isNpc ? npc.y : tile != null ? tile.y + 0.5f : obj.y; } }
        public object Ref { get { return isNpc ? (object)npc : tile != null ? (object)tile : obj; } }
    }
    public class Eating { public EatTarget target; public float t; public bool seen; }   // seen: 먹는 장면을 누가 봤다

    public class Player
    {
        public float x, y; public string form = "body"; public float timer, face, speedNow, eatCd, npcCd; public Eating eating; public bool moved;
        // 지금 모습의 원래 주인 (변신이 풀리면 그 자리에 뱉어낸다). srcKind: 0 없음, 1 사람(srcId), 2 물건(srcIdx), 3 붙박이 가구(srcTx,srcTy)
        public int srcKind, srcIdx, srcTx, srcTy; public string srcFloor, srcId;
        public string pal;                     // 사람으로 변신했을 때 그 사람의 그림 종류 (노란 머리 연구원 등, srcKind 1 일 때만 씀)
        public string look;                    // 붙박이 가구로 변신했을 때 그 칸 모양 (srcKind 3 일 때만 씀)
        public float hp = Cfg.hpMax, stamina = Cfg.staminaMax, hurtT, restT; public bool sprinting, winded;   // 체력·스태미너 (Shift 달리기, 총 맞으면 체력 감소)   // eatCd: 뭐든 먹은 뒤 잠깐, npcCd: 사람을 먹은 뒤 사람만 못 먹는 시간
        public Player Clone() { var p = (Player)MemberwiseClone(); p.eating = null; return p; }
    }

    public class Heli { public float t; public bool arrived; }
    public class Alarm { public float t, lx, ly, spawnT, started; public string mark; public bool spawned; }
    public class Particle { public float x, y, vx, vy, life, max, r; public Color color; }
    public class Trail { public float x, y, t, r; }

    // 체크포인트로 저장되는 부분
    public class SaveData
    {
        public string floorId;
        public Dictionary<string, FloorState> floors = new Dictionary<string, FloorState>();
        public Player player;
        public List<string> cards = new List<string>(), trapsOff = new List<string>(), visited = new List<string>(), seenForm = new List<string>();
        public Heli heli;
        // 미니맵: 주인공이 본 적 있는 칸 (층별)
        public Dictionary<string, bool[]> explored = new Dictionary<string, bool[]>();

        public SaveData Clone()
        {
            var s = new SaveData { floorId = floorId, player = player.Clone(), heli = heli == null ? null : new Heli { t = heli.t, arrived = heli.arrived } };
            foreach (var kv in floors) s.floors[kv.Key] = kv.Value.Clone();
            s.cards = new List<string>(cards); s.trapsOff = new List<string>(trapsOff);
            s.visited = new List<string>(visited); s.seenForm = new List<string>(seenForm);
            foreach (var kv in explored) s.explored[kv.Key] = (bool[])kv.Value.Clone();
            return s;
        }
    }

    public class GameState : SaveData
    {
        public float elapsed; public int alarms;
        // 층을 옮기거나 다시 시작하면 초기화되는 값
        public float time; public Alarm alarm; public float spot; public Npc spotNpc; public bool anySee, violationNow;
        public List<Trail> trail = new List<Trail>(); public List<Particle> particles = new List<Particle>();
        public float trailT, dieT; public string deathReason = "", deathKind = "";
        public Vector2 cam; public float arriveT = Cfg.arriveGrace, sirenT, aimBeep;
        public Vector2? shotFrom;

        public FloorState Fl { get { return floors[floorId]; } }

        public void ResetTransient()
        {
            time = 0; alarm = null; spot = 0; spotNpc = null; anySee = false; violationNow = false;
            trail.Clear(); particles.Clear(); trailT = 0; dieT = 0; deathReason = ""; deathKind = "";
            cam = Vector2.zero; arriveT = Cfg.arriveGrace; sirenT = 0; aimBeep = 0; shotFrom = null;
        }

        public void Load(SaveData s)
        {
            var c = s.Clone();
            floorId = c.floorId; floors = c.floors; player = c.player; cards = c.cards; trapsOff = c.trapsOff;
            visited = c.visited; seenForm = c.seenForm; heli = c.heli; explored = c.explored;
            ResetTransient();
        }
    }
}
