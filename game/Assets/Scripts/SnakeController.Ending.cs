using System.Collections.Generic;
using UnityEngine;

namespace SlimeEscape
{
    //  🔴 SnakeController 의 한 조각 (partial). **엔딩 「굴 밖으로」** (2026-10-18 사장님 시안 A).
    //     굴 끝에서 밖의 빛이 쏟아지고, 슬라임이 앞장서서 구한 친구들과 줄지어 빛 속으로 걸어 나간다.
    //     축하 글자는 띄우지 않는다 — 그림으로 끝낸다 (문구 규칙). 위에 작게 구한 친구 수 · 별 수만.
    //     결과는 세션 로그 대신 저장한 판별 기록으로 집계한다.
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
            float sc = Mathf.Min(1f, 1024f / Mathf.Max(w, h));   // (10-20 루프 40) 2048 → 1024: 1920x1080 에서 굽는 데 0.4~0.6초(쪽 넘길 때마다 멈칫). 부드러운 그림이라 늘려 그려도 티가 안 난다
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

        /// (10-19 루프 24) 굴 깊은 곳(왼쪽)은 어둡게, 출구 빛 가까이는 따뜻한 빛을 받아 밝게.
        ///    전엔 어디서나 같은 색이다가 출구에서 반투명해져 유령처럼 사라졌다 → 빛에 **물들며** 사라진다
        static Color EndLit(Color c, float x, float w)
        {
            float u = Mathf.Clamp01(x / Mathf.Max(1f, w));
            float dark = Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 1f, u / 0.5f));
            var o = new Color(c.r * dark, c.g * dark, c.b * dark, c.a);
            float g = Mathf.Clamp01((u - 0.5f) / 0.5f);
            return Color.Lerp(o, new Color(1f, 0.97f, 0.90f, c.a), g * g * 0.65f);
        }

        /// 빛 속으로 사라지는 알파 — 거의 화면 끝(가장 밝은 곳)에서만
        static float EndFade(float x, float w) => Mathf.Clamp01((w * 1.05f - x) / (w * 0.09f));

        float EndFloorAt(float x)
        {
            if (_endFloor == null || _endFloor.Length == 0) return 0f;
            return _endFloor[Mathf.Clamp((int)x, 0, _endFloor.Length - 1)];
        }

        void LeaveEnding(bool title)
        {
            _allDone = _endTable = false;
            _title = title; _menu = !title;
            _menuCh = ChapterOf(_set.levels[NextUncleared()]);
            _menuPage = -1;
        }

        void EndingSummary(float w, float h)
        {
            GUI.DrawTexture(new Rect(0, 0, w, h), EndingTex((int)w, (int)h));
            Tex(new Rect(0, 0, w, h), new Color(0.03f, 0.05f, 0.08f, 0.80f));
            float u = Mathf.Clamp(Mathf.Min(h / 600f, w / 500f), 0.62f, 1.8f);
            float width = Mathf.Min(444f * u, w - 30f);
            float left = (w - width) * 0.5f, cy = h * 0.5f;
            var card = new Rect(left, cy - 142f*u, width, 248f*u);
            InkBehind(card, PixelSprites.Soft().texture, 1f);
            Shape(card, new Color(0.08f, 0.11f, 0.14f, 0.96f), PixelSprites.Soft().texture);
            var head = new GUIStyle(_sBig) { fontSize = Px(39f*u), alignment = TextAnchor.MiddleCenter };
            if (MenuFontHas("굴 밖으로")) head.font = _menuFont;
            InkText(new Rect(0, cy - 226f*u, w, 68f*u), "굴 밖으로", head, Color.white, 1f);
            var label = new GUIStyle(_sMid) { fontSize = Px(21f*u), alignment = TextAnchor.MiddleLeft };
            var value = new GUIStyle(label) { alignment = TextAnchor.MiddleRight };
            int done = 0, friends = 0, stars = 0, extra = 0;
            for (int i = 0; i < _set.levels.Length; i++)
            {
                int s = Stars(_set.levels[i]);
                if (i >= _storyCount) { if (s > 0) extra++; continue; }
                if (s > 0) done++;
                if (s >= 2) friends++;
                stars += s;
            }
            void Line(int row, string text, int count, int total, Color color)
            {
                var r = new Rect(left + 38f*u, card.y + (18f + row*54f)*u, width - 76f*u, 44f*u);
                GUI.Label(r, text, label);
                InkText(r, count + " / " + total, value, color, 1f);
            }
            Line(0, "본편", done, _storyCount, Color.white);
            Line(1, "구한 친구", friends, _storyCount, HeadCol);
            Line(2, "모은 별", stars, 3 * _storyCount, StarLit);
            Line(3, "도전", extra, _set.levels.Length - _storyCount, Color.white);
            float bw = width * 0.47f;
            if (Btn(new Rect(left, cy + 146f*u, bw, 58f*u), "처음 화면")) LeaveEnding(true);
            if (Btn(new Rect(left + width - bw, cy + 146f*u, bw, 58f*u), "판 고르기")) LeaveEnding(false);
        }

        /// 엔딩 장면
        void EndingScene(float w, float h)
        {
            if (_endAt < 0f) _endAt = Time.unscaledTime;
            float t = Time.unscaledTime - _endAt;
            GUI.DrawTexture(new Rect(0, 0, w, h), EndingTex((int)w, (int)h));

            //  누르면 기록 표 (걸어 나가는 걸 조금은 보게 1.5초 뒤부터)
            var ev = Event.current;
            if (t > 1.5f && ev != null && (ev.type == EventType.MouseDown || ev.type == EventType.KeyDown) )
            { _endTable = true; ev.Use(); return; }
            if (ev != null && ev.type != EventType.Repaint) return;

            int n = RescuedCount();
            int shown = Mathf.Min(n, 10);
            float R = Mathf.Clamp(Mathf.Min(w, h) * 0.034f, 12f, 40f);
            float gap = R * 2.6f;
            //  줄 전체가 왼쪽 밖에서 들어와 오른쪽 출구 빛 속으로 — 맨 앞이 슬라임
            float lead = Mathf.Lerp(-w * 0.10f, w * 1.10f, Mathf.Clamp01(t / EndWalk));
            //  친구들 (뒤에서부터 그려 앞이 위로)
            for (int i = shown - 1; i >= 0; i--)
            {
                float x = lead - R * 2.0f * (1f + 0.93f * 2f) - R * 1.4f - i * gap;   // 슬라임 마디 셋 뒤부터
                if (x < -R * 2f || x > w + R * 2f) continue;
                int li = i < _rescuedIdx.Count ? _rescuedIdx[i] : i;
                var tint = FriendTints[Mathf.Abs(li) % FriendTints.Length];
                string feat = Feats[Mathf.Abs(li * 7 + 3) % Feats.Length];
                float ph = t * 7f + i * 1.3f;
                float hop = Mathf.Abs(Mathf.Sin(ph)) * R * 0.45f;
                float sq = hop < R * 0.05f ? 0.12f : 0f;
                float a = EndFade(x, w);
                PalDraw(x, EndFloorAt(x) + R * 0.05f - hop, R * (1f + i * 0.015f), EndLit(tint, x, w), feat, sq, 1f, false, a, -Mathf.Cos(ph) * 6f);
            }
            //  슬라임 — 맨 앞. (10-19 루프 23) 넓적한 덩어리 하나였다 → **게임 속과 같은 마디 셋**
            //     (밑이 퍼진 둥근 네모 · 이음매로 붙음) + 머리에 빛나는 마름모 열쇠. 마디가 차례로 꿈틀대며 간다
            {
                float x = lead;
                float a = EndFade(x, w);
                float cell = R * 2.0f, step = cell * 0.93f;   // 친구와 같은 크기 · 게임 속처럼 거의 붙게
                if (x > -step * 3f && a > 0.01f)
                {
                    const int n2 = 3;
                    var segs = new Rect[n2];
                    for (int i = 0; i < n2; i++)
                    {
                        float sx = x - step * i - cell;
                        float hop = Mathf.Max(0f, Mathf.Sin(t * 6f - i * 0.9f)) * R * 0.16f;
                        float sq = hop < R * 0.02f ? 0.06f : 0f;
                        segs[i] = new Rect(sx - cell * sq * 0.5f, EndFloorAt(sx + cell * 0.5f) - cell * (1f - sq) - hop + R * 0.05f, cell * (1f + sq), cell * (1f - sq));
                    }
                    var drop = PixelSprites.Drop(PixelSprites.DropLevels - 1).texture;
                    var bc = EndLit(BodyCol, x - step, w); bc.a = a;
                    for (int i = 0; i < n2; i++) InkRing(segs[i], drop, a);
                    for (int i = 0; i < n2; i++) Shape(segs[i], bc, drop);
                    //  이음매 — 마디 사이 틈을 메운다 (게임 속 이음매와 같은 일)
                    for (int i = 0; i + 1 < n2; i++)
                    {
                        Rect p = segs[i], q = segs[i + 1];
                        float top = Mathf.Max(p.y, q.y) + cell * 0.18f, bot = Mathf.Min(p.yMax, q.yMax) - cell * 0.12f;
                        if (bot > top) Shape(new Rect(q.center.x, top, p.center.x - q.center.x, bot - top), bc, Solid(Color.white));
                    }
                    //  머리 열쇠: 빛 · 테 · 속 (게임 속 KeyUp 과 같은 비율 · 같은 번쩍임)
                    var hd = segs[0];
                    float spark = Mathf.Exp(-Mathf.Repeat(t, KeyBlink) * 7f), breathe = 0.5f + 0.5f * Mathf.Sin(t * 2.3f);
                    float lit = Mathf.Max(spark, 0.22f * breathe);
                    var kc = new Vector2(hd.center.x + cell * 0.06f, hd.center.y - cell * 0.10f);
                    float kw = 0.42f * cell * (1f + 0.05f * lit), kh = 0.58f * cell * (1f + 0.08f * lit);
                    var gc = CoreCol; gc.a = (0.10f + 0.26f * lit) * a;
                    Shape(new Rect(kc.x - kh * 0.95f, kc.y - kh * 0.95f, kh * 1.9f, kh * 1.9f), gc, PixelSprites.Disc().texture);
                    var rc = Color.Lerp(CoreRing, CoreCol, 0.35f + 0.65f * lit); rc.a *= a;
                    Shape(new Rect(kc.x - kw * 0.5f, kc.y - kh * 0.5f, kw, kh), rc, PixelSprites.Diamond().texture);
                    var cc = Color.Lerp(CoreCol, Color.white, 0.75f * lit); cc.a *= a;
                    Shape(new Rect(kc.x - kw * 0.26f, kc.y - kh * 0.26f, kw * 0.52f, kh * 0.52f), cc, PixelSprites.Diamond().texture);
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
                int stars = 0;
                foreach (var lv in _set.levels) stars += Stars(lv);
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
            if (t >= EndWalk + 1.5f) { _endTable = true; return; }
            //  아래 — 작게 다음 할 일 (2.5초 뒤)
            if (t > 2.5f)
            {
                var hs = new GUIStyle(_sSmall) { alignment = TextAnchor.MiddleCenter };
                float ha = Mathf.Clamp01((t - 2.5f) / 0.8f);
                SetTextCol(hs, t > EndWalk ? new Color(0.25f, 0.27f, 0.28f, ha) : new Color(1f, 1f, 1f, 0.58f * ha));
                GUI.Label(new Rect(0, h - 34f * _uiScale, w, 22f * _uiScale), Touchy ? "화면을 누르면 기록 보기" : "아무 키나 누르면 기록 보기", hs);
            }
        }
    }
}
