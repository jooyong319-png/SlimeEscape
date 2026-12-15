using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SlimeEscape
{
    /// <summary>
    /// 🔴 게이트 4용 기록 장치.
    ///
    /// 브리프 §5의 통과 조건이 "평균 6분+" 같은 숫자다. 손목시계로는 판별로 못 재고,
    /// 옆에 앉아서 재면 그 자체가 검증을 오염시킨다. 그래서 게임이 스스로 적는다.
    ///
    /// 특히 하나 — **이미 진 상태에서 보낸 시간.**
    /// "진 걸 안 알려준다"고 정했으므로(2026-08-28), 그 결정이 옳았는지는
    /// 테스터가 헛되이 쓴 시간으로만 알 수 있다. 지금 판은 최대 544 상태라 게임 안에서 계산된다.
    ///
    /// 파일은 Application.persistentDataPath/playtest.csv 에 쌓인다.
    /// </summary>
    public static class SnakeLog
    {
        public const string FileName = "playtest.csv";
        public static string Path => System.IO.Path.Combine(Application.persistentDataPath, FileName);

        public sealed class Run
        {
            public string level;
            public int best;                 // 최단 걸음 (표기값)
            public float seconds;            // 이 판에 쓴 시간
            public float lostSeconds;        // 🔴 그중 이미 진 상태였던 시간
            public int moves;                // 실제로 움직인 걸음
            public int blocked;              // 벽·몸에 막혀 아무 일도 안 난 입력
            public int undo, restart;
            public bool cleared;
        }

        static readonly List<Run> _runs = new List<Run>();

        //  (10-22 루프 89) 사진 도구가 넣은 시험용 가짜 판(fake-)이 투어가 끊겨 남으면, 다음 플레이 때 진짜 기록 파일에 써질 수 있다 —
        //     Play 시작마다 지운다 (도메인 리로드가 꺼져 static 이 남는다)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void DropFakeRuns() => _runs.RemoveAll(r => r.level != null && r.level.StartsWith("fake-"));
        //  (10-20 루프 53) 웹에서 브라우저에 **이미 남긴** 판 수. _runs 를 안 비우므로 이걸 안 세면
        //     Flush 마다 앞 판까지 다시 덧붙여 10판이면 55줄이 쌓였다
#if UNITY_WEBGL && !UNITY_EDITOR
        static int _webSaved;
#endif
        public static IReadOnlyList<Run> Runs => _runs;

        public static void Add(Run r)
        {
            _runs.Add(r);
            Flush();
        }

        /// 사람이 보고 옮겨적을 수 있는 표. 🔴 WebGL은 파일을 못 쓰므로 이게 유일한 통로다.
        /// (10-22 루프 89) maxRows 를 넘으면 **최근 판만** — 앞에서부터 쓰면 칸을 넘친 최근 판이 잘렸다
        public static string Table(int maxRows = int.MaxValue)
        {
            var sb = new StringBuilder();
            sb.AppendLine("판      깸   걸린초  걸음/최단  막힘  되돌림  다시");
            //  넘치면 「생략」 줄이 한 칸을 쓰므로 판은 maxRows-1 개만
            int skip = _runs.Count > maxRows ? _runs.Count - Mathf.Max(1, maxRows - 1) : 0;
            if (skip > 0) sb.AppendLine($"(앞 {skip}판 생략)");
            for (int ri = skip; ri < _runs.Count; ri++)
            {
                var r = _runs[ri];
                sb.AppendLine($"{r.level,-6} {(r.cleared ? "O" : "X"),-3} {r.seconds,7:0.0}  " +
                              $"{r.moves,4}/{r.best,-4} {r.blocked,4} {r.undo,6} {r.restart,5}");
            }
            return sb.ToString();
        }

        /// 🔴 브라우저에 남기는 자리 (PlayerPrefs = 웹에서는 localStorage).
        public const string PrefKey = "playtest_csv";
        const string Header = "때,판,클리어,걸린초,이미진상태초,걸음,최단,막힌입력,되돌리기,다시시작";
        static string Line(Run r, string now) =>
            $"{now},{r.level},{(r.cleared ? 1 : 0)},{r.seconds:0.0},{r.lostSeconds:0.0}," +
            $"{r.moves},{r.best},{r.blocked},{r.undo},{r.restart}";

        /// 브라우저에 쌓인 기록 전부 (CSV). 없으면 빈 문자열.
        public static string Saved => PlayerPrefs.GetString(PrefKey, "");

        public static void Flush()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            //  🔴 브라우저엔 파일이 없다. 그렇다고 **버리면 화면을 닫는 순간 기록이 사라진다** —
            //     2026-09-16 에 사장님이 40판을 끝까지 하신 기록 41판치를 통째로 잃었다.
            //     PlayerPrefs(웹에서는 브라우저 저장소)에 덧붙인다. 다음에 열어도 남아 있다.
            //  ⚠️ _runs 는 **안 비운다** — 끝 화면 표가 이번에 한 판들을 그대로 보여줘야 한다.
            try
            {
                var wb = new StringBuilder(PlayerPrefs.GetString(PrefKey, ""));
                if (wb.Length == 0) wb.AppendLine(Header);
                string wnow = System.DateTime.Now.ToString("MM-dd HH:mm");
                for (int i = _webSaved; i < _runs.Count; i++) wb.AppendLine(Line(_runs[i], wnow));
                PlayerPrefs.SetString(PrefKey, wb.ToString());
                PlayerPrefs.Save();
                _webSaved = _runs.Count;
            }
            catch (Exception e) { Debug.LogWarning("[기록] 브라우저에 못 남김 — " + e.Message); }
            return;
#else
            try
            {
                // 🔴 **덧붙인다.** 예전엔 통째로 덮어써서 Play 를 다시 켤 때마다 앞 기록이 날아갔다.
                //    실제로 16판 중 앞 14판의 시간을 잃었다 (08-30). 이 값이 분량의 유일한 자다.
                //  🔴 CSV 한 줄을 만드는 식은 **한 곳**에만 둔다 (Line) — 웹과 파일이 두 벌이면 한쪽만 고쳐져 어긋난다
                bool isNew = !System.IO.File.Exists(Path);
                var sb = new StringBuilder();
                if (isNew) sb.AppendLine(Header);
                string now = System.DateTime.Now.ToString("MM-dd HH:mm");
                foreach (var r in _runs) sb.AppendLine(Line(r, now));
                System.IO.File.AppendAllText(Path, sb.ToString(), Encoding.UTF8);
                _runs.Clear();          // 이미 적었으니 다시 안 적는다
            }
            catch (Exception e) { Debug.LogWarning("[기록] 못 씀 — " + e.Message); }
#endif
        }

        /// <summary>사람이 읽을 요약. 개발자 화면에 띄운다.</summary>
        public static string Summary()
        {
            if (_runs.Count == 0) return "기록 없음";
            float total = 0, lost = 0; int cleared = 0;
            foreach (var r in _runs) { total += r.seconds; lost += r.lostSeconds; if (r.cleared) cleared++; }
            return $"{cleared}/{_runs.Count}판 · 합계 {total / 60f:0.0}분 · " +
                   $"판당 {total / _runs.Count / 60f:0.0}분 · 이미 진 상태 {lost:0}초";
        }
    }

    /// <summary>
    /// 🔴 "여기서부터는 이겨도 못 이긴다"를 게임 안에서 계산한다.
    /// 기록과 플레이어가 요청한 한 걸음 힌트에만 쓴다.
    ///
    /// 방법은 tools/metrics.js와 같다: 도달 가능한 상태를 전부 펴고,
    /// 승리에서 거꾸로 퍼뜨려 이길 수 있는 상태를 표시한다. 나머지가 이미 진 상태다.
    /// </summary>
    public sealed class LostSet
    {
        /// 열쇠 -> 이기기까지 남은 걸음 수. 없으면 **여기서부턴 못 이긴다.**
        Dictionary<long, int> _togo = new Dictionary<long, int>();
        public bool Ready { get; private set; }
        public int States { get; private set; }

        //  (10-21 루프 77) 열쇠를 **글자 대신 64비트 숫자**로 (FNV-1a). 글자 열쇠가 메모리 대부분이었다 —
        //     상태 20만 개끼리 숫자가 겹칠 확률은 약 10억분의 1. 같은 상태는 늘 같은 숫자다
        const ulong FnvOff = 14695981039346656037UL, FnvPrime = 1099511628211UL;
        static ulong Mix(ulong h, int v)
        {
            unchecked
            {
                uint u = (uint)v;
                h ^= u & 0xff; h *= FnvPrime; h ^= (u >> 8) & 0xff; h *= FnvPrime;
                h ^= (u >> 16) & 0xff; h *= FnvPrime; h ^= u >> 24; h *= FnvPrime;
                return h;
            }
        }

        public static long Key(SnakeEngine.State st)
        {
            ulong h = FnvOff;
            h = Mix(h, st.Body.Count);
            foreach (int c in st.Body) h = Mix(h, c);
            // 🔴 상태를 이루는 걸 **하나도 빼면 안 된다.** 빼면 서로 다른 상태가 하나로 합쳐져서
            //    "이미 졌다"도 "다음 한 걸음"도 엉뚱한 답이 나온다.
            //    (08-30: Dm/Sc/Pm 을 빼먹고 있었다 — 홈이 둘인 판에서는 전부 틀린 값이었다)
            h = Mix(h, st.Fm); h = Mix(h, st.Pg); h = Mix(h, st.Dm); h = Mix(h, st.Sc); h = Mix(h, st.Pm);
            // 몸이 같아도 상자를 밀었거나 발판이 무너졌으면 갈 수 있는 길이 다르다.
            h = Mix(h, st.Cm);
            h = Mix(h, st.Bx.Count);
            foreach (int box in st.Bx) h = Mix(h, box);
            //  🔴 슬라임 둘 — 다른 슬라임 자리도 상태다
            if (st.Ob != null) { h = Mix(h, -1); h = Mix(h, st.Ob.Count); foreach (int c in st.Ob) h = Mix(h, c); h = Mix(h, st.Opg); }
            return unchecked((long)h);
        }

        /// <summary>판이 너무 크면 포기하고 Ready=false로 둔다 (기록만 비게 된다).</summary>
        /// 🔴 (10-21 루프 66) **한 번에 다 하지 않는다.** 만들기만 하고, Work(ms) 를 프레임마다 불러 조금씩 펼친다.
        ///    한 번에 하면 PC 에서도 0.8~3.1초 멈췄다(twin-865 3.1초 · 너무 커서 포기하는 판도 1.3~2.4초) —
        ///    폰 웹이면 몇 배라 브라우저가 「응답 없음」을 띄울 수 있다. Done 이 되면 끝(Ready 는 성공 여부).
        public LostSet(SnakeEngine.Level L, int cap = 200000)
        {
            _L = L; _cap = cap;
            //  (루프 66) 표를 처음부터 넉넉히 — 커질 때마다 통째로 다시 짓느라 한 프레임에 40~60ms 걸렸다
            _index = new Dictionary<long, int>(Mathf.Min(cap + 16, 1 << 18));
            Id(SnakeEngine.StartState(L));
        }

        /// 한꺼번에 끝까지 (도구 · 시험용)
        public static LostSet Build(SnakeEngine.Level L, int cap = 200000)
        {
            var s = new LostSet(L, cap);
            while (!s.Done) s.Work(1e9f);
            return s;
        }

        public bool Done { get; private set; }

        readonly SnakeEngine.Level _L;
        readonly int _cap;
        Dictionary<long, int> _index;
        List<SnakeEngine.State> _states = new List<SnakeEngine.State>();
        //  (10-21 루프 73) 상태마다 열쇠 글자를 한 번만 만들어 둔다 — 펼친 상태는 버리고(몸 목록이 무겁다) 열쇠만 남긴다,
        //     표를 만들 때 열쇠를 다시 만들지도 않는다. 결과는 같고 메모리 · 시간만 준다
        List<long> _keys = new List<long>();
        List<List<int>> _edges = new List<List<int>>();
        List<int> _win = new List<int>();
        int _phase, _i;
        int[] _dist;
        List<int>[] _rev;
        Queue<int> _q;

        int Id(SnakeEngine.State st)
        {
            long k = Key(st);
            if (_index.TryGetValue(k, out int v)) return v;
            v = _states.Count; _index[k] = v; _states.Add(st); _keys.Add(k); _edges.Add(null);
            return v;
        }

        /// 길어야 ms 밀리초만큼 이어서 펼친다. 끝나면 Done
        public void Work(float ms)
        {
            if (Done) return;
            float until = Time.realtimeSinceStartup + ms / 1000f;
            if (_phase == 0)
            {
                //  ① 앞으로 펼친다 — 모든 상태와 갈 수 있는 곳
                for (; _i < _states.Count; _i++)
                {
                    if (_states.Count > _cap) { Finish(); return; }        // Ready = false
                    //  (10-22 루프 86) 256개마다 재던 것 → 16개마다. 슬라임 둘 판은 상태 하나가 무거워 256개면 40~60ms 를 넘겼다
                    if ((_i & 15) == 0 && Time.realtimeSinceStartup > until) return;
                    var st = _states[_i];
                    _states[_i] = null;                     // 펼쳤으니 버린다 (열쇠는 _keys 에)
                    var outs = new List<int>();
                    _edges[_i] = outs;
                    if (SnakeEngine.IsWin(_L, st)) { _win.Add(_i); continue; }
                    int acts = _L.SwapKey ? 6 : _L.Pads.Count > 0 ? 5 : 4;
                    for (int d = 0; d < acts; d++)
                        if (SnakeEngine.Step(_L, st, (SnakeEngine.Dir)d, out var ns)) outs.Add(Id(ns));
                }
                if (_win.Count == 0) { Finish(); return; }
                _phase = 1;
                return;
            }
            if (_phase == 1)
            {
                //  ② 거꾸로 가는 길을 만든다 (나눠서)
                int n = _states.Count;
                if (_rev == null)
                {
                    _rev = new List<int>[n];
                    _dist = new int[n];
                    for (int k = 0; k < n; k++) _dist[k] = int.MaxValue;
                    _i = 0;
                }
                for (; _i < n; _i++)
                {
                    if ((_i & 1023) == 0 && Time.realtimeSinceStartup > until) return;
                    foreach (int j in _edges[_i]) (_rev[j] ??= new List<int>()).Add(_i);
                }
                _edges = null; _index = null;         // 이제 안 쓴다 — 큰 판에서 메모리를 먼저 돌려준다
                _q = new Queue<int>();
                foreach (int w in _win) { _dist[w] = 0; _q.Enqueue(w); }
                _phase = 2;
                return;
            }
            if (_phase == 2)
            {
                //  ③ 🔴 이긴 자리에서 **거꾸로** 퍼뜨리며 "몇 걸음 남았나"를 적는다.
                //     이 한 번의 계산으로 "이미 졌나"와 "다음 한 걸음"이 둘 다 나온다.
                int c = 0;
                while (_q.Count > 0)
                {
                    if ((++c & 1023) == 0 && Time.realtimeSinceStartup > until) return;
                    int cur = _q.Dequeue();
                    var rv = _rev[cur];
                    if (rv == null) continue;
                    foreach (int p in rv)
                        if (_dist[p] == int.MaxValue) { _dist[p] = _dist[cur] + 1; _q.Enqueue(p); }
                }
                _rev = null; _q = null;
                _phase = 3; _i = 0;
                return;
            }
            if (_i == 0 && _togo.Count == 0) _togo = new Dictionary<long, int>(_states.Count);
            //  ④ 표에 옮긴다 (열쇠 글자를 만드는 게 무거워서 이것도 나눈다)
            for (; _i < _states.Count; _i++)
            {
                if ((_i & 255) == 0 && Time.realtimeSinceStartup > until) return;
                if (_dist[_i] != int.MaxValue) _togo[_keys[_i]] = _dist[_i];
            }
            States = _states.Count;
            Ready = true;
            Finish();
        }

        void Finish()
        {
            Done = true;
            //  Clear 하지 않고 놓는다 — 20만 개짜리 표를 지우는 것도 한 프레임을 잡아먹었다
            _index = null; _edges = null; _states = null; _keys = null; _win = null; _dist = null; _rev = null; _q = null;
        }

        /// 여기서부턴 무슨 짓을 해도 못 이긴다
        public bool IsLost(SnakeEngine.State st) => Ready && !_togo.ContainsKey(Key(st));

        /// 이기기까지 남은 최소 걸음. 못 이기면 -1.
        public int ToGo(SnakeEngine.State st) =>
            Ready && _togo.TryGetValue(Key(st), out int v) ? v : -1;

        /// <summary>
        /// 🔴 **다음 한 걸음만** 알려준다. 답을 통째로 보여주면 그 판은 거기서 끝난다.
        /// 지금 자리에서 남은 걸음이 하나 줄어드는 쪽을 고른다 —
        /// 처음부터의 정답이 아니라 **어디서 꼬였든** 거기서의 정답이다.
        /// </summary>
        public bool Nudge(SnakeEngine.Level L, SnakeEngine.State st, out SnakeEngine.Dir dir)
        {
            dir = SnakeEngine.Dir.Up;
            int here = ToGo(st);
            if (here <= 0) return false;
            int acts = L.SwapKey ? 6 : L.Pads.Count > 0 ? 5 : 4;
            for (int d = 0; d < acts; d++)
            {
                if (!SnakeEngine.Step(L, st, (SnakeEngine.Dir)d, out var ns)) continue;
                if (ToGo(ns) == here - 1) { dir = (SnakeEngine.Dir)d; return true; }
            }
            return false;
        }
    }
}
