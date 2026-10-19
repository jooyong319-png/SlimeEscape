using System.Collections.Generic;
using UnityEngine;

namespace SlimeEscape
{
    //  🔴 SnakeController 의 한 조각 (partial). **로비 뒷배경 = 굴 속 넓은 방** (2026-10-18 사장님 시안 A).
    //     둥근 바위 천장 · 양 벽 · 바닥이 화면을 둘러싸고, 천장에 매달린 둥근 바위 방울에서
    //     **물이 똑똑 떨어진다** (사장님: "약간 물이 똑똑 떨어지는 느낌").
    //     그림체는 판 고르기 굴(MenuTunnel)과 같다 — 둥근 혹 · 검은 테 · 삼각형 없음 · 굴에서 멀수록 어둡다.
    //     ⛔ 옛 로비 배경(CaveBackdrop 흐린 덩어리)은 여기서 안 쓴다.
    //     방 그림은 화면 크기가 바뀔 때만 한 장 굽고, 물방울만 매 프레임 그린다.
    public partial class SnakeController
    {
        Texture2D _roomTex;
        string _roomKey;
        Color _roomDemoCol = new Color(0.06f, 0.08f, 0.09f, 1f);   // 시범 판 카메라 바탕 — 방 속 그 자리 색
        readonly List<Vector2> _dripSrc = new List<Vector2>();       // 물방울이 맺히는 자리 (화면 좌표)
        float[] _roomFloor;                                          // 화면 x 마다 바닥 높이 (화면 좌표)
        readonly int[] _dripCycle = new int[16];

        static float RoomBumps(float x, float[] bx, float[] bw, float[] ba)
        {
            float v = 0f;
            for (int i = 0; i < bx.Length; i++)
            {
                float d = (x - bx[i]) / bw[i];
                if (d <= -1f || d >= 1f) continue;
                float k = Mathf.Cos(d * Mathf.PI * 0.5f);
                v += ba[i] * k * k;
            }
            return v;
        }

        static void RoomBumpSet(System.Random r, int n, float len, float wMul, float amp, out float[] bx, out float[] bw, out float[] ba)
        {
            bx = new float[n]; bw = new float[n]; ba = new float[n];
            for (int i = 0; i < n; i++)
            {
                bx[i] = (i + (float)r.NextDouble()) / n * len;
                bw[i] = (0.6f + (float)r.NextDouble() * 1.1f) * len / n * wMul;
                ba[i] = (0.4f + (float)r.NextDouble()) * amp;
            }
        }

