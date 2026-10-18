using System.Collections.Generic;
using UnityEngine;

namespace SlimeEscape
{
    //  🔴 SnakeController 의 한 조각 (partial). **엔딩 「굴 밖으로」** (2026-10-18 사장님 시안 A).
    //     굴 끝에서 밖의 빛이 쏟아지고, 슬라임이 앞장서서 구한 친구들과 줄지어 빛 속으로 걸어 나간다.
    //     축하 글자는 띄우지 않는다 — 그림으로 끝낸다 (문구 규칙). 위에 작게 구한 친구 수 · 별 수만.
    //     아무 키나 누르면 친구 시험용 **기록 표**(옛 엔딩)로 넘어간다 — 시험이 끝나면 빼면 된다.
    public partial class SnakeController
    {
        float _endAt = -1f;        // 엔딩이 처음 그려진 시각
        bool _endTable;            // 기록 표로 넘어갔나
        Texture2D _endTex;
        string _endKey;
        float[] _endFloor;         // 화면 x 마다 바닥 높이

        const float EndWalk = 7.5f;      // 다 걸어 나가는 데 걸리는 시간

        /// 굴 끝 · 출구 빛 배경 (화면 크기마다 한 장)
        Texture2D EndingTex(int w, int h)
        {
            string key = w + "x" + h;
            if (_endTex != null && _endKey == key) return _endTex;
            float sc = Mathf.Min(1f, 1600f / Mathf.Max(w, h));
            int W = Mathf.Max(8, Mathf.RoundToInt(w * sc)), H = Mathf.Max(8, Mathf.RoundToInt(h * sc));
            float s = Mathf.Max(W, H) / 48f;
            var rng = new System.Random(21);
            RoomBumpSet(rng, 12, W, 1.4f, s * 1.0f, out var cbx, out var cbw, out var cba);
            RoomBumpSet(rng, 10, W, 1.4f, s * 0.5f, out var fbx, out var fbw, out var fba);
            var ceil = new float[W]; var flo = new float[W];
            for (int x = 0; x < W; x++)
            {
                float t = x / (float)W;
                //  천장은 출구 쪽으로 들려 올라가 화면 밖으로 열린다 · 바닥은 조금 내려간다
                ceil[x] = H * (0.30f - 0.48f * Mathf.Pow(t, 2.2f)) + RoomBumps(x, cbx, cbw, cba);
                flo[x] = H * (0.78f + 0.08f * t * t) - RoomBumps(x, fbx, fbw, fba);
            }
            float ex = W * 0.96f, ey = H * 0.52f;
            Color inDeep = new Color32(0x05, 0x06, 0x08, 0xff), rockA = new Color32(0x15, 0x1b, 0x1f, 0xff), rockB = new Color32(0x1a, 0x21, 0x25, 0xff);
            Color lip = new Color32(0x2c, 0x36, 0x3b, 0xff), warm = new Color(1f, 0.97f, 0.90f), sky = new Color(0.95f, 0.92f, 0.84f);
            Color ink = InkCol;
            float inkW = Mathf.Max(1.5f, s * 0.15f);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float scl = x + 1 < W ? ceil[x + 1] - ceil[x] : 0f, sfl = x + 1 < W ? flo[x + 1] - flo[x] : 0f;
                    float dC = (y - ceil[x]) / Mathf.Sqrt(1f + scl * scl), dF = (flo[x] - y) / Mathf.Sqrt(1f + sfl * sfl);
                    float dIn = Mathf.Min(dC, dF);
                    float dx = (x - ex) / W, dy = (y - ey) / W;
                    float dl = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c;
                    if (dIn > 0f)
                    {
                        //  굴 속 — 깊은 왼쪽은 까맣고 출구로 갈수록 빛에 잠긴다
                        float g = Mathf.Clamp01(1f - dl / 0.75f);
                        c = Color.Lerp(inDeep, sky, Mathf.Pow(g, 1.8f));
                    }
                    else
                    {
                        bool isFloor = dF <= dC;
                        c = isFloor ? rockB : rockA;
                        if (isFloor) c = Color.Lerp(c, lip, Mathf.Clamp01(1f + dF / (s * 0.35f)) * 0.85f);
                        float out0 = -dIn;
                        float fade = Mathf.Clamp01(out0 / (s * 6f));
                        c *= Mathf.Lerp(1f, 0.4f, fade);
                        //  바위도 출구 쪽은 빛을 받는다
                        float g = Mathf.Clamp01(1f - dl / 0.55f);
                        c = Color.Lerp(c, warm, g * g * 0.55f);
                    }
                    c = Color.Lerp(ink, c, Mathf.Clamp01((Mathf.Abs(dIn) - (inkW - 0.8f)) / 1.6f));
                    //  출구 빛 — 가장 밝은 곳
                    float gl = Mathf.Clamp01(1f - dl / 0.32f);
                    c = Color.Lerp(c, warm, gl * gl);
                    c.a = 1f;
                    px[(H - 1 - y) * W + x] = c;
                }
            if (_endTex == null || _endTex.width != W || _endTex.height != H)
            {
                if (_endTex != null) Destroy(_endTex);
                _endTex = new Texture2D(W, H, TextureFormat.RGBA32, false)
                          { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            }
            _endTex.SetPixels32(px);
            _endTex.Apply();
            _endKey = key;
            _endFloor = new float[Mathf.Max(1, w)];
            for (int x = 0; x < _endFloor.Length; x++) _endFloor[x] = flo[Mathf.Clamp((int)(x * sc), 0, W - 1)] / sc;
            return _endTex;
        }

