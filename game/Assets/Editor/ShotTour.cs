using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace SlimeEscape.EditorTools
{
    /// <summary>
    /// 🔴 **화면 차례로 찍기** — Play 중에 화면을 바꿔 가며 ScreenCapture 로 찍는다 (09-16 다듬기 루프).
    ///
    /// 게임 화면이 IMGUI 라 카메라 캡처로는 글자·단추가 안 찍힌다. 그래서 Play 에서 게임 창을 찍는다.
    /// 유니티 MCP 로 부를 때마다 긴 코드를 보내지 않으려고 여기에 둔다 — 한 줄로 부른다:
    ///
    ///   SlimeEscape.EditorTools.ShotTour.Run("title,settings,menu:1,level:7,result:2,intro",
    ///                                        "960x600,844x390", @"C:\...\shots\", "s4");
    ///
    /// 화면 이름 뒤 `@초` 를 붙이면 바꾼 뒤 그만큼만 기다렸다 찍는다 (넘김 연출 가운데를 찍을 때).
    /// 게임 창 크기는 "cc960x600" 처럼 이름으로 찾는다 — 없으면 그 크기는 건너뛰고 로그에 남긴다.
    /// 끝나면 로그에 `[SHOT] done` 을 남긴다.
    /// </summary>
    public static class ShotTour
    {
        const BindingFlags Bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        static SnakeController _c;
        static readonly List<(string name, Action act, float wait)> _steps = new List<(string, Action, float)>();
        static int _at;
        static double _next;
        static string _pending, _dir;

        const string Key = "ShotTour.pending";

        /// <summary>
        /// 🔴 Play 가 꺼져 있으면 **스스로 켠다.**
        /// 전에는 켜지 않고 <see cref="Tick"/> 이 기다리기만 해서, 예약만 걸린 채 아무 일도 안 일어났다 —
        /// 09-17 에 두 번 연달아 같은 데서 막혔고, 그때마다 "사진이 왜 안 나오지"부터 다시 캤다.
        ///
        /// ⚠️ 그런데 Play 를 켜면 도메인이 다시 올라가면서 정적 예약과 update 구독이 **통째로 날아간다.**
        ///    그래서 먼저 켜고 나중에 걸어야 한다 — 예약을 세션에 적어 두고,
        ///    올라온 뒤 <see cref="Resume"/> 가 그걸 보고 다시 건다.
        ///
        /// ⚠️ **같은 화면을 두 번 적으면 그 화면이 다시 열린다.** `"level:1@151,level:1@1.2"` 처럼 쓰면
        ///    둘째 장에서 판을 새로 여는 셈이라, 판에 들어온 시각(_levelAt)이 갱신된다.
        ///    09-17 에 이것 때문에 힌트 전구가 둘째 장에서 사라졌다 — 150초를 기다려야 뜨는 것인데
        ///    타이머가 처음으로 돌아갔기 때문이다. 코드가 아니라 **찍는 방식** 탓이었다.
        ///    시간이 쌓여야 보이는 것(힌트·오래 막힘)은 **한 장만** 찍는다.
        /// </summary>
        public static void Run(string screens, string sizes, string dir, string prefix)
        {
            if (!EditorApplication.isPlaying)
            {
                SessionState.SetString(Key, string.Join("", screens, sizes, dir, prefix));
                EditorApplication.isPlaying = true;
                Debug.Log("[SHOT] Play 를 켠다 — 올라오면 다시 건다");
                return;
            }
            Arm(screens, sizes, dir, prefix);
        }

        /// Play 가 올라온 뒤 불린다. 적어 둔 예약이 있으면 다시 건다.
        [InitializeOnLoadMethod]
        static void Resume()
        {
            string s = SessionState.GetString(Key, "");
            if (string.IsNullOrEmpty(s)) return;
            SessionState.EraseString(Key);
            var p = s.Split('');
            if (p.Length == 4) Arm(p[0], p[1], p[2], p[3]);
        }

        static void Arm(string screens, string sizes, string dir, string prefix)
        {
            _dir = dir;
            _steps.Clear();
            foreach (var sz in sizes.Split(','))
            {
                string s = sz.Trim();
                _steps.Add((null, () => SetSize(s), 0.8f));
                foreach (var raw in screens.Split(','))
                {
                    string key = raw.Trim(); float wait = 1.3f;
                    int atSign = key.IndexOf('@');
                    if (atSign > 0) { float.TryParse(key.Substring(atSign + 1), System.Globalization.NumberStyles.Float,
                                                     System.Globalization.CultureInfo.InvariantCulture, out wait);
                                      key = key.Substring(0, atSign); }
                    string k = key;
                    //  차례 번호를 붙인다 — 같은 화면을 두 번 찍으면(넘김 가운데 · 끝) 이름이 같아 앞 것이 덮였다
                    _steps.Add((prefix + "-" + s + "-" + _steps.Count.ToString("00") + "-" + k.Replace(':', '_'), () => Show(k), wait));
                }
            }
            _steps.Add((null, () => {
                SnakeController.TouchOverride = false;
                if (_fakeRuns > 0)
                {
                    var runs = (System.Collections.Generic.List<SnakeLog.Run>)typeof(SnakeLog)
                        .GetField("_runs", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                    runs.RemoveAll(r => r.level != null && r.level.StartsWith("fake-"));
                    _fakeRuns = 0;
                }
                Show("title"); SetSize("960x600"); }, 0.2f));
            _at = 0; _pending = null; _c = null;
            SnakeController.HideDevHint = true;          // 찍는 동안 「F1」 을 숨긴다 — 끝나면 되돌린다
            _next = EditorApplication.timeSinceStartup + 0.8;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Debug.Log("[SHOT] armed " + (_steps.Count) + " steps");
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < _next) return;
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) { _next = EditorApplication.timeSinceStartup + 0.5; return; }
            if (_c == null)
            {
                foreach (var o in UnityEngine.Object.FindObjectsByType<SnakeController>(FindObjectsSortMode.None))
                    if (!(bool)F("_demo").GetValue(o)) { _c = o; break; }
                if (_c == null) { _next = EditorApplication.timeSinceStartup + 0.5; return; }
            }
            if (_pending != null)
            {
                ScreenCapture.CaptureScreenshot(_dir + _pending + ".png");
                Debug.Log("[SHOT] " + _pending);
                _pending = null; _next = EditorApplication.timeSinceStartup + 0.35; return;
            }
            if (_at >= _steps.Count)
            {
                EditorApplication.update -= Tick; SnakeController.HideDevHint = false; Debug.Log("[SHOT] done");
                //  🔴 (10-18) 다 찍으면 **Play 를 스스로 끈다.** 켜 둔 채 코드를 고쳐 컴파일이 막힌 게 네 번이었다 —
                //     사람(Claude)이 잊어도 안 남게 도구가 끈다
                EditorApplication.isPlaying = false;
                return;
            }
            var st = _steps[_at++];
            try { st.act(); } catch (Exception e) { Debug.LogError("[SHOT] " + st.name + " " + e.Message); }
            _pending = st.name;
            _next = EditorApplication.timeSinceStartup + st.wait;
        }

        static FieldInfo F(string n) => typeof(SnakeController).GetField(n, Bf);
        static void Set(string n, object v) => F(n).SetValue(_c, v);

        static void Clear()
        {
            Set("_title", false); Set("_settings", false); Set("_menu", false);
            Set("_intro", false); Set("_result", false); Set("_allDone", false);
        }

        static int _fpsF; static float _fpsT; static string _fpsTag = "";
        static int _fakeRuns;

        static void Show(string key)
        {
            if (key != "fps" && key != "fpsend" && key != "wait") _fpsTag = key;
            //  (10-21 루프 56) Play 시작 때 게임이 시험용 static 을 되돌린다(SnakeController.ResetStatics) —
            //     Run() 에서 켠 「F1 숨김」이 꺼져 사진에 F1 이 찍혔다. 화면마다 다시 켠다
            SnakeController.HideDevHint = true;
            string[] p = key.Split(':');
            int arg = p.Length > 1 && int.TryParse(p[1], out int a) ? a : -1;
            switch (p[0])
            {
                case "title":    Clear(); Set("_title", true); break;
                case "settings": Clear(); Set("_settings", true); Set("_settingsFrom", 0); break;
                case "menu":     Clear(); Set("_menu", true); if (arg > 0) Set("_menuCh", arg); break;
                case "intro":    Clear(); Set("_intro", true); break;
                case "level":
                    Clear();
                    typeof(SnakeController).GetMethod("Load", Bf).Invoke(_c, new object[] { arg < 0 ? 1 : arg });
                    break;
                case "ending":   Clear(); Set("_allDone", true); break;   // 마지막 판까지 깬 뒤
                //  (10-09) 막힘 안내 — 판을 연 뒤 150초가 지난 것으로 치고 "다음 한 수"를 띄운다 (level:N 다음에 쓴다)
                //  (10-10) 슬라임 둘 — 키보드 교체 한 번 (교체 순간 연출을 찍으려고)
                //  (10-10) 한 칸 움직이기 — 먹기 · 밀기 같은 순간 연출을 찍으려고
                case "left": case "right": case "up": case "down":
                {
                    var dd = p[0] == "left" ? SnakeEngine.Dir.Left : p[0] == "right" ? SnakeEngine.Dir.Right
                           : p[0] == "up" ? SnakeEngine.Dir.Up : SnakeEngine.Dir.Down;
                    typeof(SnakeController).GetMethod("Step", Bf).Invoke(_c, new object[] { dd });
                    break;
                }
                //  (10-11) 정답 재생 — 판을 실제로 끝까지 깨는 장면을 찍으려고 (F3 과 같다). @초 로 몇 초 뒤를 찍을지
                case "wait": break;   // 아무것도 안 하고 @초 뒤에 한 장 더 (재생 · 연출 도중을 이어 찍을 때)
                case "replay":
                    typeof(SnakeController).GetMethod("StartReplay", Bf).Invoke(_c, null);
                    break;
                case "hint2":   // (10-21 루프 70) 힌트 둘을 쓰고 오래 막힌 상태 — 세 번째 힌트 계산(LostSet)이 돌기 시작한다
                    Set("_hint", 2); Set("_levelAt", Time.time - 200f);
                    break;
                case "fakeruns":   // (10-22 루프 89) 기록 표 시험 — 메모리에만 가짜 판 N개 (파일엔 안 씀). 투어 끝에 지운다
                    {
                        var runs = (System.Collections.Generic.List<SnakeLog.Run>)typeof(SnakeLog)
                            .GetField("_runs", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                        _fakeRuns = arg;
                        for (int fi = 0; fi < arg; fi++)
                            runs.Add(new SnakeLog.Run { level = "fake-" + (fi + 1), best = 10, seconds = 30 + fi, moves = 12, cleared = true });
                    }
                    break;
                case "friends":   // (10-22 루프 88) 로비 친구 수를 정해 보기 — friends:60
                    SnakeController.LobbyFriendsDebug = arg;
                    break;
                case "hint2only":   // (10-22 루프 80) 힌트 둘을 썼지만 아직 오래 막히지는 않음 — 미리 계산이 도는지 보기
                    Set("_hint", 2);
                    break;
                case "longstuck":   // 그 뒤 오래 막힘
                    Set("_levelAt", Time.time - 200f);
                    break;
                case "loststate":   // 그 계산이 어디까지 왔나 → lost.txt 에 덧붙임
                    {
                        var lsObj = F("_lostSet").GetValue(_c);
                        string line = lsObj == null ? "null" :
                            "done=" + lsObj.GetType().GetProperty("Done").GetValue(lsObj) + " ready=" + lsObj.GetType().GetProperty("Ready").GetValue(lsObj)
                            + " states=" + lsObj.GetType().GetProperty("States").GetValue(lsObj);
                        System.IO.File.AppendAllText(_dir + "lost.txt", Time.time.ToString("0.0") + "s " + line + "\n");
                    }
                    break;
                case "loadtime":   // (10-21 루프 67) 판 여는 시간(ms) — 여러 판을 열어 보고 load.txt 로
                    {
                        var lm = typeof(SnakeController).GetMethod("Load", Bf);
                        var lset = F("_set").GetValue(_c);
                        var arr = (System.Array)lset.GetType().GetField("levels").GetValue(lset);
                        var lsb = new System.Text.StringBuilder();
                        float worstMs = 0f; string worstId = "";
                        for (int li = 0; li < arr.Length; li += 37)
                        {
                            float t0 = Time.realtimeSinceStartup;
                            lm.Invoke(_c, new object[] { li });
                            float ms = (Time.realtimeSinceStartup - t0) * 1000f;
                            string id = (string)arr.GetValue(li).GetType().GetField("id").GetValue(arr.GetValue(li));
                            if (ms > worstMs) { worstMs = ms; worstId = id; }
                            if (ms > 30f) lsb.AppendLine(id + " " + ms.ToString("0") + "ms");
                        }
                        lsb.AppendLine("worst " + worstId + " " + worstMs.ToString("0") + "ms");
                        System.IO.File.WriteAllText(_dir + "load.txt", lsb.ToString());
                    }
                    break;
                case "sfxcheck":   // (10-21 루프 63) 효과음마다 최고값 · 잘린 비율 · 평균 크기(RMS) → sfx.txt
                    {
                        var clips = F("_sfx").GetValue(_c) as AudioClip[];
                        var ssb = new System.Text.StringBuilder();
                        if (clips != null)
                            foreach (var ac in clips)
                            {
                                if (ac == null) continue;
                                var dd = new float[ac.samples]; ac.GetData(dd, 0);
                                float pk = 0f, sq = 0f; int clip = 0;
                                foreach (var v in dd) { float av = Mathf.Abs(v); pk = Mathf.Max(pk, av); sq += v * v; if (av >= 0.999f) clip++; }
                                ssb.AppendLine(ac.name.PadRight(10) + " 길이 " + ac.length.ToString("0.00") + "s  최고 " + pk.ToString("0.00")
                                    + "  잘림 " + (100f * clip / dd.Length).ToString("0.0") + "%  RMS " + Mathf.Sqrt(sq / dd.Length).ToString("0.000"));
                            }
                        System.IO.File.WriteAllText(_dir + "sfx.txt", ssb.ToString());
                    }
                    break;
                case "zonetest":   // (10-20 루프 55) 단추 자리 판정(OnButtonZone) 결과를 zone.txt 로
                    {
                        var zm = typeof(SnakeController).GetMethod("OnButtonZone", Bf);
                        float zw = Screen.width, zh = Screen.height;
                        var zp = new[] { (0.08f, 0.15f, "좌하 방향단추"), (0.5f, 0.5f, "가운데 판"), (0.95f, 0.15f, "우하 되돌리기"),
                                         (0.5f, 0.95f, "위쪽 띠"), (0.08f, 0.8f, "좌상"), (0.5f, 0.1f, "아래 가운데") };
                        var zsb = new System.Text.StringBuilder(_fpsTag + " " + zw + "x" + zh + "\n");
                        foreach (var (fx, fy, nm) in zp)
                            zsb.AppendLine("  " + nm + " -> " + zm.Invoke(_c, new object[] { new Vector2(zw * fx, zh * fy) }));
                        System.IO.File.AppendAllText(_dir + "zone.txt", zsb.ToString());
                    }
                    break;
                case "texcount":   // (10-20 루프 42) 살아 있는 Texture2D · Sprite 개수 — 화면을 돌수록 늘면 샌다
                    System.IO.File.AppendAllText(_dir + "tex.txt", _fpsTag + "  tex " + Resources.FindObjectsOfTypeAll<Texture2D>().Length
                        + "  sprite " + Resources.FindObjectsOfTypeAll<Sprite>().Length
                        + "  go " + UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None).Length + "\n");
                    break;
                case "fps":   // (10-20 루프 41) 이 화면의 프레임 세기 시작 — fpsend 까지
                    _fpsF = Time.frameCount; _fpsT = Time.realtimeSinceStartup;
                    break;
                case "fpsend":
                    {
                        float dt = Time.realtimeSinceStartup - _fpsT; int n = Time.frameCount - _fpsF;
                        System.IO.File.AppendAllText(_dir + "fps.txt", Screen.width + "x" + Screen.height + "  " + _fpsTag + "  " + (n / Mathf.Max(0.01f, dt)).ToString("0.0") + " fps  (" + (1000f * dt / Mathf.Max(1, n)).ToString("0.0") + " ms)\n");
                    }
                    break;
                case "perf":   // (10-20 루프 40) 코드로 굽는 배경 셋의 굽는 시간(ms) — 캐시 열쇠를 지워 새로 굽게 한다
                    {
                        int pw = Screen.width, ph = Screen.height;
                        var sb = new System.Text.StringBuilder("size " + pw + "x" + ph + "\n");
                        var sw = new System.Diagnostics.Stopwatch();
                        Set("_endKey", null); sw.Restart();
                        typeof(SnakeController).GetMethod("EndingTex", Bf).Invoke(_c, new object[] { pw, ph });
                        sb.AppendLine("EndingTex " + sw.ElapsedMilliseconds + " ms");
                        Set("_roomKey", null); sw.Restart();
                        typeof(SnakeController).GetMethod("LobbyRoomTex", Bf).Invoke(_c, new object[] { pw, ph, new Rect(0, 0, 10, 10) });
                        sb.AppendLine("LobbyRoomTex " + sw.ElapsedMilliseconds + " ms");
                        var occ = new System.Collections.Generic.List<Rect>();
                        for (int i = 0; i < 10; i++) occ.Add(new Rect(pw * (0.08f + i * 0.085f), ph * (0.8f - i * 0.06f), pw * 0.07f, ph * 0.08f));
                        Set("_tunKey", null); sw.Restart();
                        typeof(SnakeController).GetMethod("TunnelTex", Bf).Invoke(_c, new object[] { pw, ph, occ, ph * 0.05f, ph * 0.05f, 0.3f, false, "perf" + pw + ":" + System.DateTime.Now.Ticks });
                        sb.AppendLine("TunnelTex " + sw.ElapsedMilliseconds + " ms");
                        System.IO.File.AppendAllText(_dir + "perf.txt", sb.ToString());
                    }
                    break;
                case "touch":   // (10-20 루프 37) 폰 터치 화면(방향 단추)으로 — 투어가 끝나면 꺼진다
                    SnakeController.TouchOverride = true;
                    break;
                case "endtable":   // (10-19 루프 33) 엔딩 뒤 기록 표
                    Set("_endTable", true);
                    break;
                case "askwipe":   // (10-19 루프 31) 타이틀 「새로 하기」 확인
                    Set("_askWipe", true);
                    break;
                case "askreset":  // 설정 「진행 지우기」 확인
                    Set("_askReset", true);
                    break;
                case "undo":   // (10-19 루프 30) 되돌리기 한 번
                    typeof(SnakeController).GetMethod("Undo", Bf).Invoke(_c, null);
                    break;
                case "rescue":   // (10-19 루프 29) 갇힌 친구를 지금 구한 것으로 — 구출 연출 보기
                    {
                        var st = F("_st").GetValue(_c);
                        st.GetType().GetField("Sc").SetValue(st, 1);
                    }
                    break;
                case "vol":   // (10-19 루프 25) 판 안 소리 막대 판
                    Set("_volPanel", true);
                    break;
                case "swap":
                    typeof(SnakeController).GetMethod("Step", Bf).Invoke(_c, new object[] { SnakeEngine.Dir.Swap });
                    break;
                case "nudge":
                    Set("_levelAt", Time.time - 200f); Set("_nudgeShow", Time.time);
                    Set("_nudgeDir", SnakeEngine.Dir.Right); Set("_nudges", 1);
                    break;
                case "result":
                    Set("_result", true); Set("_resultStars", arg < 0 ? 2 : arg);
                    Set("_resultSteps", 20); Set("_resultAt", Time.time - 10f);
                    break;
                //  (10-18) 결과 카드를 **지금** 띄운다 — 별이 박히는 연출 도중을 @초 로 찍으려고
                //  (10-18) 로고 처음 연출을 지금부터 다시 (title 다음에 쓴다)
                //  (10-18) 지금 화면 한 점(arg = x*1000+y, 위가 0) 위의 조각을 적는다 — 흰 네모 찾기
                case "probe": WhiteProbe.DumpNow(arg / 1000, arg % 1000, _dir + "probe_" + System.DateTime.Now.ToString("HHmmss_fff")); break;
                case "logointro": Set("_logoIntroAt", -1f); break;
                //  (10-18) 판 고르기 쪽 넘기기 (arg 1 = 다음 · -1 은 못 쓰니 0 = 앞)
                case "menupage": typeof(SnakeController).GetMethod("MenuPage", Bf).Invoke(_c, new object[] { arg == 0 ? -1 : 1 }); break;
                //  (10-18) 로고를 누른 것처럼 — 글자 흔들 · 친구 높이 (arg = 글자 번호)
                case "logopoke": Set("_logoPoke", arg < 0 ? 4 : arg); Set("_logoPokeAt", Time.unscaledTime); Set("_logoFriendPokeAt", Time.unscaledTime); break;
                case "resultnow":
                    Set("_result", true); Set("_resultStars", arg < 0 ? 3 : arg);
                    Set("_resultSteps", 20); Set("_resultAt", Time.time);
                    break;
                default: Debug.LogWarning("[SHOT] 모르는 화면: " + key); break;
            }
        }

        static void SetSize(string wanted)
        {
            var asm = typeof(Editor).Assembly;
            var gvsType = asm.GetType("UnityEditor.GameViewSizes");
            var inst = gvsType.BaseType.GetProperty("instance").GetValue(null, null);
            var group = gvsType.GetMethod("GetGroup").Invoke(inst, new object[] { (int)GameViewSizeGroupType.Standalone });
            var texts = (string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group, null);
            int idx = Array.FindIndex(texts, t => t.Contains(wanted));
            if (idx < 0) { Debug.LogWarning("[SHOT] 게임 창 크기가 없다: " + wanted); return; }
            var gvType = asm.GetType("UnityEditor.GameView");
            var gv = EditorWindow.GetWindow(gvType, false, null, false);
            gvType.GetProperty("selectedSizeIndex").SetValue(gv, idx, null);
            gv.Repaint();
        }
    }
}