        /// 방 그림 한 장 (화면 크기마다 한 번). demo = 시범 판 자리 (그 가운데 색을 카메라 바탕으로 쓴다)
        Texture2D LobbyRoomTex(int w, int h, Rect demo)
        {
            string key = w + "x" + h;
            if (_roomTex != null && _roomKey == key) return _roomTex;
            float sc = Mathf.Min(1f, 1024f / Mathf.Max(w, h));   // (10-20 루프 40) 2048 → 1024: 1920x1080 에서 굽는 데 0.4~0.6초(쪽 넘길 때마다 멈칫). 부드러운 그림이라 늘려 그려도 티가 안 난다
            int W = Mathf.Max(8, Mathf.RoundToInt(w * sc)), H = Mathf.Max(8, Mathf.RoundToInt(h * sc));
            float s = Mathf.Max(W, H) / 48f;
            var rng = new System.Random(4);
            RoomBumpSet(rng, 14, W, 1.4f, s * 1.3f, out var cbx, out var cbw, out var cba);
            RoomBumpSet(rng, 12, W, 1.4f, s * 0.7f, out var fbx, out var fbw, out var fba);
            RoomBumpSet(rng, 8, H, 1.4f, s * 1.0f, out var lbx, out var lbw, out var lba);
            RoomBumpSet(rng, 8, H, 1.4f, s * 1.0f, out var rbx, out var rbw, out var rba);
            var ceil = new float[W]; var flo = new float[W]; var wl = new float[H]; var wr = new float[H];
            for (int x = 0; x < W; x++)
            {
                float t = x / (float)W;
                ceil[x] = H * 0.07f - Mathf.Sin(t * Mathf.PI) * H * 0.02f + RoomBumps(x, cbx, cbw, cba);
                flo[x] = H * 0.955f - Mathf.Sin(t * Mathf.PI * 1.3f) * H * 0.015f - RoomBumps(x, fbx, fbw, fba);
            }
            for (int y = 0; y < H; y++) { wl[y] = W * 0.035f + RoomBumps(y, lbx, lbw, lba); wr[y] = W * 0.965f - RoomBumps(y, rbx, rbw, rba); }
            //  천장이 **아래로 볼록 늘어진 혹** — 물이 그 끝에서 맺힌다.
            //  ⚠️ 처음엔 천장 밑에 따로 그린 타원(둘레 전체에 테)이라 **천장과 따로 노는 동그라미**로 보였다 (10-18 사장님: "동그란거 좀 어색해").
            //     천장 줄 자체를 좁게 끌어내려 한 덩어리로 — 테는 바깥 윤곽에만 남는다
            var tips = new List<Vector2>();   // 혹 끝 (그림 화소)
            var ceil0 = (float[])ceil.Clone(); // 혹 전 천장 — 바위 어둡기는 이걸로 잰다 (혹 위로 세로 줄이 생겼다)
            for (int i = 0; i < 8; i++)
            {
                float x = W * 0.07f + i * W * 0.12f + ((float)rng.NextDouble() - 0.5f) * s * 2f;
                float len = s * (0.7f + (float)rng.NextDouble() * 0.8f), hw = s * (0.55f + (float)rng.NextDouble() * 0.35f);
                int x0 = Mathf.Max(0, (int)(x - hw)), x1 = Mathf.Min(W - 1, (int)(x + hw));
                for (int xi = x0; xi <= x1; xi++)
                {
                    float d = (xi - x) / hw;
                    //  끝이 둥근 늘어짐 — cos 를 0.8 제곱 (끝은 둥글고 뿌리는 천장에 부드럽게 붙는다)
                    float k = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(d * Mathf.PI * 0.5f)), 0.8f);
                    ceil[xi] += len * k;
                }
                int xc = Mathf.Clamp((int)x, 0, W - 1);
                tips.Add(new Vector2(x, ceil[xc]));
            }