        float EndFloorAt(float x)
        {
            if (_endFloor == null || _endFloor.Length == 0) return 0f;
            return _endFloor[Mathf.Clamp((int)x, 0, _endFloor.Length - 1)];
        }

        /// 엔딩 장면. 반환 false = 이번 프레임에 기록 표로 넘어감
        void EndingScene(float w, float h)
        {
            if (_endAt < 0f) _endAt = Time.unscaledTime;
            float t = Time.unscaledTime - _endAt;
            GUI.DrawTexture(new Rect(0, 0, w, h), EndingTex((int)w, (int)h));

            //  누르면 기록 표 (걸어 나가는 걸 조금은 보게 1.5초 뒤부터)
            var ev = Event.current;
            if (t > 1.5f && ev != null && (ev.type == EventType.MouseDown || ev.type == EventType.KeyDown) && ev.keyCode != KeyCode.R)
            { _endTable = true; ev.Use(); return; }
            if (ev != null && ev.type != EventType.Repaint) return;

            int n = RescuedCount();
            int shown = Mathf.Min(n, 10);
            float R = Mathf.Clamp(Mathf.Min(w, h) * 0.034f, 12f, 40f);
            float gap = R * 2.6f;
            //  줄 전체가 왼쪽 밖에서 들어와 오른쪽 출구 빛 속으로 — 맨 앞이 슬라임
            float lead = Mathf.Lerp(-w * 0.10f, w * 1.10f, Mathf.Clamp01(t / EndWalk));
            float slimeW = R * 4.2f, slimeH = R * 1.6f;
            //  친구들 (뒤에서부터 그려 앞이 위로)
            for (int i = shown - 1; i >= 0; i--)
            {
                float x = lead - slimeW * 0.6f - (i + 1) * gap;
                if (x < -R * 2f || x > w + R * 2f) continue;
                int li = i < _rescuedIdx.Count ? _rescuedIdx[i] : i;
                var tint = FriendTints[Mathf.Abs(li) % FriendTints.Length];
                string feat = Feats[Mathf.Abs(li * 7 + 3) % Feats.Length];
                float ph = t * 7f + i * 1.3f;
                float hop = Mathf.Abs(Mathf.Sin(ph)) * R * 0.45f;
                float sq = hop < R * 0.05f ? 0.12f : 0f;
                float a = Mathf.Clamp01((w * 1.02f - x) / (w * 0.14f));       // 빛 속으로 사라진다
                PalDraw(x, EndFloorAt(x) + R * 0.05f - hop, R * (1f + i * 0.015f), tint, feat, sq, 1f, false, a, -Mathf.Cos(ph) * 6f);
            }
            //  슬라임 — 맨 앞 (아래가 퍼진 덩어리 + 머리 마름모)
            {
                float x = lead;
                float a = Mathf.Clamp01((w * 1.02f - x) / (w * 0.14f));
                if (x > -slimeW && a > 0.01f)
                {
                    float bob = Mathf.Abs(Mathf.Sin(t * 6f)) * R * 0.18f;
                    var br = new Rect(x - slimeW, EndFloorAt(x - slimeW * 0.5f) - slimeH - bob + R * 0.05f, slimeW, slimeH + bob);
                    var drop = PixelSprites.Drop(PixelSprites.DropLevels - 1).texture;
                    InkRing(br, drop, a);
                    Shape(br, new Color(BodyCol.r, BodyCol.g, BodyCol.b, a), drop);
                    var dr = new Rect(br.xMax - slimeH * 0.75f, br.y + br.height * 0.22f, slimeH * 0.42f, slimeH * 0.58f);
                    Shape(dr, new Color(1f, 1f, 1f, a), PixelSprites.Diamond().texture);
                }
            }
            //  다 나간 뒤 화면이 따뜻한 빛으로 번진다
            if (t > EndWalk - 1f)
            {
                float u = Mathf.Clamp01((t - (EndWalk - 1f)) / 2.2f);
                Tex(new Rect(0, 0, w, h), new Color(1f, 0.97f, 0.90f, 0.85f * u * u * (3f - 2f * u)));
            }

            //  위 가운데 — 구한 친구 수 · 별 수 (축하 글자 없이 숫자만)
            {
                int stars = 0, total = 0;
                foreach (var lv in _set.levels) { stars += Stars(lv); total += 3; }
                var st = new GUIStyle(_sMid) { alignment = TextAnchor.MiddleLeft, fontSize = Px(Mathf.Clamp(h * 0.034f, 14f, 26f)) };
                if (_menuFont != null) st.font = _menuFont;
                string fs = n.ToString(), ss = "★ " + stars;
                float ic = st.fontSize * 1.3f, pad = st.fontSize * 0.9f;
                float fw = st.CalcSize(new GUIContent(fs)).x, sw = StarText(new Rect(), ss, st, Color.white, true, false);
                float pw = pad * 2f + ic + 6f + fw + pad * 1.4f + sw, phh = st.fontSize * 2.0f;
                var pr = new Rect(w * 0.5f - pw * 0.5f, h * 0.05f, pw, phh);
                PillInk(pr, 1f);
                Pill(pr, new Color(BgCol.r, BgCol.g, BgCol.b, 0.94f));
                PalDraw(pr.x + pad + ic * 0.5f, pr.y + phh * 0.5f + ic * 0.45f, ic * 0.5f, FriendTints[0], "leaf", 0f, 1f, false, 1f);
                InkText(new Rect(pr.x + pad + ic + 6f, pr.y, fw + 4f, phh), fs, st, new Color(0.90f, 0.93f, 0.91f, 1f), 1f);
                StarText(new Rect(pr.x + pad + ic + 6f + fw + pad * 1.4f, pr.y, sw, phh), ss, st, new Color(0.90f, 0.93f, 0.91f, 1f), true, true);
            }
            //  아래 — 작게 다음 할 일 (2.5초 뒤)
            if (t > 2.5f)
            {
                var hs = new GUIStyle(_sSmall) { alignment = TextAnchor.MiddleCenter };
                float ha = Mathf.Clamp01((t - 2.5f) / 0.8f);
                SetTextCol(hs, t > EndWalk ? new Color(0.25f, 0.27f, 0.28f, ha) : new Color(1f, 1f, 1f, 0.45f * ha));
                GUI.Label(new Rect(0, h - 34f * _uiScale, w, 22f * _uiScale), Touchy ? "화면을 누르면 기록 보기" : "아무 키나 누르면 기록 보기", hs);
            }
        }
    }
}
