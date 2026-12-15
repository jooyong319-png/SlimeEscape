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
        Vector2Int _endSize;
        System.Collections.IEnumerator _endRows;
        float[] _endFloor;         // 화면 x 마다 바닥 높이

        const float EndFriendScale = .8f;  // 엔딩에서만 친구를 줄인다. 주인공과 기록 아이콘은 원래 크기다.
        const float EndWalk = 5.5f;
        const float Daybreak = EndWalk + .55f;
        const float OutsideTime = 7.5f;

        // 마지막 판에서 미리 그려 둔다. 브라우저의 메인 스레드를 한 번에 점유하지 않도록
        // 프레임마다 약 3ms만 쓴다. 그리는 도중 기기를 돌리면 새 크기로 다시 시작한다.
        void PrepareExit(int w, int h, bool finish = false)
        {
            if (w < 1 || h < 1) return;
            var size = new Vector2Int(w,h);
            if (_endSize != size || (_endRows == null && !_endTex))
            {
                _endSize = size;
                _endRows = BakeExit(w, h);
            }
            if (_endRows == null) return;
            double until = Time.realtimeSinceStartupAsDouble + .003;
            do
            {
                if (!_endRows.MoveNext()) { _endRows = null; break; }
            } while (finish || Time.realtimeSinceStartupAsDouble < until);
        }

        System.Collections.IEnumerator BakeExit(int w, int h)
        {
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
            {
                if (y > 0) yield return null;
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
            }
            if (_endTex == null || _endTex.width != W || _endTex.height != H)
            {
                if (_endTex != null) Destroy(_endTex);
                _endTex = new Texture2D(W, H, TextureFormat.RGBA32, false)
                          { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            }
            _endTex.SetPixels32(px);
            _endTex.Apply();
            _endFloor = new float[Mathf.Max(1, w)];
            for (int x = 0; x < _endFloor.Length; x++) _endFloor[x] = flo[Mathf.Clamp((int)(x * sc), 0, W - 1)] / sc;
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
            _meadow.Clear();
            _allDone = _endTable = false;
            _title = title; _menu = !title;
            _menuCh = ChapterOf(_set.levels[NextUncleared()]);
            _menuPage = -1;
        }

        void EndingSummary(float w, float h)
        {
            MeadowBackdrop(w, h);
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

            //  누르면 기록 표 (걸어 나가는 걸 조금은 보게 1.5초 뒤부터)
            var ev = Event.current;
            if (t > 1.5f && ev != null && (ev.type == EventType.MouseDown || ev.type == EventType.KeyDown) )
            { _endTable = true; ev.Use(); return; }
            if (ev != null && ev.type != EventType.Repaint) return;

            int n = RescuedCount();
            if (t >= Daybreak)
            {
                if (t >= Daybreak + OutsideTime) _endTable = true;
                MeadowScene(w, h, t - Daybreak, n);
                return;
            }
            PrepareExit((int)w, (int)h, true);
            GUI.DrawTexture(new Rect(0, 0, w, h), _endTex);
            int shown = Mathf.Min(n, 10);
            float R = Mathf.Clamp(Mathf.Min(w, h) * 0.034f, 12f, 40f);
            float friendRadius = R * EndFriendScale;
            float gap = friendRadius * 2.6f;
            //  줄 전체가 왼쪽 밖에서 들어와 오른쪽 출구 빛 속으로 — 맨 앞이 슬라임
            float lead = Mathf.Lerp(-w * 0.10f, w * 1.10f, Mathf.Clamp01(t / EndWalk));
            //  친구들 (뒤에서부터 그려 앞이 위로)
            for (int i = shown - 1; i >= 0; i--)
            {
                float x = lead - (R - friendRadius) - (i + 1) * gap;
                if (x < -R * 2f || x > w + R * 2f) continue;
                int li = i < _rescuedIdx.Count ? _rescuedIdx[i] : i;
                var tint = FriendTints[Mathf.Abs(li) % FriendTints.Length];
                string feat = Feats[Mathf.Abs(li * 7 + 3) % Feats.Length];
                float ph = t * 7f + i * 1.3f;
                float hop = Mathf.Abs(Mathf.Sin(ph)) * friendRadius * 0.45f;
                float sq = hop < friendRadius * 0.05f ? 0.12f : 0f;
                float a = EndFade(x, w);
                PalDraw(x, EndFloorAt(x) + friendRadius * 0.05f - hop, friendRadius, EndLit(tint, x, w), feat, sq, 1f, false, a, -Mathf.Cos(ph) * 6f);
            }
            DrawLeader(lead, w, t, R);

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
            //  아래 — 작게 다음 할 일 (2.5초 뒤)
            if (t > 2.5f)
            {
                var hs = new GUIStyle(_sSmall) { alignment = TextAnchor.MiddleCenter };
                float ha = Mathf.Clamp01((t - 2.5f) / 0.8f);
                SetTextCol(hs, new Color(1f, 1f, 1f, 0.58f * ha));
                GUI.Label(new Rect(0, h - 34f * _uiScale, w, 22f * _uiScale), Touchy ? "화면을 누르면 기록 보기" : "아무 키나 누르면 기록 보기", hs);
            }
            Sunlight(w, h, Mathf.InverseLerp(EndWalk - 1f, Daybreak, t));
        }

        // 타이틀 시범을 시작 칸에 세워 둔다. 판과 카메라를 노출하지 않고
        // 본편의 Animate, FaceUp, LateUpdate가 만든 한 칸짜리 주인공만 가져온다.
        void PrepareEndingHero()
        {
            _guideCam.enabled = false;
            _guideSlide = -1; // 다음 타이틀이나 도움말은 자기 판과 입력을 다시 설정한다.
            _guide.DemoEdge = null;
            _guide.SetupDemo(_guideCam, TitleMap, "", _gravity);
            _guide._bornAt = Time.time - BornTime;
            _guide._lookNow = _guide._lookDir = Vector2.right;
        }

        void DrawLeader(float x, float w, float t, float radius, float floor = -1f)
        {
            bool outside = floor >= 0f;
            float a = outside ? 1f : EndFade(x, w);
            if (x < -2f * radius || a <= .01f) return;

            float ground = outside ? floor : EndFloorAt(x);
            float hop = radius * .45f * Mathf.Abs(Mathf.Sin(t * 7f + 1.3f));
            if (outside)
            {
                float phase = Mathf.Repeat(t * 1.65f, 1f);
                hop = radius * Arc(phase) * (t < 2.15f ? 1.17f : .25f);
                hop += radius * 1.45f * Arc((t - 4.87f) / .69f);
                GrassShadow(x, ground, radius, hop, 1f);
            }

            // 판의 한 칸을 화면에 옮긴다. 바닥을 기준으로 맞추면 출렁여도 발이 뜨지 않는다.
            var hero = _guide;
            float pixels = radius * 2f;
            var anchor = hero._segPos[0] - Vector2.up * (hero.K.segmentSize * .5f);
            void Draw(SpriteRenderer part)
            {
                if (!part || !part.enabled || !part.sprite) return;
                var tr = part.transform;
                Vector2 offset = (Vector2)tr.position - anchor;
                Vector2 size = (Vector2)tr.localScale * pixels;
                var rect = new Rect(x + offset.x * pixels - size.x * .5f,
                                    ground - hop - offset.y * pixels - size.y * .5f, size.x, size.y);
                var color = part.color;
                color.a *= a;
                Shape(rect, color, part.sprite.texture);
            }

            if (hero._segInk.Count > 0) Draw(hero._segInk[0]);
            Draw(hero._segs[0]);
            foreach (var b in hero._bubbles) Draw(b.sr);
            foreach (var p in hero._puffs) Draw(p.sr);
            Draw(hero._keyGlow);
            Draw(hero._keyRing);
            Draw(hero._keyCore);
        }

        static float Arc(float phase) => Mathf.Max(0f, 4f * phase * (1f - phase));

        void Sunlight(float w, float h, float alpha)
        {
            if (alpha > 0f) Tex(new Rect(0, 0, w, h), new Color(1f, .97f, .90f, Mathf.SmoothStep(0f, 1f, alpha)));
        }

        void MeadowBackdrop(float w, float h)
        {
            if (Event.current.type != EventType.Repaint) return;
            _meadow.Select("meadow", w < h, false);
            GUI.DrawTexture(new Rect(0, 0, w, h), _meadow.Texture);
            // 빛은 배경에, 해는 화면 위에 그려 긴 화면에서도 둥글게 유지한다.
            float r = Mathf.Min(w,h)*.092f;
            Dot(new Rect(w*.68f-r, h*.29f-r, 2f*r, 2f*r), C32(0xfff9d4));
        }

        void GrassShadow(float x, float y, float r, float hop, float a)
        {
            float width = r * Mathf.Lerp(1f, .63f, hop / (r * 1.6f));
            Shape(new Rect(x-width, y-r*.18f, width*2f, r*.42f),
                  new Color(.07f,.22f,.22f,.38f*a), PixelSprites.Disc().texture);
        }

        // 실제 구조한 친구들만 등장한다. 늦게 나오는 친구부터 입구 가까이에 자리를 잡고
        // 다 모이고 나면 왼쪽에서 오른쪽으로 한 번에 뛰어오른다.
        void MeadowScene(float w, float h, float t, int n)
        {
            MeadowBackdrop(w, h);
            float unit = Mathf.Min(w,h);
            for (int i=0; i<32; i++)
            {
                float f = Mathf.Repeat(Hash(i+761) + t*(.06f+.05f*Hash(i+73)), 1f);
                float x = w*(Hash(11*i+21) + .03f*Mathf.Sin(t+i));
                float y = h*(.87f - f*.67f);
                float r = unit*(.0018f+.0028f*Hash(i+98));
                Shape(new Rect(x-r, y-r, r*2f, r*2f), new Color(1f,1f,.82f, .75f*Mathf.Sin(f*Mathf.PI)), PixelSprites.Disc().texture);
            }

            // 가로·세로 화면 모두 뒤쪽 친구의 얼굴이 보이게 줄 수와 간격을 정한다.
            int rows = Mathf.Clamp(Mathf.RoundToInt(Mathf.Sqrt(n * .29f * h/w)), 1, Mathf.Max(1, n/3));
            float hero = .039f * unit;
            // 앞줄은 양쪽에 나눠서 주인공이 뛰어오를 자리까지 비워 둔다.
            float gap = hero * 3.45f;
            int perSide = Mathf.Max(1, Mathf.RoundToInt(.5f * n / rows * (1f - gap / (.78f * w))));
            int front = rows == 1 ? 0 : 2 * perSide;
            int back = n-front, backRows = Mathf.Max(1, rows-1);
            for (int row=0; row<rows && n > 0; row++)
            {
                bool split = row == backRows;
                int first = back*row/backRows;
                int count = split ? front : back*(row+1)/backRows-first;
                float depth = rows == 1 ? .52f : row/(rows-1f);
                float spacing = Mathf.Min((.78f*w - (split ? gap : 0f))/count, unit*.119f);
                float size = Mathf.Min(spacing*.342f, Mathf.Min(unit*.036f, h*.085f/rows)) * (.87f+.18f*depth);
                for (int j=0; j<count; j++)
                {
                    int li = _rescuedIdx[first+j];
                    float seed = Hash(131*li + 9);
                    float r = size * (.92f + .14f*seed) * EndFriendScale;
                    float column = j - .5f*(count-1);
                    float goal = w*.515f + spacing*(column + (split ? 0f : .31f*(row%2)) + .27f*(seed-.5f));
                    if (split) goal += (j < count/2 ? -.5f : .5f)*gap;
                    float curve = Mathf.Sin(9f*goal/w + row*.53f);
                    float floor = h*Mathf.Lerp(.71f, .89f, depth) + r*(.93f*curve + .59f*Mathf.Sin(j*2.4f+row));
                    float start = .24f + (1f-goal/w)*1.56f + .32f*depth + .40f*seed;
                    float age = t - start;
                    if (age <= 0f) continue;
                    float u = Mathf.Clamp01(age / (1.43f + 1.28f*goal/w + .48f*seed));
                    float progress = 1f-(1f-u)*(1f-u);
                    // 가까운 친구도 가끔 크게 뛰어놀고, 뛰어오른 만큼 옆으로 이동한다.
                    float play = Mathf.Sin((t+li)*(1.2f+seed));
                    float x = Mathf.Lerp(.064f*w, goal + play*r*.27f, progress);
                    float y = Mathf.Lerp(.839f*h, floor, progress);
                    float phase = Mathf.Repeat(age*(1.74f+.63f*seed),1f);
                    float leap = Arc((t-4.08f-1.5f*goal/w)/.63f);
                    float bounce = .27f + .28f*seed + .83f*Mathf.Pow(Mathf.Abs(play), 6f);
                    float hop = r*(Arc(phase)*Mathf.Lerp(1.54f,bounce,progress) + leap*1.9f);
                    float sq = .15f*Mathf.Clamp01(1f-hop/(r*.35f)) - leap*.065f;
                    float a = Mathf.Clamp01(age*6f);
                    float look = Mathf.Lerp(1f, goal > w*.53f ? -.76f : .76f, u);
                    GrassShadow(x,y,r,hop,a);
                    PalDraw(x, y-hop, r, FriendTints[li % FriendTints.Length], Feats[(li*7+3) % Feats.Length],
                        sq, look, Mathf.Repeat(t+seed*4f,3.1f)<.09f, a, (phase-.5f)*13f);
                }
            }
            float run = Mathf.Clamp01(t / 2.16f);
            float lead = Mathf.Lerp(w*.082f, w*.515f, 1f-(1f-run)*(1f-run));
            DrawLeader(lead, w, t, hero, h*.941f);
            Sunlight(w, h, 1f - t/.62f);
        }
    }
}
