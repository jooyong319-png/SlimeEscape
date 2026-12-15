using System.Text;
using UnityEditor;
using UnityEngine;

namespace SlimeEscape.EditorTools
{
    /// <summary>
    /// 🔴 규칙이 두 벌(JS/C#) 있다는 위험을 묶어 두는 검사.
    ///
    /// levels.json의 정답 수순 sol 은 <b>JS 솔버(tools/engine.js)가 박은 값</b>이다.
    /// 그 수순을 게임이 실제로 쓰는 C# 엔진으로 재생해서
    ///   (1) 한 걸음도 막히지 않고  (2) 정확히 best 걸음에  (3) 클리어되는지
    /// 를 본다. 중력·지지·머리 판정이 한 군데라도 어긋나면 여기서 깨진다.
    ///
    /// 🔴 이 검사가 없으면 "JS가 풀린다고 한 판"이 게임에선 안 풀릴 수 있다.
    ///    실제로 낡은 채 방치돼 있었다 (2026-08-28에 rev.5로 다시 씀).
    ///
    ///   Unity.exe -batchmode -quit -projectPath game -executeMethod SlimeEscape.EditorTools.ConformanceCheck.Run
    /// </summary>
    public static class ConformanceCheck
    {
        static bool ToDir(char c, out SnakeEngine.Dir d)
        {
            switch (c)
            {
                case '↑': d = SnakeEngine.Dir.Up; return true;
                case '↓': d = SnakeEngine.Dir.Down; return true;
                case '←': d = SnakeEngine.Dir.Left; return true;
                case '→': d = SnakeEngine.Dir.Right; return true;
                case '⇄': d = SnakeEngine.Dir.Swap; return true;
                case '↧': d = SnakeEngine.Dir.Drop; return true;   // 받침대에 몸을 놓는다
            }
            d = SnakeEngine.Dir.Up; return false;
        }

        static string Replay(SnakeEngine.Level level, string path, int best, bool rescue)
        {
            if (string.IsNullOrEmpty(path) || path.Length != best) return "수순 길이 오류";
            var state = SnakeEngine.StartState(level);
            if (state.Sc != 0) return "시작 직후 자동 구출";
            for (int i = 0; i < path.Length; i++)
            {
                if (SnakeEngine.IsWin(level, state)) return "클리어 뒤에 입력이 남았다";
                if (!ToDir(path[i], out var dir)) return $"모르는 입력 {path[i]}";
                if (!SnakeEngine.Step(level, state, dir, out state)) return $"{i + 1}번째 걸음에서 막힘";
            }
            if (!SnakeEngine.IsWin(level, state)) return "홈이 남았다";
            if (rescue && state.Sc == 0) return "친구를 구하지 못했다";
            return null;
        }

        [MenuItem("SlimeEscape/규칙 적합성 검사")]
        public static bool Check()
        {
            var set = SnakeLevels.Load();
            var log = new StringBuilder();
            int fail = 0;
            foreach (var d in set.levels)
            {
                string why = null;
                try
                {
                    var level = SnakeLevels.ToLevel(d, set.gravity);
                    if (d.demo) continue;
                    if (d.cut < d.bestStar || d.bestStar < d.best || level.Star < 0)
                        why = "구출 걸음 또는 커트 오류";
                    why ??= Replay(level, d.sol, d.best, false);
                    if (why == null)
                    {
                        var rescue = Replay(level, d.starSol, d.bestStar, true);
                        if (rescue != null) why = "구출 수순 오류 " + rescue;
                    }
                }
                catch (System.Exception e) { why = e.Message; }
                if (why == null) continue;
                fail++;
                log.AppendLine($"{d.id} {why}");
            }
            Debug.Log($"[적합성] {set.levels.Length}판 일반 및 구출 수순 검사, 실패 {fail}개\n{log}");
            return fail == 0;
        }

        public static void Run() => EditorApplication.Exit(Check() ? 0 : 1);
    }
}
