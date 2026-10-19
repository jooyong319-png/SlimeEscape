using System.Collections.Generic;
using UnityEngine;

namespace SlimeEscape
{
    //  🔴 SnakeController 의 한 조각 (partial). 판 고르기의 **동굴 터널 배경** (2026-10-18 사장님 시안 D + 그림).
    //     판 고르기 = 바위 선반 계단. 그 계단에 **바짝 붙은 좁은 굴**이 오른쪽 위 출구 빛까지 이어진다.
    //     사장님 그림: 천장 · 바닥(빨간 선)이 계단을 그대로 따라간다 — "스테이지에 딱 붙어서 굴을 가는 느낌".
    //     ⛔ 시안의 **뾰족한 삼각형 고드름은 쓰지 않는다** (사장님: "실 게임에 넣을땐 삼각형 저렇게 하지말구").
    //     매 프레임 칠하지 않는다 — 화면 크기 · 굴 · 쪽이 바뀔 때만 한 장 굽는다.
    //
    //  🔴 (10-18 두 번째 · 사장님 화면 피드백)
    //     ① 선반이 **바닥에 닿지 않게** — 바닥은 가운데 줄이 아니라 **이웃 선반 중 가장 낮은 것** 아래로 판다
    //     ② 굴에서 **멀어질수록 바위가 어두워진다** (화면 구석이 밝은 회색으로 떠 있었다)
    //     ③ 바닥 품질 — 반타원 혹을 Max 로 겹치니 혹 사이에 **각진 홈 · 세로줄**이 생겼다 → 부드러운 창(cos²)을 **더한다**.
    //        큰 화면에서 1280 으로 줄여 구워 늘리니 테가 **점선처럼** 거칠었다 → 2048 까지 그대로 굽는다
    //     ④ 빛은 **굴 안(길)에만** — 바위 전체를 밝히던 넓은 빛을 뺐다
    //     ⑤ 처음 굴은 **아주 어둡게** — 빛은 뒤 굴로 갈수록 커진다
    public partial class SnakeController
    {
        Texture2D _tunTex;
        const int TunKeep = 6;
        readonly Dictionary<string, Texture2D> _tunCache = new Dictionary<string, Texture2D>();
        readonly List<string> _tunOrder = new List<string>();
        string _tunKey;