            Color inC = new Color32(0x14, 0x1a, 0x1d, 0xff), inE = new Color32(0x07, 0x09, 0x0b, 0xff);
            Color rockA = new Color32(0x15, 0x1b, 0x1f, 0xff), rockB = new Color32(0x19, 0x1f, 0x23, 0xff);
            Color lip = new Color32(0x2a, 0x33, 0x38, 0xff);
            Color ink = InkCol;
            float inkW = Mathf.Max(1.5f, s * 0.15f);
            //  ⚠️ 방 안은 **한 색**이다. 가운데가 밝은 둥근 빛을 넣었더니 시범 판(따로 찍는 카메라) 바탕색과
            //     어긋나 왼쪽 아래에 **네모 상자**가 드러났다 (10-18 화면). 어둡기는 바위 쪽만 바꾼다
            System.Func<float, float, Color> inside = (px, py) => Color.Lerp(inC, inE, 0.35f);
            var px32 = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                float sl = y + 1 < H ? wl[y + 1] - wl[y] : 0f, sr = y + 1 < H ? wr[y + 1] - wr[y] : 0f;
                float kl = 1f / Mathf.Sqrt(1f + sl * sl), kr = 1f / Mathf.Sqrt(1f + sr * sr);
                for (int x = 0; x < W; x++)
                {
                    float scl = x + 1 < W ? ceil[x + 1] - ceil[x] : 0f, sfl = x + 1 < W ? flo[x + 1] - flo[x] : 0f;
                    float dC = (y - ceil[x]) / Mathf.Sqrt(1f + scl * scl);
                    float dF = (flo[x] - y) / Mathf.Sqrt(1f + sfl * sfl);
                    float dL = (x - wl[y]) * kl, dR = (wr[y] - x) * kr;
                    float dIn = Mathf.Min(Mathf.Min(dC, dF), Mathf.Min(dL, dR));
                    Color c;
                    if (dIn > 0f) c = inside(x, y);
                    else
                    {
                        bool isFloor = dF <= 0f && dF <= Mathf.Min(dC, Mathf.Min(dL, dR));
                        c = isFloor ? rockB : rockA;
                        float n = Mathf.Sin(x * 0.013f + y * 0.009f) * Mathf.Sin(x * 0.006f - y * 0.015f + 2.1f);
                        c *= 1f + 0.05f * n;
                        if (isFloor) c = Color.Lerp(c, lip, Mathf.Clamp01(1f + dF / (s * 0.35f)) * 0.85f);
                        float dC0 = y - ceil0[x];
                        //  혹 위쪽 바위는 **혹 전 천장**에서만 잰다 (혹 옆면 기울기 보정이 섞이면 세로 줄이 졌다)
                        float dTop = dC0 <= 0f ? dC0 : Mathf.Max(dC, 0f);
                        float out0 = -Mathf.Min(Mathf.Min(dTop, dF), Mathf.Min(dL, dR));
                        float fade = Mathf.Clamp01(out0 / (s * 6f));
                        c *= Mathf.Lerp(1f, 0.35f, fade * fade * (3f - 2f * fade));
                    }
                    float ed = Mathf.Abs(dIn);
                    c = Color.Lerp(ink, c, Mathf.Clamp01((ed - (inkW - 0.8f)) / 1.6f));
                    //  가장자리 바위는 어둡게 (비네트) — 방 안은 안 건드린다
                    if (dIn <= 0f)
                    {
                        float vx = (x - W * 0.5f) / W, vy = (y - H * 0.5f) / W;
                        float vd = Mathf.Clamp01((Mathf.Sqrt(vx * vx + vy * vy) - 0.30f) / 0.45f);
                        c *= 1f - 0.55f * vd * vd;
                    }
                    c.a = 1f;
                    px32[(H - 1 - y) * W + x] = c;
                }
            }
            if (_roomTex == null || _roomTex.width != W || _roomTex.height != H)
            {
                if (_roomTex != null) Destroy(_roomTex);
                _roomTex = new Texture2D(W, H, TextureFormat.RGBA32, false)
                           { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            }
            _roomTex.SetPixels32(px32);
            _roomTex.Apply();
            _roomKey = key;
            //  화면 좌표로 넘길 것들
            _roomFloor = new float[Mathf.Max(1, w)];
            for (int x = 0; x < _roomFloor.Length; x++) _roomFloor[x] = flo[Mathf.Clamp((int)(x * sc), 0, W - 1)] / sc;
            _dripSrc.Clear();
            //  ⚠️ 시범 판(왼쪽 아래 카메라 자리) 위로 떨어지면 그 위에 IMGUI 가 덮여 어색하다 — 그 위는 뺀다
            foreach (var k in tips)
            {
                var p = new Vector2(k.x / sc, (k.y - 1f) / sc);
                if (p.x > demo.xMin - 6f && p.x < demo.xMax + 6f) continue;
                _dripSrc.Add(p);
            }
            {
                var dc = inside(demo.center.x * sc, demo.center.y * sc); dc.a = 1f;
                _roomDemoCol = dc;
            }
            return _roomTex;
        }

        /// <summary>
        /// 🔴 물방울 — 천장 방울에 맺혔다가(1.4초) 떨어져 바닥(또는 로비 선반 윗면)에 닿으면 작게 튄다 + 아주 작은 "똑".
        /// 자리마다 박자가 다르다 (3~6.7초). 로고 · 메뉴보다 **뒤**에 그린다 (TitleStage 안).
        /// </summary>
        void LobbyDrips(float w, float h)
        {
            if (_roomFloor == null || _dripSrc.Count == 0) return;
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            float now = Time.unscaledTime;
            float r = Mathf.Max(3f, Mathf.Min(w, h) * 0.0085f);
            float g = h * 2.4f;                                   // 떨어지는 빠르기 (화면 높이 / 초²)
            var water = new Color(0.82f, 0.90f, 0.96f, 0.95f);
            var disc = PixelSprites.Disc().texture;
            float th = Mathf.Max(10f, Mathf.Min(w, h) * 0.032f);
            for (int i = 0; i < _dripSrc.Count && i < _dripCycle.Length; i++)
            {
                var src = _dripSrc[i];
                float period = 3.0f + Hash(i * 17 + 5) * 3.7f;
                float tt = now + Hash(i * 31 + 2) * period;
                int cyc = Mathf.FloorToInt(tt / period);
                float t = tt - cyc * period;
                //  닿는 자리 — 로비 선반이 그 아래 있으면 선반 윗면, 아니면 바닥
                int xi = Mathf.Clamp((int)src.x, 0, _roomFloor.Length - 1);
                float land = _roomFloor[xi] - 2f;
                foreach (var L in _ledgesOn)
                    if (src.x >= L.x * w && src.x <= L.y * w && L.z * h > src.y && L.z * h < land) land = L.z * h - th * 0.25f;
                const float form = 1.4f;
                float fallT = Mathf.Sqrt(2f * Mathf.Max(1f, land - src.y) / g);
                if (t < form)
                {
                    //  맺힌다 — 천천히 부풀며 아래로 늘어진다
                    float u = t / form;
                    float rr = r * (0.3f + 0.7f * u);
                    var dr = new Rect(src.x - rr * 0.8f, src.y - rr * 0.4f, rr * 1.6f, rr * (1.6f + 0.6f * u));
                    InkRing(dr, disc, 0.8f);
                    Shape(dr, water, disc);
                }
                else if (t < form + fallT)
                {
                    float ft = t - form;
                    float y = src.y + 0.5f * g * ft * ft;
                    var dr = new Rect(src.x - r * 0.75f, y - r, r * 1.5f, r * 2.3f);
                    InkRing(dr, disc, 0.8f);
                    Shape(dr, water, disc);
                }
                else
                {
                    float st = t - form - fallT;
                    if (_dripCycle[i] != cyc)
                    {
                        _dripCycle[i] = cyc;
                        if (_title) Play(Sfx.Drip, 0.30f, 0.9f + Hash(i * 7 + cyc) * 0.3f);
                    }
                    //  ⚠️ (10-18 루프 4) 처음 크기로는 튀는 게 점 두 개라 거의 안 보였다 — 크게 · 밝게 · 조금 길게
                    const float spl = 0.55f;
                    if (st < spl)
                    {
                        float u = st / spl;
                        float e = 1f - (1f - u) * (1f - u);          // 빨리 퍼졌다 느려진다
                        //  닿는 순간 반짝
                        if (u < 0.25f)
                        {
                            float fl = 1f - u / 0.25f;
                            Shape(new Rect(src.x - r * 3f, land - r * 2.2f, r * 6f, r * 3f), new Color(0.85f, 0.93f, 1f, 0.22f * fl), PixelSprites.Halo().texture);
                        }
                        //  납작하게 퍼지는 물 자국 (테 포함)
                        var pc = water; pc.a = 0.85f * (1f - u);
                        float pw = r * (2.2f + 7f * e);
                        var pr = new Rect(src.x - pw * 0.5f + (Hash(i * 97 + cyc * 13 + 5) - 0.5f) * r * 2f, land - r * 0.45f, pw, r * 0.9f);   // 자국도 늘 가운데면 "입"처럼 보였다
                        //  ⚠️ 튀는 작은 방울 · 자국에 검은 테를 두르면 테가 방울보다 굵어 **작은 얼굴**처럼 보였다 — 테 없이
                        Shape(pr, pc, disc);
                        //  튀는 방울 — ⚠️ (10-18 루프 13) 좌우 대칭 넷이 늘 같은 자리라 물 자국과 함께 **우는 얼굴**처럼 읽혔다.
                        //     튈 때마다 개수(3~5) · 방향 · 높이 · 크기를 흩뜨린다 (방울 자리 · 회차로 정해서 한 번 튈 동안은 그대로)
                        int seedS = i * 97 + cyc * 13;
                        int cnt = 3 + (int)(Hash(seedS) * 2.99f);
                        for (int q = 0; q < cnt; q++)
                        {
                            float hq = Hash(seedS + q * 7 + 1), hq2 = Hash(seedS + q * 11 + 3);
                            int sd = hq < 0.5f ? -1 : 1;
                            float hi = 0.45f + hq2 * 0.75f, far = 2.2f + Hash(seedS + q * 5 + 2) * 4.5f;
                            float bx = src.x + sd * e * r * far, by = land - Mathf.Sin(u * Mathf.PI) * r * 5.2f * hi;
                            float bs = r * (0.55f + hq2 * 0.6f) * (1f - u * 0.5f);
                            var bc = water; bc.a = (1f - u * u);
                            var br = new Rect(bx - bs * 0.5f, by - bs * 0.5f, bs, bs);
                            Shape(br, bc, disc);
                        }
                    }
                }
            }
        }
    }
}
