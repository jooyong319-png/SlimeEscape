using System.Collections.Generic;
using UnityEngine;

namespace SlimeEscape
{
    //  🔴 SnakeController 의 한 조각 (partial). 판 고르기의 **동굴 터널 배경** (2026-10-18 사장님 시안 D + 그림).
    //     판 고르기 = 바위 선반 계단. 그 계단에 **바짝 붙은 좁은 굴**이 오른쪽 위 출구 빛까지 이어진다.
    //     사장님 그림: 천장 · 바닥(빨간 선)이 계단을 그대로 따라간다 — "스테이지에 딱 붙어서 굴을 가는 느낌".
    //     ⛔ 시안의 **뾰족한 삼각형 고드름은 쓰지 않는다** (사장님: "실 게임에 넣을땐 삼각형 저렇게 하지말구").
    //        벽은 둥글게 불룩한 바위 덩어리로만 — 판 · 로비의 말랑한 그림체와 맞춘다.
    //     매 프레임 칠하지 않는다 — 화면 크기 · 굴 · 쪽이 바뀔 때만 한 장 굽는다.
    public partial class SnakeController
    {
        Texture2D _tunTex;
        string _tunKey;

        /// <summary>
        /// 터널 배경 한 장. path = 선반 자리(화면 좌표, 아래에서 위로 가는 순서), up/down = 천장 · 바닥이
        /// 선반에서 떨어진 거리(화면 px), light = 출구 빛 세기 0~1 (깊은 굴 0 → 마지막 굴 1).
        /// 세로 화면이면 굴이 **아래에서 위로** 간다 (왼쪽 벽 = 천장 자리, 오른쪽 벽 = 바닥 자리).
        /// </summary>
        Texture2D TunnelTex(int w, int h, IList<Vector2> path, float up, float down, float light, bool tall, string key)
        {
            if (_tunTex != null && _tunKey == key) return _tunTex;
            //  너무 크면 줄여 굽는다 (그리는 쪽이 늘인다) — 1280 이면 충분히 매끄럽다
            float sc = Mathf.Min(1f, 1280f / Mathf.Max(w, h));
            int W = Mathf.Max(8, Mathf.RoundToInt(w * sc)), H = Mathf.Max(8, Mathf.RoundToInt(h * sc));
            //  세로면 축을 바꿔 가로처럼 굽는다: along = 위로 간 거리, across = x
            int A = tall ? H : W, B = tall ? W : H;
            var P = new List<Vector2>();
            foreach (var p in path) P.Add(tall ? new Vector2((h - p.y) * sc, p.x * sc) : new Vector2(p.x * sc, p.y * sc));
            up *= sc; down *= sc;
            //  지그재그를 편다 (이웃 평균) · 양 끝을 화면 밖까지 늘린다
            var C = new List<Vector2>();
            for (int i = 0; i < P.Count; i++)
            {
                var a = P[Mathf.Max(0, i - 1)]; var c = P[Mathf.Min(P.Count - 1, i + 1)];
                C.Add(new Vector2(P[i].x, (a.y + P[i].y * 2f + c.y) * 0.25f));
            }
            if (C.Count == 1) C.Add(C[0] + new Vector2(A * 0.2f, -B * 0.1f));
            var d0 = C[0] - C[1]; var dn = C[C.Count - 1] - C[C.Count - 2];
            C.Insert(0, C[0] + d0 * 1.6f + new Vector2(-A, 0) * 0f);
            C.Add(C[C.Count - 1] + dn * 2.2f);
            //  화면 끝까지 닿게 한 번 더
            C.Insert(0, new Vector2(-A * 0.2f, C[0].y + (C[0].y - C[1].y) * 0.0f));
            C.Add(new Vector2(A * 1.2f, C[C.Count - 1].y + Mathf.Min(0f, dn.y) * 1.5f));

            float u0 = Mathf.Max(A, B) / 48f;            // 시안의 s (화면 폭 기준 한 칸)
            //  둥근 혹 — 천장은 아래로, 바닥은 위로 불룩. 반타원이라 끝이 뾰족하지 않다
            var rng = new System.Random(_menuCh * 131 + 7);
            int nb = Mathf.Max(6, A / Mathf.Max(8, (int)(u0 * 3.2f)));
            var cx = new float[nb]; var cw = new float[nb]; var ca = new float[nb];
            var fx = new float[nb]; var fw = new float[nb]; var fa = new float[nb];
            for (int i = 0; i < nb; i++)
            {
                cx[i] = (i + (float)rng.NextDouble()) / nb * A; cw[i] = u0 * (1.0f + (float)rng.NextDouble() * 1.4f); ca[i] = u0 * (0.3f + (float)rng.NextDouble() * 0.9f);
                fx[i] = (i + (float)rng.NextDouble()) / nb * A; fw[i] = u0 * (1.2f + (float)rng.NextDouble() * 1.6f); fa[i] = u0 * (0.2f + (float)rng.NextDouble() * 0.5f);
            }
            var ceil = new float[A]; var flo = new float[A]; var mid = new float[A];
            int seg = 0;
            for (int x = 0; x < A; x++)
            {
                while (seg + 2 < C.Count && x > C[seg + 1].x) seg++;
                var p0 = C[seg]; var p1 = C[seg + 1];
                float t = Mathf.Clamp01((x - p0.x) / Mathf.Max(1f, p1.x - p0.x));
                float e = t * t * (3f - 2f * t);
                float cy = Mathf.Lerp(p0.y, p1.y, e);
                float wave = Mathf.Sin(x * 0.011f + _menuCh) * u0 * 0.35f + Mathf.Sin(x * 0.027f + 1.7f) * u0 * 0.2f;
                float bc = 0f, bf = 0f;
                for (int i = 0; i < nb; i++)
                {
                    float dc = (x - cx[i]) / cw[i]; if (dc > -1f && dc < 1f) bc = Mathf.Max(bc, ca[i] * Mathf.Sqrt(1f - dc * dc));
                    float df = (x - fx[i]) / fw[i]; if (df > -1f && df < 1f) bf = Mathf.Max(bf, fa[i] * Mathf.Sqrt(1f - df * df));
                }
                mid[x] = cy;
                ceil[x] = cy - up + wave + bc;
                flo[x] = cy + down + wave * 0.6f - bf;
            }
            //  출구 — 길 끝 (가로: 오른쪽 끝 · 세로: 위 끝)
            float ex = A - 1, ey = mid[A - 1] - u0 * 0.8f;
            float lightR = u0 * (3.2f + light * 5f) * 3.6f;

            var bg = BgCol;
            Color32 ink = InkCol;
            Color inDeep = new Color32(0x04, 0x05, 0x06, 0xff), inMid = new Color32(0x0e, 0x13, 0x16, 0xff);
            Color inEnd = Color.Lerp(new Color32(0x1c, 0x25, 0x2b, 0xff), new Color32(0x6a, 0x77, 0x7c, 0xff), light);
            //  ⚠️ 시안 색(#1f282d)으로는 출구 빛을 받아 **뿌옇게** 떴다 (10-18 화면) — 더 어둡게
            Color rockTop = new Color32(0x15, 0x1b, 0x1f, 0xff), rockBot = new Color32(0x19, 0x20, 0x24, 0xff);
            Color lip = new Color32(0x3a, 0x46, 0x4c, 0xff);
            Color warm = new Color(1f, 0.96f, 0.86f);
            float inkW = Mathf.Max(1.5f, u0 * 0.16f);

            var px = new Color32[W * H];
            for (int b = 0; b < B; b++)
                for (int a = 0; a < A; a++)
                {
                    float yc = ceil[a], yf = flo[a];
                    //  기울기만큼 테 두께를 맞춘다 (세로 거리로 재면 비탈에서 얇아진다)
                    float sl = a + 1 < A ? (ceil[a + 1] - ceil[a]) : 0f;
                    float kc = 1f / Mathf.Sqrt(1f + sl * sl);
                    float sl2 = a + 1 < A ? (flo[a + 1] - flo[a]) : 0f;
                    float kf = 1f / Mathf.Sqrt(1f + sl2 * sl2);
                    float dC = (b - yc) * kc, dF = (yf - b) * kf;
                    Color c;
                    if (dC > 0f && dF > 0f)
                    {
                        //  굴 속 — 깊은 쪽(시작)은 어둡고 출구 쪽은 밝다
                        float tt = Mathf.Clamp01(a / (float)A);
                        c = tt < 0.65f ? Color.Lerp(inDeep, inMid, tt / 0.65f) : Color.Lerp(inMid, inEnd, (tt - 0.65f) / 0.35f);
                    }
                    else
                    {
                        bool top = dC <= 0f;
                        c = top ? rockTop : rockBot;
                        //  바위 속 덩어리 무늬 — 낮은 주파수 둘을 겹쳐 얼룩
                        float n = Mathf.Sin(a * 0.021f + b * 0.013f + _menuCh) * Mathf.Sin(a * 0.009f - b * 0.024f + 2.1f);
                        c *= 1f + 0.10f * Mathf.Clamp(n * 2f, -1f, 1f);
                        //  바닥 윗면 — 밝은 턱 (로비 선반 윗면과 같은 색)
                        if (!top && -dF < u0 * 0.30f) c = Color.Lerp(c, lip, 0.9f);
                    }
                    //  검은 테
                    float ed = Mathf.Min(Mathf.Abs(dC), Mathf.Abs(dF));
                    if (ed < inkW) c = Color.Lerp(ink, c, Mathf.Clamp01(ed - inkW + 1f));
                    //  출구 빛 — 굴 벽까지 은은히
                    float dx = a - ex, dy = b - ey;
                    float dl = Mathf.Sqrt(dx * dx + dy * dy);
                    float g = Mathf.Clamp01(1f - dl / lightR);
                    g = g * g * (0.55f + 0.45f * light);
                    float g2 = Mathf.Clamp01(1f - dl / (Mathf.Max(A, B) * 0.5f)) * 0.07f;
                    c = Color.Lerp(c, warm, Mathf.Clamp01(g * 1.1f + g2));
                    c.a = 1f;
                    int X, Y;
                    if (tall) { X = b; Y = a; }               // across = x, along = 위로 (아래가 0)
                    else { X = a; Y = H - 1 - b; }            // 텍스처는 아래 줄이 0
                    if (X >= 0 && X < W && Y >= 0 && Y < H) px[Y * W + X] = c;
                }
            if (_tunTex == null || _tunTex.width != W || _tunTex.height != H)
            {
                if (_tunTex != null) Destroy(_tunTex);
                _tunTex = new Texture2D(W, H, TextureFormat.RGBA32, false)
                          { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            }
            _tunTex.SetPixels32(px);
            _tunTex.Apply();
            _tunKey = key;
            return _tunTex;
        }
    }
}