        /// <summary>
        /// 터널 배경 한 장. occ = 선반마다 **차지하는 자리**(별 · 친구 · 슬라임 포함, 화면 좌표, 아래 → 위 순서).
        /// 천장은 그 위로 gapC, 바닥은 그 아래로 gapF 만큼 떨어진다. light = 출구 빛 0~1.
        /// 세로 화면이면 굴이 **아래에서 위로** 간다 (왼쪽 벽 = 천장 자리, 오른쪽 벽 = 바닥 자리).
        /// </summary>
        Texture2D TunnelTex(int w, int h, IList<Rect> occ, float gapC, float gapF, float light, bool tall, string key)
        {
            if (_tunTex != null && _tunKey == key) return _tunTex;
            //  (루프 40) 쪽마다 새로 구웠다 — 앞뒤로 넘길 때도 매번. 최근 몇 장은 기억해 둔다
            if (_tunCache.TryGetValue(key, out var hit) && hit != null) { _tunTex = hit; _tunKey = key; return hit; }
            float sc = Mathf.Min(1f, 1024f / Mathf.Max(w, h));   // (10-20 루프 40) 2048 → 1024: 1920x1080 에서 굽는 데 0.4~0.6초(쪽 넘길 때마다 멈칫). 부드러운 그림이라 늘려 그려도 티가 안 난다
            int W = Mathf.Max(8, Mathf.RoundToInt(w * sc)), H = Mathf.Max(8, Mathf.RoundToInt(h * sc));
            int A = tall ? H : W, B = tall ? W : H;                 // along · across (그림 화소)
            //  선반 자리를 along/across 로: 가로 = (x, y), 세로 = (위로 간 거리, x)
            int m = occ.Count;
            var al = new float[m]; var lo = new float[m]; var hi = new float[m];
            for (int i = 0; i < m; i++)
            {
                var r = occ[i];
                if (tall) { al[i] = (h - r.center.y) * sc; lo[i] = r.xMin * sc; hi[i] = r.xMax * sc; }
                else { al[i] = r.center.x * sc; lo[i] = r.yMin * sc; hi[i] = r.yMax * sc; }
            }
            gapC *= sc; gapF *= sc;
            //  천장 줄 = 이웃 셋 중 가장 위(작은 값) − gapC · 바닥 줄 = 이웃 셋 중 가장 아래 + gapF
            var X = new List<float>(); var CY = new List<float>(); var FY = new List<float>();
            for (int i = 0; i < m; i++)
            {
                float cmin = lo[i], fmax = hi[i];
                for (int j = Mathf.Max(0, i - 1); j <= Mathf.Min(m - 1, i + 1); j++) { cmin = Mathf.Min(cmin, lo[j]); fmax = Mathf.Max(fmax, hi[j]); }
                X.Add(al[i]); CY.Add(cmin - gapC); FY.Add(fmax + gapF);
            }
            //  양 끝을 화면 밖까지 — 처음 · 끝 기울기 그대로
            if (m >= 2)
            {
                float dx0 = X[1] - X[0], dc0 = CY[1] - CY[0], df0 = FY[1] - FY[0];
                float k0 = (X[0] + A * 0.25f) / Mathf.Max(1f, dx0);
                X.Insert(0, -A * 0.25f); CY.Insert(0, CY[0] - dc0 * k0); FY.Insert(0, FY[0] - df0 * k0);
                int L = X.Count - 1;
                float dx1 = X[L] - X[L - 1], dc1 = CY[L] - CY[L - 1], df1 = FY[L] - FY[L - 1];
                float k1 = (A * 1.25f - X[L]) / Mathf.Max(1f, dx1);
                X.Add(A * 1.25f); CY.Add(CY[L] + dc1 * k1 * 0.7f); FY.Add(FY[L] + df1 * k1 * 0.7f);
            }

            float u0 = Mathf.Max(A, B) / 48f;            // 시안의 s (화면 폭 기준 한 칸)
            //  둥근 혹 — 부드러운 창(cos²)을 **더한다** (Max 로 겹치면 혹 사이에 각이 섰다)
            var rng = new System.Random(_menuCh * 131 + _menuPage * 17 + 7);
            int nb = Mathf.Max(8, Mathf.RoundToInt(A / (u0 * 2.6f)));
            var bx = new float[nb * 2]; var bw = new float[nb * 2]; var ba = new float[nb * 2];
            for (int i = 0; i < nb * 2; i++)
            {
                bool c = i < nb;
                bx[i] = ((i % nb) + (float)rng.NextDouble()) / nb * A;
                bw[i] = u0 * (c ? 1.6f + (float)rng.NextDouble() * 1.8f : 1.8f + (float)rng.NextDouble() * 2.0f);
                ba[i] = u0 * (c ? 0.25f + (float)rng.NextDouble() * 0.6f : 0.15f + (float)rng.NextDouble() * 0.35f);
            }
            var ceil = new float[A]; var flo = new float[A];
            int seg = 0;
            for (int x = 0; x < A; x++)
            {
                while (seg + 2 < X.Count && x > X[seg + 1]) seg++;
                float t = Mathf.Clamp01((x - X[seg]) / Mathf.Max(1f, X[seg + 1] - X[seg]));
                float e = t * t * (3f - 2f * t);
                float cy = Mathf.Lerp(CY[seg], CY[seg + 1], e), fy = Mathf.Lerp(FY[seg], FY[seg + 1], e);
                float bc = 0f, bf = 0f;
                for (int i = 0; i < nb * 2; i++)
                {
                    float d = (x - bx[i]) / bw[i];
                    if (d <= -1f || d >= 1f) continue;
                    float win = Mathf.Cos(d * Mathf.PI * 0.5f); win *= win;
                    if (i < nb) bc += ba[i] * win; else bf += ba[i] * win;
                }
                float wave = Mathf.Sin(x * 0.009f + _menuCh) * u0 * 0.30f;
                ceil[x] = cy + wave + bc;          // 천장 혹은 아래로 불룩
                flo[x] = fy + wave * 0.5f - bf;    // 바닥 혹은 위로 불룩 (선반엔 안 닿게 gapF 가 받는다)
            }
            //  🔴 어두워지는 거리는 **부드럽게 편 벽**으로 잰다 — 혹마다 거리가 툭툭 바뀌어 바위에 세로 얼룩이 졌다
            var ceilS = new float[A]; var floS = new float[A];
            {
                int rad = Mathf.Max(2, (int)(u0 * 4f));
                float sumC = 0f, sumF = 0f; int cnt = 0;
                for (int x = -rad; x < A + rad; x++)
                {
                    int add = x + rad, rem = x - rad - 1;
                    if (add >= 0 && add < A) { sumC += ceil[add]; sumF += flo[add]; cnt++; }
                    if (rem >= 0 && rem < A) { sumC -= ceil[rem]; sumF -= flo[rem]; cnt--; }
                    if (x >= 0 && x < A && cnt > 0) { ceilS[x] = sumC / cnt; floS[x] = sumF / cnt; }
                }
            }
            //  출구 — 길 끝 (가로: 오른쪽 끝 · 세로: 위 끝), 굴 가운데 높이
            float ex = A - 1, ey = (ceil[A - 1] + flo[A - 1]) * 0.5f;
            float lightR = u0 * (5f + light * 16f);
            float lightA = 0.25f + 0.75f * light;

            Color ink = InkCol;
            //  🔴 굴 속은 **아주 어둡게** 시작한다 (사장님: "엄청 어두운 상태로 시작이 맞는듯")
            Color inDeep = new Color32(0x02, 0x03, 0x04, 0xff), inMid = new Color32(0x08, 0x0b, 0x0d, 0xff);
            Color inEnd = Color.Lerp(new Color32(0x10, 0x15, 0x18, 0xff), new Color32(0x4a, 0x55, 0x5a, 0xff), light);
            Color rockTop = new Color32(0x15, 0x1b, 0x1f, 0xff), rockBot = new Color32(0x18, 0x1f, 0x23, 0xff);
            Color lip = new Color32(0x2a, 0x33, 0x38, 0xff);
            Color warm = new Color(1f, 0.95f, 0.84f);
            float inkW = Mathf.Max(1.5f, u0 * 0.14f);
            float far = u0 * 9f;                      // 이만큼 멀어지면 바위가 거의 까맣다

            var px = new Color32[W * H];
            for (int a = 0; a < A; a++)
            {
                float yc = ceil[a], yf = flo[a];
                //  기울기만큼 거리를 맞춘다 (세로 거리로 재면 비탈에서 테가 얇고 거칠다)
                float sc0 = a + 1 < A ? ceil[a + 1] - ceil[a] : (a > 0 ? ceil[a] - ceil[a - 1] : 0f);
                float sf0 = a + 1 < A ? flo[a + 1] - flo[a] : (a > 0 ? flo[a] - flo[a - 1] : 0f);
                float kc = 1f / Mathf.Sqrt(1f + sc0 * sc0), kf = 1f / Mathf.Sqrt(1f + sf0 * sf0);
                float tt = Mathf.Clamp01(a / (float)A);
                Color inside = tt < 0.7f ? Color.Lerp(inDeep, inMid, tt / 0.7f) : Color.Lerp(inMid, inEnd, (tt - 0.7f) / 0.3f);
                for (int b = 0; b < B; b++)
                {
                    float dC = (b - yc) * kc, dF = (yf - b) * kf;
                    Color c;
                    float glowIn = 0f;
                    if (dC > 0f && dF > 0f)
                    {
                        c = inside;
                        //  출구 빛 — **굴 안에만**
                        float dx = a - ex, dy = b - ey;
                        float g = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / lightR);
                        glowIn = g * g * lightA;
                    }
                    else
                    {
                        bool top = dC <= 0f;
                        float out0 = top ? -dC : -dF;
                        float outS = top ? (ceilS[a] - b) : (b - floS[a]);   // 편 벽에서 잰 거리 (어두워지기용)
                        c = top ? rockTop : rockBot;
                        float n = Mathf.Sin(a * 0.013f + b * 0.009f + _menuCh) * Mathf.Sin(a * 0.006f - b * 0.015f + 2.1f);
                        c *= 1f + 0.05f * n;
                        //  바닥 윗면 — 굴에 닿는 얇은 턱 (부드럽게 사라진다)
                        if (!top) c = Color.Lerp(c, lip, Mathf.Clamp01(1f - out0 / (u0 * 0.35f)) * 0.85f);
                        //  🔴 굴에서 멀어질수록 어둡게 — 화면 구석은 거의 까맣다
                        float fade = Mathf.Clamp01(Mathf.Max(0f, outS) / far);
                        c *= Mathf.Lerp(1f, 0.18f, fade * fade * (3f - 2f * fade));
                        //  출구 가까운 바위 가장자리만 살짝 비친다
                        float dx = a - ex, dy = b - ey;
                        float g = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / (lightR * 0.8f));
                        glowIn = g * g * lightA * 0.35f * Mathf.Clamp01(1f - out0 / (u0 * 1.5f));
                    }
                    //  검은 테 — 1px 남짓 부드럽게
                    float ed = Mathf.Min(Mathf.Abs(dC), Mathf.Abs(dF));
                    float ik = Mathf.Clamp01((ed - (inkW - 0.8f)) / 1.6f);
                    c = Color.Lerp(ink, c, ik);
                    c = Color.Lerp(c, warm, glowIn);
                    c.a = 1f;
                    int PX, PY;
                    if (tall) { PX = b; PY = a; }
                    else { PX = a; PY = H - 1 - b; }
                    if (PX >= 0 && PX < W && PY >= 0 && PY < H) px[PY * W + PX] = c;
                }
            }
            //  열쇠마다 새 그림 (기억해 둔 것을 덮어쓰지 않게) · 오래된 것부터 버린다
            _tunTex = new Texture2D(W, H, TextureFormat.RGBA32, false)
                      { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            _tunTex.SetPixels32(px);
            _tunTex.Apply();
            _tunKey = key;
            _tunCache[key] = _tunTex; _tunOrder.Add(key);
            while (_tunOrder.Count > TunKeep)
            {
                string old = _tunOrder[0]; _tunOrder.RemoveAt(0);
                if (_tunCache.TryGetValue(old, out var t) && t != null && t != _tunTex) Destroy(t);
                _tunCache.Remove(old);
            }
            return _tunTex;
        }
    }
}
