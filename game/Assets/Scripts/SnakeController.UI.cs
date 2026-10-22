using System.Collections.Generic;
using UnityEngine;

namespace SlimeEscape
{
    //  🔴 SnakeController 의 한 조각 (partial). 필드 · Awake · 판 진행은 SnakeController.cs.
    //     임시 UI (OnGUI) — 판 고르기 · 결과 · 타이틀 · 설정 · 얼굴
    //     2026-09-12 에 4,400줄짜리 한 파일을 구획대로 나눴다 — 내용은 한 글자도 안 바꿨다.
    public partial class SnakeController
    {
        // ---------------- 임시 UI ----------------
        void LoadKnobs()
        {
            var json = PlayerPrefs.GetString(KnobKey, "");
            // 🔴 FromJson은 저장된 JSON에 없는 필드를 기본값이 아니라 0으로 채운다.
            //    손잡이를 새로 추가하면 예전 설정 때문에 그 값이 0이 되어 버린다.
            //    빈 Knobs 위에 덮어써야 없는 필드가 기본값으로 남는다.
            K = new Knobs();
            if (!string.IsNullOrEmpty(json)) { try { JsonUtility.FromJsonOverwrite(json, K); } catch { K = new Knobs(); } }
        }

        /// 🔴 WebGL 빌드에서는 유니티 기본 글꼴이 **운영체제 글꼴에 기대기 때문에**
        ///    브라우저에 한글이 없어 전부 네모로 깨진다. 에디터에선 절대 재현 안 된다.
        ///    그래서 한글이 든 폰트를 프로젝트 안에 넣고 GUIStyle마다 직접 지정한다.
        ///    ⚠ Resources/Fonts/kr.ttf 는 지금 재배포 불가 폰트다 — 그 폴더의 README 참고.
        Font _krFont, _menuFont;

        /// 손가락용 방향 패드 + 되돌리기/다시. 🔴 판 하나에 100걸음을 넘기므로
        /// 버튼이 커야 한다 — 작은 버튼은 그 자체가 난이도가 된다.
        void Pad(float w, float h)
        {
            //  🔴 (10-09 디테일 루프 5) 패드가 큰 판의 슬라임 · 바닥을 덮었다 → 조금 작게(0.12 → 0.105) · 옅게.
            //     손가락이 올라간 단추만 또렷해진다 (Btn 의 _btnFade).
            float b = Mathf.Clamp(Mathf.Min(w, h) * 0.105f, 44f, 96f * _uiScale);   // 버튼 한 변 · (루프 46) 상한을 화면 배율만큼 — 고해상도 폰에서 96 에 막혀 엄지보다 작았다
            _btnFade = 0.55f;
            float m = b * 0.28f;                                          // 가장자리 여백
            // 왼쪽 아래 십자 — 판의 단추와 **같은 말투**로 (형광 테 + 어두운 속)
            float px = m, py = h - m - b * 3f;
            if (Btn(new Rect(px + b, py, b, b), "↑")) Step(SnakeEngine.Dir.Up);
            if (Btn(new Rect(px, py + b, b, b), "←")) Step(SnakeEngine.Dir.Left);
            if (Btn(new Rect(px + b * 2f, py + b, b, b), "→")) Step(SnakeEngine.Dir.Right);
            if (Btn(new Rect(px + b, py + b * 2f, b, b), "↓")) Step(SnakeEngine.Dir.Down);

            // 오른쪽 아래 — 되돌리기 · 다시
            float qx = w - m - b * 1.6f;
            //  🔴 받침대 판에서만 — 몸 놓기(키보드는 Space). 이게 없으면 받침대 판을 만드는 순간
            //     **폰에서 진행이 막힌다** (todo 모바일 손질, 09-12). 되돌리기 위 빈 줄에 둔다.
            if (_L.Pads.Count > 0 && Btn(new Rect(qx, py + b * 0.2f, b * 1.6f, b * 0.7f), "몸 놓기"))
                Step(SnakeEngine.Dir.Drop);
            //  🔴 슬라임 둘 · 키보드 교체 판 — 폰엔 Tab/Q 가 없다. 같은 빈 줄에 둔다 (10-08)
            if (_L.Twin && _L.SwapKey && Btn(new Rect(qx, py + b * 0.2f, b * 1.6f, b * 0.7f), "바꾸기"))
                Step(SnakeEngine.Dir.Swap);
            if (Btn(new Rect(qx, py + b, b * 1.6f, b), "되돌리기")) Undo();
            if (Btn(new Rect(qx, py + b * 2f + m * 0.4f, b * 1.6f, b * 0.8f), "다시"))
            {
                if (_run != null) _run.restart++;
                Restart();
            }
            _btnFade = 1f;
        }

        /// <summary>
        /// 🔴 게임을 아예 처음으로. 깬 판·모은 획·안내 화면 본 기록을 다 지운다.
        /// 손맛 값(K)은 **안 지운다** — 그건 게임 진행이 아니라 사장님이 맞춰둔 설정이다.
        /// </summary>
        void ResetAll()
        {
            PlayerPrefs.DeleteKey(ProgressKey);
            PlayerPrefs.DeleteKey(IntroKey);
            PlayerPrefs.Save();
            _recs.Clear();
            _trail.Clear();
            _allDone = false;
            _askReset = false;
            _steps = 0;
            Load(0);
            //  🔴 화면은 **부르는 쪽이 정한다.** 전에는 여기서 안내 화면을 켰는데,
            //     새로 하기는 이제 튜토리얼 판으로 바로 간다 (09-04 사장님).
            _menu = false;
            _title = false;
            _settings = false;
            _intro = false;
        }

        /// <summary>
        /// 🔴 깬 직후. 별이 하나씩 **크게 나타났다 줄어들며** 박힌다 — 땅! 땅! 땅!
        /// 못 받은 별도 같은 박자에 (빈 별로) 나와야 "하나 놓쳤다"가 보인다.
        /// </summary>
        void Result(float w, float h)
        {
            float el = Time.time - _resultAt;

            //  🔴 판 위에 그냥 얹혀 있어서 "12걸음 · 커트 15" 가 홈·슬라임 위에 겹쳤다 (09-13 화면).
            //     판은 **보이게 두되 물러나게** — 반쯤 덮는다. 방금 채운 판이 뒤에 남아 있는 게 보상이다.
            var dim = BgCol; dim.a = Mathf.Clamp01(el / 0.25f) * 0.78f;
            Tex(new Rect(0, 0, w, h), dim);

            //  (10-18 손맛) **별 셋**이면 셋째 별이 박히는 순간 카드가 한 번 통 튄다
            var mCard = GUI.matrix;
            float perfT = el - (StarLead + 2 * StarBeat + StarPop * 0.6f);
            if (_resultStars >= 3 && perfT > 0f && perfT < 0.35f)
            {
                float bump = 1f + 0.05f * Mathf.Sin(perfT / 0.35f * Mathf.PI) * (1f - perfT / 0.35f);
                GUIUtility.ScaleAroundPivot(new Vector2(bump, bump), new Vector2(w * 0.5f, h * 0.5f));
            }

            // ---- 별 셋 자리 (카드 크기를 먼저 정하려고 위로 올렸다) ----
            float sz = Mathf.Clamp(64f * _uiScale, 48f, 96f), gap = sz * 0.34f;
            float total = 3 * sz + 2 * gap;
            float sy = h * 0.5f - sz * 0.5f - 18f * _uiScale;

            //  🔴 (10-09 디테일 루프) **카드 한 장** — 별과 글씨가 판 위에 그냥 떠 있어
            //     뒤의 홈 · 슬라임과 섞여 어수선했다. 판은 둘레로 보이게 두고(방금 채운 판이 보상이다),
            //     읽을 것만 말랑한 어두운 판 위에 모은다. 
            {
                float ca = Mathf.Clamp01(el / 0.25f);
                float cw = Mathf.Min(Mathf.Max(total + 120f * _uiScale, w * 0.40f), w - 32f);
                float top = h * 0.5f - 150f * _uiScale, bot = sy + sz + 74f * _uiScale;
                var card = BgCol; card.a = 0.86f * ca;
                //  ⚠️ Goo 로 깔았더니 **커다란 타원 덩어리**가 됐다 (10-09 화면) — 모서리만 둥근 카드로
                InkBehind(new Rect(w * 0.5f - cw * 0.5f, top, cw, bot - top), PixelSprites.Soft().texture, ca);
                Shape(new Rect(w * 0.5f - cw * 0.5f, top, cw, bot - top), card, PixelSprites.Soft().texture);
            }

            //  (10-18 다듬기 루프 2) 가는 글자 → 메뉴와 같은 굵은 글자 + 테 (문구는 그대로 — 바꾸는 건 사장님 몫)
            var big = new GUIStyle(_sBig) { alignment = TextAnchor.MiddleCenter, fontSize = Px(32f * _uiScale) };
            if (_menuFont != null) big.font = _menuFont;
            InkText(new Rect(0, h * 0.5f - 134f * _uiScale, w, 46f * _uiScale), "CLEAR", big, new Color(0.90f, 0.93f, 0.91f, 1f), 1f);
            var lineS = new GUIStyle(_sMid) { fontSize = Px(18f * _uiScale) };
            if (_menuFont != null) lineS.font = _menuFont;

            for (int k = 0; k < 3; k++)
            {
                float at = StarLead + k * StarBeat;
                if (el < at) continue;
                float u = Mathf.Clamp01((el - at) / StarPop);
                bool got = k < _resultStars;
                //  (10-19 루프 29) 못 받은 빈 별까지 2.7배로 튀어 글자를 덮었다 → 받은 별만 크게, 빈 별은 제자리에서 살짝 · 옅게 나타난다
                float pop = 1f + (1f - u) * (1f - u) * (got ? 1.7f : 0.12f);      // 크게 나왔다가 제자리로
                var r = new Rect(w * 0.5f - total * 0.5f + k * (sz + gap), sy, sz, sz);

                var col = got ? StarLit : new Color(1f, 1f, 1f, 0.20f * u);
                if (got) col = Color.Lerp(Color.white, StarLit, u);   // 박히는 순간 하얗게 번쩍

                var m = GUI.matrix;
                GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), r.center);
                //  🔴 글꼴의 ★☆ 가 아니라 **구운 별 도형**을 그린다 (09-12 — 도트 글꼴이라 계단이 커졌다)
                InkRing(r, (got ? PixelSprites.Star() : PixelSprites.StarRing()).texture, got ? 1f : 0.5f);
                Shape(r, col, (got ? PixelSprites.Star() : PixelSprites.StarRing()).texture);
                GUI.matrix = m;

                //  별 셋 — 별마다 작은 빛 여섯 개가 튀어 나갔다 사라진다
                if (_resultStars >= 3 && perfT > -0.1f && perfT < 0.7f)
                {
                    float su = Mathf.Clamp01((perfT + 0.1f) / 0.8f);
                    for (int q = 0; q < 6; q++)
                    {
                        float ang = (q / 6f) * Mathf.PI * 2f + k * 0.5f + 0.3f;
                        float dist = sz * (0.45f + 0.55f * Mathf.Sqrt(su));
                        float ps = sz * 0.16f * (1f - su);
                        var pc = new Vector2(r.center.x + Mathf.Cos(ang) * dist, r.center.y + Mathf.Sin(ang) * dist);
                        var sc2 = StarLit; sc2.a = 1f - su;
                        Shape(new Rect(pc.x - ps, pc.y - ps, ps * 2f, ps * 2f), sc2, PixelSprites.Halo().texture);
                    }
                }
            }

            // ---- 걸음 수 ----
            if (el > StarLead + 2 * StarBeat)
            {
                string line = _resultSteps + "걸음";
                if (Def.cut > 0) line += "   커트 " + Def.cut;
                //  (10-10) 「별을 놓쳤다」 → 친구 아이콘 (구했으면 얼굴 · 못 구했으면 수정). 글자는 늘리지 않는다
                var lr = new Rect(0, sy + sz + 14f * _uiScale, w, 24f * _uiScale);
                if (_L != null && _L.Star >= 0)
                {
                    float lw = lineS.CalcSize(new GUIContent(line)).x, ic = 22f * _uiScale, gapI = 12f * _uiScale;
                    lr.x = -(ic + gapI) * 0.5f;
                    var fir = new Rect(w * 0.5f + lw * 0.5f + lr.x + gapI, lr.y + (lr.height - ic) * 0.5f, ic, ic);
                    //  (10-12 시안 A) 친구가 날아간 뒤 결과 카드의 친구 얼굴이 한 번 반짝 — "로비에 도착"
                    if (_resultStar)
                    {
                        float fl = 1f - Mathf.Abs(el - (StarLead + 2 * StarBeat + 0.35f)) / 0.35f;
                        if (fl > 0f) Shape(new Rect(fir.x - ic * 0.6f, fir.y - ic * 0.6f, ic * 2.2f, ic * 2.2f),
                                           new Color(0.70f, 0.98f, 0.82f, 0.8f * fl), PixelSprites.Halo().texture);
                    }
                    FriendIcon(fir, _resultStar);
                }
                InkText(lr, line, lineS, new Color(0.80f, 0.84f, 0.83f, 1f), 1f);

                if (_resultBest)
                {
                    var bs = new GUIStyle(_sSmall) { fontSize = Px(15f * _uiScale) };
                    if (_menuFont != null) bs.font = _menuFont;
                    InkText(new Rect(0, sy + sz + 42f * _uiScale, w, 22f * _uiScale), "새 기록", bs, StarLit, 1f);
                }
            }

            GUI.matrix = mCard;

            //  🔴 **다시 하기**를 여기 둔다. 별 셋을 놓친 사람은 지금 다시 하고 싶다 —
            //     전에는 다음 판으로 넘어간 뒤 목록에서 되돌아와야 했다.
            if (el > StarLead + 3 * StarBeat)
            {
                float bw2 = Mathf.Clamp(w * 0.20f, 130f, 240f);
                float bh2 = Mathf.Clamp(h * 0.070f, 36f, 54f);
                float gap2 = bw2 * 0.12f;
                float by2 = h - bh2 - h * 0.10f;
                float bx2 = w * 0.5f - bw2 - gap2 * 0.5f;

                if (Btn(new Rect(bx2, by2, bw2, bh2), "다시 하기"))
                { _result = false; Restart(); return; }
                if (Btn(new Rect(bx2 + bw2 + gap2, by2, bw2, bh2), "다음 판"))
                { AdvanceNow(); return; }

                GUI.Label(new Rect(0, by2 + bh2 + 6f * _uiScale, w, 22f * _uiScale),
                          "판 고르기로 가려면 뒤로", _sSmall);
            }
        }

        Texture2D _solid;
        Color _solidCol;
        //  ⛔ Solid · Tex 는 SnakeController.Widgets.cs 로 옮겼다 (09-17 리팩토링).

        /// 마디에 찍을 이름. 판 이름 "1-6" 에서 뒤쪽만 뗀다 — 자리 번호가 아니다.
        /// 가르치는 판은 수가 아니라 표로 둔다. 세는 판이 아니니까.
        static string NodeLabel(SnakeLevelJson d, int i)
        {
            if (d == null) return (i + 1).ToString();
            //  ⚠️ 가르치는 판을 `※` 로 둔 적이 있는데, 글꼴에서 흰 동그라미로 나왔다.
            //     판 이름이 1-0 이니 그냥 "0" 으로 둔다 — 나머지와 규칙도 같아지고
            //     글꼴에 있는 글자만 쓰니 **글꼴에 기대는 것이 하나 줄어든다** (09-02).
            if (string.IsNullOrEmpty(d.id)) return (i + 1).ToString();
            int dash = d.id.LastIndexOf('-');
            return dash >= 0 && dash + 1 < d.id.Length ? d.id.Substring(dash + 1) : d.id;
        }

        /// <summary>
        /// 🔴 판 고르기. 별이 있을 자리이고, "내가 어디까지 왔나"가 보이는 유일한 화면이다.
        /// 진행은 여전히 한 줄 — 앞 판을 깨야 다음 판이 열린다. 깬 판은 다시 들어갈 수 있다.
        /// </summary>
        void Menu(float w, float h)
        {
            //  🔴 (10-18 사장님 시안 D + 그림) **바위 선반 계단 + 계단에 붙은 좁은 굴**.
            //     판 하나 = 로비와 같은 바위 선반 하나. 슬라임이 선반을 통통 뛰어 오른쪽 위 출구 빛 쪽으로 올라간다.
            //     한 화면에 10판씩 — 양옆 단추(← →)로 넘기고, 쪽 끝에서 넘기면 다음 굴로 간다.
            //     ⛔ 옛 판 고르기(점선 길 지도 · 왼쪽 굴 깊이 막대 · 위아래 굴 알약)는 걷어냈다 — 되살리려면 이 커밋의 앞 판.
            if (_menuCh <= 0) { _menuCh = ChapterOf(Def); _menuPage = -1; }
            var cave = CaveOf(_menuCh);
            GUI.DrawTexture(new Rect(0, 0, w, h), Solid(cave.bg));
            var idx = new List<int>();
            for (int i = 0; i < _set.levels.Length; i++)
                if (ChapterOf(_set.levels[i]) == _menuCh) idx.Add(i);
            int n = idx.Count;
            if (n == 0) { _menuCh = ChapterOf(Def); return; }
            int pages = Mathf.Max(1, Mathf.CeilToInt(n / (float)MenuPer));
            //  -1 = 지금 할 판이 있는 쪽 · 큰 값 = 마지막 쪽 (앞 굴로 넘어왔을 때)
            if (_menuPage < 0) { int at0 = idx.IndexOf(NextUncleared()); _menuPage = at0 >= 0 ? at0 / MenuPer : 0; }
            _menuPage = Mathf.Clamp(_menuPage, 0, pages - 1);
            int first = _menuPage * MenuPer, m = Mathf.Min(MenuPer, n - first);
            int maxCh = MaxChapter();
            bool tall = Tall(w, h);

            // ---- 선반 자리: 왼쪽 아래 → 오른쪽 위 계단 (세로 폰은 아래 → 위 지그재그) ----
            //  ⚠️ 가로 0.088 은 옆 선반과 거의 붙어 앞 판 친구가 다음 선반에 올라가 보였다 (10-18 화면) — 0.074
            float ledW = tall ? Mathf.Clamp(w * 0.30f, 90f, 200f) : Mathf.Clamp(w * 0.074f, 62f, 150f);
            float ledH = ledW * 0.30f;
            var pos = new Vector2[MenuPer];
            for (int k = 0; k < MenuPer; k++)
            {
                float t = k / (float)(MenuPer - 1);
                if (tall)
                    pos[k] = new Vector2(w * (k % 2 == 0 ? 0.30f : 0.70f) + (Hash(k * 7 + 3) - 0.5f) * w * 0.06f,
                                         h * 0.86f - t * h * 0.62f);
                else
                    pos[k] = new Vector2(w * 0.12f + t * w * 0.76f,
                                         h * 0.80f - t * h * 0.46f - Mathf.Sin(t * Mathf.PI) * h * 0.04f + (k % 2 == 1 ? h * 0.04f : 0f));
            }

            //  (10-18 다듬기 루프 9) 쪽을 넘기면 선반 계단이 **넘긴 쪽에서 밀려 들어온다** (0.34초, 살짝 넘쳤다 선다)
            float slideX = 0f;
            {
                float su = (Time.unscaledTime - _menuSlideAt) / 0.34f;
                if (su >= 0f && su < 1f)
                {
                    float c1 = 1.4f, e = 1f + (c1 + 1f) * Mathf.Pow(su - 1f, 3) + c1 * Mathf.Pow(su - 1f, 2);
                    slideX = _menuSlideDir * w * 0.45f * (1f - e);
                }
            }

            // ---- 굴 배경 — 계단에 바짝 붙은 좁은 굴, 끝에 출구 빛 ----
            //  빛은 굴이 깊을수록 작고 어둡다 — 마지막 굴로 갈수록 출구가 가까워진다
            float light = Mathf.Clamp01(((_menuCh - 1) + (_menuPage + 1f) / pages) / Mathf.Max(1, maxCh));
            {
                //  선반마다 차지하는 자리(별 · 친구 · 슬라임 포함) — 굴은 이걸 피해서 판다 (선반이 바닥에 안 닿게)
                var occ = new List<Rect>();
                for (int k = 0; k < MenuPer; k++)
                    occ.Add(new Rect(pos[k].x - ledW * 0.5f, pos[k].y - ledH * 2.4f, ledW, ledH * 3.4f));
                float gapC = tall ? w * 0.05f : ledW * 0.45f, gapF = tall ? w * 0.05f : ledW * 0.42f;
                string key = (int)w + "x" + (int)h + ":" + _menuCh + ":" + _menuPage;
                var tex = TunnelTex((int)w, (int)h, occ, gapC, gapF, light, tall, key);
                GUI.DrawTexture(new Rect(0, 0, w, h), tex);
            }

            //  배경은 제자리 · 선반 · 뛴 자국 · 별만 민다
            if (slideX != 0f) for (int k = 0; k < MenuPer; k++) pos[k].x += slideX;

            // ---- 뛴 자국 — 선반 위에서 다음 선반 위로 둥근 호. 지나온 길은 슬라임 초록 ----
            int nowAt = idx.IndexOf(NextUncleared());
            for (int k = 0; k + 1 < m; k++)
            {
                Vector2 a = pos[k] + new Vector2(0f, -ledH * 0.9f), b = pos[k + 1] + new Vector2(0f, -ledH * 0.9f);
                Vector2 ctrl = new Vector2((a.x + b.x) * 0.5f, Mathf.Min(a.y, b.y) - ledW * 0.55f);
                int li = idx[first + k];
                bool walked = Cleared(_set.levels[li].id);
                var col = walked ? new Color(BodyCol.r, BodyCol.g, BodyCol.b, 0.80f) : new Color(0.86f, 0.89f, 0.90f, 0.30f);
                int dots = Mathf.Clamp(Mathf.RoundToInt((b - a).magnitude / (9f * _uiScale)), 5, 30);
                float ds = Mathf.Max(3f, ledW * (walked ? 0.055f : 0.040f));
                for (int q = 1; q < dots; q++)
                {
                    float u = q / (float)dots;
                    Vector2 p = (1 - u) * (1 - u) * a + 2 * (1 - u) * u * ctrl + u * u * b;
                    Shape(new Rect(p.x - ds * 0.5f, p.y - ds * 0.5f, ds, ds), col, PixelSprites.Disc().texture);
                }
            }

            // ---- 선반 ----
            var numS = new GUIStyle(_sMid) { alignment = TextAnchor.MiddleCenter, fontSize = Px(Mathf.Clamp(ledH * 0.62f, 12f, 30f)) };
            var starS = new GUIStyle(_sSmall) { alignment = TextAnchor.MiddleCenter, fontSize = Px(Mathf.Clamp(ledW * 0.17f, 11f, 24f)) };
            //  (10-18 손맛) 쪽을 열거나 넘기면 선반이 차례로 톡톡 튀어나온다
            int popKey = _menuCh * 1000 + _menuPage;
            if (Time.frameCount - _menuFrame > 2 || _menuPopCh != popKey)
            {
                //  쪽 넘김이면 밀려 들어오는 것으로 충분하다 — 톡톡 튀어나오기까지 겹치면 어수선했다
                bool sliding = Time.unscaledTime - _menuSlideAt < 0.2f;
                _menuOpenAt = sliding ? -9f : Time.unscaledTime; _menuPopCh = popKey;
            }
            _menuFrame = Time.frameCount;
            const float popGap = 0.045f;

            int hover = -1;
            for (int k = 0; k < m; k++)
            {
                int li = idx[first + k];
                var d = _set.levels[li];
                bool open = Unlocked(li);
                int s = Stars(d);
                var c = pos[k];
                var mNode = GUI.matrix;
                {
                    float pu = (Time.unscaledTime - _menuOpenAt - k * popGap) / 0.28f;
                    if (pu < 1f)
                    {
                        pu = Mathf.Clamp01(pu);
                        float c1 = 2.2f, ps = 1f + (c1 + 1f) * Mathf.Pow(pu - 1f, 3) + c1 * Mathf.Pow(pu - 1f, 2);
                        GUIUtility.ScaleAroundPivot(new Vector2(Mathf.Max(0.001f, ps), Mathf.Max(0.001f, ps)), c);
                    }
                }
                var r = new Rect(c.x - ledW * 0.5f, c.y, ledW, ledH);
                if (li == _lockShake)
                {
                    float u = Time.time - _lockShakeAt;
                    if (u < 0.35f) r.x += Mathf.Sin(u * 55f) * ledW * 0.05f * (1f - u / 0.35f);
                }
                //  (10-18 손맛) 지금 할 판 — 흰 빛이 천천히 숨쉰다
                if (first + k == nowAt)
                {
                    float br = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 1.2f);
                    float hs = ledW * (2.0f + 0.3f * br);
                    Shape(new Rect(c.x - hs * 0.5f, c.y - hs * 0.55f, hs, hs), new Color(1f, 1f, 1f, 0.22f + 0.25f * br), PixelSprites.Halo().texture);
                }
                bool over = new Rect(r.x, r.y - ledH * 2.2f, r.width, ledH * 3.2f).Contains(Event.current.mousePosition);
                LobbyLedge(r, open ? 1f : 0.55f);
                if (over && open) Shape(r, new Color(1f, 1f, 1f, 0.06f), PixelSprites.Soft().texture);

                //  판 이름 — 선반 몸에 (메뉴와 같은 굵은 글자 + 테)
                var lr = new Rect(r.x, r.y + ledH * 0.10f, r.width, r.height);
                string lb = NodeLabel(d, li);
                if (MenuFontHas(lb)) { numS.font = _menuFont; InkText(lr, lb, numS, new Color(0.90f, 0.93f, 0.91f, open ? 1f : 0.45f), open ? 1f : 0.45f); }
                else { numS.normal.textColor = new Color(1, 1, 1, open ? 0.92f : 0.4f); GUI.Label(lr, lb, numS); }

                if (open)
                {
                    string ss = "";
                    for (int q = 0; q < 3; q++) ss += q < s ? "★" : "☆";
                    //  🔴 정리: **별은 선반 위에 떠 있고, 친구 · 슬라임은 선반 위에 서 있다** (10-18 화면 — 별 · 친구 · 슬라임이 서로 가렸다)
                    //  ⚠️ 세로 폰은 선반 사이가 좁아 2.15 높이면 별이 **위 선반 쪽에** 떠 어느 판 별인지 헷갈렸다 —
                    //     선반 바로 위 왼쪽에 붙이고(친구는 오른쪽 끝), 지금 할 판만 슬라임 위로 올린다
                    var srR = new Rect(r.x, r.y - ledH * 2.15f, r.width, ledH);
                    if (tall) srR = new Rect(r.x, r.y - ledH * 1.05f - (first + k == nowAt ? ledW * 0.30f : 0f), r.width * 0.66f, ledH * 0.95f);
                    StarText(srR, ss, starS, Color.white, false, true);
                    if (HasFriend(li))
                        NodeFriend(new Rect(r.xMax - ledW * 0.42f, r.y - ledW * 0.27f, ledW * 0.30f, ledW * 0.30f),   // (10-19 루프 22) 선반 끝에 걸쳐 보여 안쪽으로
                                   _recs.TryGetValue(d.id, out int frec) && frec < StarBit, li);
                }

                GUI.matrix = mNode;
                var hit = new Rect(r.x, r.y - ledH * 2.2f, r.width, ledH * 3.2f);
                if (hit.Contains(Event.current.mousePosition)) hover = li;
                if (GUI.Button(hit, GUIContent.none, GUIStyle.none))
                {
                    if (open) { _menu = false; _allDone = false; Load(li); return; }
                    _lockShake = li; _lockShakeAt = Time.time;
                    Play(Sfx.Locked);                   // 둔한 "툭" — 아직 못 연다
                }
            }

            // ---- 지금 서 있는 자리 — 다음에 할 판 선반 위에 슬라임 ----
            if (nowAt >= first && nowAt < first + m)
            {
                var c = pos[nowAt - first];
                float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
                float mk = ledW * 0.40f;
                var here = new Rect(c.x - ledW * 0.16f - mk * 0.5f, c.y - mk * 0.70f - beat * 3f, mk, mk * 0.7f);
                InkRing(here, PixelSprites.Drop(PixelSprites.DropLevels - 1).texture, 1f);
                Shape(here, BodyCol, PixelSprites.Drop(PixelSprites.DropLevels - 1).texture);
            }

            // ---- 넘기기 — 양옆 가장자리 ----
            bool canPrev = _menuPage > 0 || _menuCh > 1;
            bool canNext = _menuPage < pages - 1 || _menuCh < maxCh;
            float aw = Mathf.Clamp(Mathf.Min(w, h) * 0.075f, 34f, 58f);
            //  세로 폰은 가운데에 두면 선반을 가린다 — 아래 양 구석으로
            float ay = tall ? h - 84f * _uiScale - aw * 1.25f : h * 0.5f - aw * 0.5f;
            if (Btn(new Rect(12f * _uiScale, ay, aw, aw), "<", canPrev)) { MenuPage(-1); return; }
            if (Btn(new Rect(w - 12f * _uiScale - aw, ay, aw, aw), ">", canNext)) { MenuPage(+1); return; }

            // ---- 머리글 ----
            int got = 0;
            foreach (int k in idx) got += Stars(_set.levels[k]);
            TopBar(w, h, "제 " + _menuCh + " 굴    ★ " + got + " / " + (n * 3),
                   () => { _menu = false; _title = true; }, false, false);

            // ---- 아래: 쪽 · 가리키는 판 ----
            float bot = 84f * _uiScale;
            if (hover >= 0 && Unlocked(hover))
            {
                var d = _set.levels[hover];
                string line = d.id;
                if (_recs.TryGetValue(d.id, out int rec))
                {
                    bool gs = rec < StarBit;
                    line += "   ·   " + (gs ? rec - 0 : rec - StarBit) + "걸음";
                }
                else if (d.cut > 0) line += "   ·   커트 " + d.cut + "걸음";
                GUI.Label(new Rect(0, h - bot + 4f, w, 22f * _uiScale), line, _sMid);
            }
            else
            {
                string pg = pages > 1 ? (first + 1) + "-" + (first + m) + " / " + n + "    " : "";
                GUI.Label(new Rect(0, h - bot + 4f, w, 22f * _uiScale),
                          pg + (tall ? "판을 눌러 시작" : Touchy ? "판을 눌러 시작 · 양옆 단추로 넘기기"
                                       : "판을 눌러 시작 · ← → 넘기기 · 게임 중 Esc 로 여기로"), _sSmall);
            }

            if (Btn(new Rect(12f, h - 34f * _uiScale, 84f * _uiScale, 26f * _uiScale), "설명"))
            { _intro = true; _introFrom = 2; _askReset = false; }
        }

        /// 판 고르기 한 쪽에 몇 판 (10-18 시안 D)
        const int MenuPer = 10;

        /// <summary>
        /// 판 고르기 쪽 넘기기. 쪽 끝에서 넘기면 **옆 굴**로 — 앞 굴로 가면 그 굴의 마지막 쪽에서 선다.
        /// </summary>
        void MenuPage(int d)
        {
            if (_menuCh <= 0) _menuCh = ChapterOf(Def);
            int n = 0;
            foreach (var lv in _set.levels) if (ChapterOf(lv) == _menuCh) n++;
            int pages = Mathf.Max(1, Mathf.CeilToInt(n / (float)MenuPer));
            if (_menuPage < 0) _menuPage = 0;
            int p = _menuPage + d;
            if (p < 0)
            {
                if (_menuCh > 1) { _menuCh--; _menuPage = 999; }      // Menu 가 마지막 쪽으로 줄인다
            }
            else if (p >= pages)
            {
                if (_menuCh < MaxChapter()) { _menuCh++; _menuPage = 0; }
            }
            else _menuPage = p;
            _menuSlideDir = d > 0 ? 1 : -1; _menuSlideAt = Time.unscaledTime;
            Play(Sfx.Tap);
        }


        // ---- 얼굴 ----
        // 🔴 눈은 미러 뻐다 (09-02 사장님). 얼굴에 있는 건 **열쇠 하나**다.
        //    눈이 있으면 눈길이 눈으로 가는데, 사람이 실제로 봐야 하는 건
        //    "내 열쇠가 어디 있나"이다. 캐릭터다움보다 **읽히는 것**을 골랐다.
        SpriteRenderer _keyGlow, _keyRing, _keyCore;   // 🔴 머리에 박힌 열쇠

        void FaceUp()
        {
            if (_segs.Count == 0) return;
            var head = _segs[0];
            if (!head.enabled) { SetEyes(false); return; }
            SetEyes(true);

            //  뚝 돌지 않고 스르륵 따라간다 — 눈이 움직이는 속도다
            _lookNow = Vector2.Lerp(_lookNow, _lookDir,
                                    1f - Mathf.Exp(-Time.deltaTime * 11f));
            Vector2 look = _lookNow;
            Vector3 hp = head.transform.position;
            float s = Mathf.Min(head.transform.localScale.x, head.transform.localScale.y);
            KeyUp(hp, look, s);
        }

        void SetEyes(bool on)
        {
            if (_keyRing == null) return;
            _keyGlow.enabled = _keyRing.enabled = _keyCore.enabled = on;
        }

        /// <summary>
        /// 🔴 머리에 박힌 **열쇠**. (09-02 사장님)
        ///
        /// 이게 규칙 하나를 설명 없이 만든다 — "머리가 심에서 끝나야 한다"는
        /// 지금까지 **외워야 하는 조건**이었다. 머리에 열쇠가 보이면
        /// 그냥 *열쇠를 열쇠 구멍에 맞추는 일*이 된다. 튜토리얼 한 장이 줄어든다.
        /// 세계관 문장도 원래 이거였다 — **"몸이 곧 열쇠"** (brief §86).
        ///
        /// 열쇠 구멍 위에 서면 열쇠가 밝아지며 뛴다. 맞았다는 걸 손에 쥐여준다.
        /// </summary>
        void KeyUp(Vector3 hp, Vector2 look, float s)
        {
            if (_keyRing == null)
            {
                //  거품(7)·김(8) 보다 위 — 얼굴은 무엇에도 안 가린다
                _keyGlow = NewSprite("KeyGlow", 9);    // 뒤에 번지는 빛
                _keyRing = NewSprite("KeyRing", 10);   // 마름모 테
                _keyCore = NewSprite("KeyCore", 11);   // 마름모 속 — 제일 밝다
                _keyGlow.sprite = PixelSprites.Disc();
                _keyRing.sprite = PixelSprites.Diamond();
                _keyCore.sprite = PixelSprites.Diamond();
            }
            //  🔴 아직 짜여 올라오는 중이면 안 띄운다. 눌린 마디 위에
            //     마름모만 제 크기로 떠 있으면 몸에서 떨어져 나온 것처럼 보인다.
            float born = BornT;
            _keyGlow.enabled = _keyRing.enabled = _keyCore.enabled = born > 0.55f;
            if (!_keyRing.enabled) return;

            //  머리가 열쇠 구멍 위인가
            bool fit = false;
            if (_L != null && _L.Doors != null)
                for (int i = 0; i < _L.Doors.Count && !fit; i++)
                    if (_L.Doors[i].Core >= 0 && _st.Head == _L.Doors[i].Core) fit = true;
            //  🔴 **번짝번짝** (09-02 사장님). 두 박자를 겹친다 —
            //     느린 숨(늘 살아 있다) + 짧게 터지는 섬광(눈길을 끔다).
            //     섬광은 exp 로 떨어뜨린다. sin 으로 하면 번쎍이 아니라 출렁임이 된다.
            float breathe = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.3f);
            float spark   = Mathf.Exp(-Mathf.Repeat(Time.time, KeyBlink) * 7f);
            //  열쇠 구멍 위에 서면 쉬지 않고 뛴다 = 맞았다
            float lit = fit ? 0.55f + 0.45f * Mathf.Sin(Time.time * 9f)
                            : Mathf.Max(spark, 0.22f * breathe);

            //  🔴 **눈처럼 가는 쪽으로 쏠린다** (09-03 사장님).
            //     ⚠️ 09-02 엔 일부러 이마 가운데에 못박았었다 — 홈의 마름모와
            //        **같은 자리**여야 짝이 보인다고 봤기 때문이다. 그건 과했다:
            //        짝은 자리가 아니라 **모양**이 만든다. 둘 다 같은 마름모니까.
            //     조금만 민다. 많이 밀면 머리 밖으로 나가 매달린 것처럼 보인다.
            var at = hp + new Vector3(look.x * KeyLead * s,
                                      0.16f * s + look.y * KeyLead * 0.55f * s, 0f);
            float kw = 0.42f * s * (1f + 0.05f * lit);
            float kh = 0.58f * s * (1f + 0.08f * lit);

            _keyGlow.transform.position = at;
            _keyGlow.transform.localScale = new Vector3(kh * 1.9f, kh * 1.9f, 1f);
            var gc = CoreCol;
            gc.a = 0.10f + 0.26f * lit;
            _keyGlow.color = gc;

            _keyRing.transform.position = at;
            _keyRing.transform.localScale = new Vector3(kw, kh, 1f);
            //  그림이 이미 흰색이다. 번짝임은 **밝기로만** 준다.
            _keyRing.color = Color.Lerp(CoreRing, CoreCol, 0.35f + 0.65f * lit);

            _keyCore.transform.position = at;
            _keyCore.transform.localScale = new Vector3(kw * 0.52f, kh * 0.52f, 1f);
            _keyCore.color = Color.Lerp(CoreCol, Color.white, 0.75f * lit);
        }

        void CloseIntro()
        {
            _intro = false;
            _title = false;
            //  🔴 들어온 자리로 돌아간다 (09-16). 전에는 어디서 들어가든 판 고르기로 갔다 —
            //     판을 풀다 조작을 확인하면 판이 사라져 버렸다. 첫 실행(0)만 전처럼 판 고르기로.
            _menu = _introFrom == 0 || _introFrom == 2;
            _settings = _introFrom == 3;
            PlayerPrefs.SetInt(IntroKey, 1);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// 안내 한 줄 — 색 조각 + 설명.
        /// 🔴 조각은 게임과 **같은 모양**이어야 한다. 네모를 칠하면
        /// 배우는 자리에서 같은 것을 두 가지로 보여주는 꼴이 된다
        /// (09-03 에 안내판에서 똑같은 걸 걷어냈다 — rev.8-d).
        /// </summary>
        //  ⛔ Fit · Row 는 SnakeController.Widgets.cs 로 옮겼다 (09-17 리팩토링).

        //  ⛔ Goo · Sheen 은 SnakeController.Widgets.cs 로 옮겼다 (09-17 리팩토링).
        //     여기 쌓여 있던 문서 주석 셋 가운데 **상단 띠 설명**은 제 함수(TopBar) 위로 되돌렸다 —
        //     Fit · Row 뒤에 떠 있어서, 읽는 사람이 무엇을 설명하는 글인지 알 수 없었다.

        //  ⛔ Btn 은 SnakeController.Widgets.cs 로 옮겼다 (09-17 리팩토링).

        //  ⛔ IconSound · VolumeBar 는 SnakeController.Widgets.cs 로 옮겼다 (09-17 리팩토링).

        /// <summary>
        /// 🔴 **가운데 팝업**으로 여는 소리 조절 (09-04 사장님).
        /// 판 위 구석에 펼치던 것을 화면 한가운데로 옮겼다 — 판을 가리더라도
        /// 지금 무엇을 만지는지가 분명한 쪽이 낫다.
        ///
        /// 게임 안에서는 설정 전체가 아니라 **소리만** 연다.
        /// 판을 하다 바꾸고 싶은 것은 소리뿐이다.
        /// </summary>
        void VolumeModal(float w, float h)
        {
            float pw2 = Mathf.Clamp(w * 0.32f, 260f, 420f);
            float ph2 = Mathf.Clamp(h * 0.30f, 190f, 280f);
            var box = new Rect(w * 0.5f - pw2 * 0.5f, h * 0.5f - ph2 * 0.5f, pw2, ph2);

            //  뒤를 어둡게. 바깥을 누르면 닫힌다 — 닫는 길이 하나뿐이면 갇힌 느낌이 든다.
            GUI.DrawTexture(new Rect(0, 0, w, h), Solid(new Color(0, 0, 0, 0.62f)));
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && !box.Contains(ev.mousePosition))
            { _volPanel = false; ev.Use(); return; }

            //  형광 테를 두르면 팝업이 **홈처럼** 보인다. 얇은 회색 선만 남긴다.
            InkBehind(box, PixelSprites.Soft().texture, 1f);
            Shape(box, new Color(1, 1, 1, 0.14f), PixelSprites.Soft().texture);
            float m2 = Mathf.Max(1.5f, ph2 * 0.008f);
            Shape(new Rect(box.x + m2, box.y + m2, box.width - m2 * 2f, box.height - m2 * 2f),
                  new Color(0.055f, 0.065f, 0.078f, 1f), PixelSprites.Soft().texture);

            float ix = box.x + pw2 * 0.10f, iw = pw2 * 0.80f;

            var hs = new GUIStyle(_sMid)
                     { alignment = TextAnchor.MiddleCenter, fontSize = Px(Mathf.Clamp(ph2 * 0.115f, 14f, 22f)) };
            hs.normal.textColor = new Color(1, 1, 1, 0.92f);
            //  (10-19 루프 25) 제목만 옛 글꼴이었다 → 설정 화면과 같은 굵은 글자 + 테.
            //     막대 손잡이가 아래 「음소거」 단추에 닿아서 제목 · 막대를 조금 올렸다
            string vt2 = _mute ? "소리 꺼짐" : "소리  " + Mathf.RoundToInt(_volume * 100) + "%";
            var tr2 = new Rect(ix, box.y + ph2 * 0.06f, iw, ph2 * 0.16f);
            if (MenuFontHas(vt2)) { hs.font = _menuFont; InkText(tr2, vt2, hs, new Color(0.90f, 0.93f, 0.91f, 1f), 1f); }
            else GUI.Label(tr2, vt2, hs);

            var barR = new Rect(ix, box.y + ph2 * 0.30f, iw, Mathf.Max(8f, ph2 * 0.075f));
            if (_mute)
            {
                Shape(barR, HoleCol, PixelSprites.Soft().texture);
            }
            else
            {
                float nv = VolumeBar(barR, _volume);
                if (!Mathf.Approximately(nv, _volume))
                {
                    _volume = nv;
                    PlayerPrefs.SetFloat(VolKey, _volume);   // 저장(Save)은 손을 뗄 때 한 번 — VolumeBar
                }
            }

            //  🔴 단추를 **아래에서부터** 쌓는다. 위에서 내려 쌓았더니 닫기가
            //     팝업 밑변에 붙어(여백 1.5%) 넘친 것처럼 보였다 (09-04 사장님).
            float bhh = ph2 * 0.175f, bgap = ph2 * 0.05f;
            float ybot = box.yMax - ph2 * 0.10f;      // 아래 여백
            float y2 = ybot - bhh;                    // 닫기
            float y1 = y2 - bgap - bhh;               // 음소거
            if (Btn(new Rect(ix, y1, iw, bhh), _mute ? "소리 켜기" : "음소거"))
            {
                _mute = !_mute;
                PlayerPrefs.SetInt(MuteKey, _mute ? 1 : 0); PlayerPrefs.Save();
            }
            if (Btn(new Rect(ix, y2, iw, bhh), "닫기")) _volPanel = false;
        }

        /// <summary>
        /// 🔴 **상단 띠.** 어느 화면에서나 같은 자리다 — 왼쪽에 나가는 길,
        /// 가운데에 지금 어디인지, 오른쪽에 도움과 설정.
        ///
        /// 이게 없어서 **판에 들어가면 나올 길이 Esc 키뿐**이었다.
        /// 폰에는 Esc 가 없다 — 한 번 들어가면 그 판을 깨기 전엔 못 나왔다 (09-04 사장님).
        ///
        /// 🔴 이모지를 안 쓴다. 잘라낸 글꼴에 없어서 **빌드에서만** 빈칸이 된다
        /// (rev.7-a 의 ※ 사건과 같은 종류다).
        /// </summary>
        float TopBar(float w, float h, string mid, System.Action back, bool help, bool sound)
        {
            //  🔴 **어디서나 같은 자리다.** 가르치는 판만 폭을 72% 로 줄여놨더니
            //     설정이 화면 오른쪽 끝이 아니라 가운데쯤에, 이름표도 36% 자리에 있었다 —
            //     같은 것이 화면마다 다른 데 있으면 그게 제일 어색하다 (09-04 사장님).
            //     안내판 내용은 이 띠 아래에서 시작하게 내려놨다 (Guide 참고).
            float bw = w;
            float bh = Mathf.Clamp(h * 0.052f, 30f, 44f);
            //  (10-20 루프 45) 폰(터치)에선 손가락으로 누른다 — 가로 폰에서 30화소, 고해상도 폰에선 44 에 막혀 더 작았다.
            //     화면 높이의 9.5% 이상 (높이 390pt 폰이면 약 37pt). 화소 수와 상관없이 같은 손가락 크기가 된다
            if (Touchy) bh = Mathf.Max(bh, h * 0.095f);
            //  🔴 가장자리에서 **떼어 놓는다.** 여백이 10픽셀뿐이라 화면 테두리에 붙어
            //     "잘린 것" 처럼 보였다 (09-04 사장님 화면). 좌우도 같은 만큼 띄운다.
            float pad = Mathf.Clamp(h * 0.026f, 14f, 30f);

            //  🔴 어두운 **띠를 안 깐다.** 가르치는 판에서는 이 띠가 화면 72% 에서 뚝 끊기고,
            //     거기부터 안내판의 다른 어두운 색이 시작해서 위쪽에 이음매가 생겼다
            //     (09-04 사장님: "상단 버튼 위치가 좀 이상함").
            //     단추는 테와 속을 이미 갖고 있어서 판 위에 그냥 띄워도 읽힌다.

            //  🔴 글자 대신 **화살표 하나**. 단추가 작아질수록 화면이 조용해진다.
            float bwid = bh;
            float by0 = pad, bh0 = bh;
            if (back != null && Btn(new Rect(pad, by0, bwid, bh0), "←"))
            { back(); return by0 + bh0; }

            //  가운데 이름표 — 판 위에 글자만 두면 밝은 돌 위에서 안 읽힌다.
            //  단추와 같은 어두운 속을 깔고 그 위에 쓴다 (테는 없다 — 누르는 게 아니다).
            var ms = new GUIStyle(_sMid) { fontSize = Px(Mathf.Clamp(bh * 0.40f, 13f, 19f)) };
            ms.normal.textColor = new Color(1, 1, 1, 0.88f);
            if (MenuFontHas(mid)) ms.font = _menuFont;   // (10-18) 폭을 재기 전에 — 글꼴마다 폭이 다르다
            //  🔴 이름표가 양옆 단추에 **닿으면 글자를 줄인다.** 세로 폰에서 "제 1 굴 (1/6) ★ 7 / 21" 이
            //     「설정」 단추에 붙어 버렸다 (09-13 화면). 가운데 정렬이라 넓은 쪽 단추 기준으로 잰다.
            float sideR = pad + (sound ? bh : Mathf.Clamp(bh * 1.7f, 56f, 96f))
                        + (help ? Mathf.Clamp(bh * 0.9f, 30f, 52f) + pad * 0.45f : 0f);
            float sideL = back != null ? pad + bwid : 0f;
            float maxMw = bw - 2f * (Mathf.Max(sideL, sideR) + pad * 0.5f);
            float mw = Mathf.Max(ms.CalcSize(new GUIContent(mid)).x + bh * 1.1f, bh * 2.6f);
            if (mw > maxMw && maxMw > 0f)
            {
                ms = Fit(ms, mid, maxMw - bh * 1.1f);
                mw = maxMw;
            }
            var mr = new Rect(bw * 0.5f - mw * 0.5f, by0, mw, bh0);
            var plate = HoleCol; plate.a = 0.82f;
            Goo(mr, plate);
            //  (10-18) 메뉴와 같은 굵은 글자 + 테 (없는 글자가 들면 옛 글꼴)
            //  (10-18 시안 A) 글 속 ★☆ 는 글자가 아니라 **둥근 별 그림**으로
            bool mInk = MenuFontHas(mid);
            if (mInk) ms.font = _menuFont;
            if (HasStarMark(mid)) StarText(mr, mid, ms, new Color(0.90f, 0.93f, 0.91f, 1f), mInk, true);
            else if (mInk) InkText(mr, mid, ms, new Color(0.90f, 0.93f, 0.91f, 1f), 1f);
            else GUI.Label(mr, mid, ms);

            float rx = bw - pad;
            float sw = sound ? bh : Mathf.Clamp(bh * 1.7f, 56f, 96f);
            rx -= sw;
            if (sound)
            {
                //  여기서는 **켜기만** 한다. 팝업은 맨 마지막에 그려야 다른 것 위에 온다.
                var sr = new Rect(rx, by0, sw, bh0);
                bool click = Btn(sr, null);
                IconSound(new Rect(sr.x + sr.width * 0.22f, sr.y + sr.height * 0.22f,
                                   sr.width * 0.56f, sr.height * 0.56f), _mute);
                if (click) _volPanel = !_volPanel;
            }
            else if (Btn(new Rect(rx, by0, sw, bh0), "설정"))
            {
                _settingsFrom = _menu ? 2 : 1;
                _menu = false; _settings = true; _askReset = false; _volPanel = false;
            }
            if (help)
            {
                float qw = Mathf.Clamp(bh * 0.9f, 30f, 52f);
                rx -= qw + pad * 0.45f;
                if (Btn(new Rect(rx, by0, qw, bh0), "?"))
                { _intro = true; _introFrom = 1; _askReset = false; }   // 이 띠는 판에서만 ? 를 보여준다

                //  🔴 **힌트는 ? 왼쪽에 아이콘으로** (09-16 사장님: *"? 왼쪽에 번쩍 하면서 아이콘으로
                //     표시되는 게 나을듯"*). 전에는 **오른쪽 아래에 글자 단추**로 떴다 —
                //     판을 들여다보다 눈이 화면 구석까지 가야 했고, 띠의 ? 와도 따로 놀았다.
                //  🔴 나타날 때 **한 번 번쩍**인다. 오래 막혀야 나오는 것이라 조용히 떠 있으면 못 본다.
                //  ⚠️ `help` 를 그대로 쓴다 — 이 띠가 ? 를 보여주는 곳(판 화면)이 곧 힌트가 필요한 곳이다.
                //     플래그를 따로 두면 부르는 쪽을 전부 고쳐야 한다.
                if (Stuck != _hintWasStuck)
                {
                    _hintWasStuck = Stuck;
                    if (Stuck) _hintAt = Time.time;
                }
                if (Stuck)
                {
                    float iw = Mathf.Clamp(bh * 0.9f, 30f, 52f);
                    rx -= iw + pad * 0.45f;
                    var ir = new Rect(rx, by0, iw, bh0);
                    bool click = Btn(ir, null);

                    //  번쩍 — 나타난 뒤 잠깐 맥동하다 가라앉는다
                    float since = Time.time - _hintAt;
                    float flash = since < HintFlash
                                ? Mathf.Abs(Mathf.Sin(since * 7f)) * (1f - since / HintFlash) : 0f;
                    var ic = Color.Lerp(new Color(1f, 1f, 1f, 0.70f), StarLit, flash);
                    Shape(new Rect(ir.x + iw * 0.24f, ir.y + bh0 * 0.18f, iw * 0.52f, bh0 * 0.64f),
                          ic, PixelSprites.Bulb().texture);

                    //  이미 진 자리에서는 눌러도 아무것도 안 연다 — 되돌리라는 글이 따로 뜬다
                    if (click && !(_lostSet != null && _lostSet.IsLost(_st))) OpenHint();
                }
            }
            return by0 + bh0;
        }

        /// <summary>
        /// 🔴 **테두리 없는 글자 단추** (09-04 사장님: "테두리 두르지 말고 깔끔하게").
        /// 판 안의 단추(<see cref="Btn"/>)는 홈처럼 테를 두르지만, 타이틀은 글자만 둔다 —
        /// 여기는 눌러야 할 것이 넷뿐이라 테로 구분해 줄 이유가 없다.
        ///
        /// 손이 올라간 줄에만 **작은 마름모**가 왼쪽에 붙는다.
        /// 색만 바꾸면 어느 줄에 있는지 한눈에 안 들어온다.
        /// </summary>
        bool BtnText(Rect r, string label, bool on = true)
        {
            bool hot = on && r.Contains(Event.current.mousePosition);
            //  🔴 (10-18 사장님 시안 A) 로고처럼 **굵은 글자 + 검은 테**. 가는 글자만 떠 있어 딴 게임 같았다.
            //     고른 줄은 슬라임 초록 + 초록 마름모
            var ls = new GUIStyle(_sMid)
            {
                fontSize = Px(Mathf.Clamp(r.height * 0.56f, 16f, 30f)),
                alignment = TextAnchor.MiddleRight,
            };
            if (_menuFont != null) ls.font = _menuFont;
            var fill = !on ? new Color(0.90f, 0.93f, 0.91f, 0.30f)
                     : hot ? BodyCol
                           : new Color(0.90f, 0.93f, 0.91f, 1f);
            InkText(r, label, ls, fill, on ? 1f : 0.35f);

            if (hot)
            {
                //  글자가 오른쪽에 붙어 있으니 표는 **글자 폭을 재서** 그 왼쪽에 둔다
                float tw = ls.CalcSize(new GUIContent(label)).x;
                float d = r.height * 0.26f;
                var dr = new Rect(r.xMax - tw - d * 2.1f, r.center.y - d * 0.62f, d * 0.86f, d * 1.24f);
                InkRing(dr, PixelSprites.Diamond().texture, 1f);
                Shape(dr, BodyCol, PixelSprites.Diamond().texture);
            }
            bool click = on && GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (click) Play(Sfx.Tap);
            return click;
        }

        /// <summary>
        /// 시작 연출을 켠다. 🔴 여기서 게임으로 넘어가지 **않는다** —
        /// 슬라임이 홈에 들어가고 빨려드는 걸 다 보여준 뒤에 넘어간다.
        /// </summary>
        /// 글자 + 검은 테 (로고 · 메뉴와 같은 그림체). 테는 둘레 16 방향으로 한 번씩 찍는다
        void InkText(Rect r, string text, GUIStyle st, Color fill, float inkA)
        {
            if (Event.current.type != EventType.Repaint) return;
            float o = Mathf.Max(1.5f, st.fontSize * 0.085f);
            //  ⚠️ (10-18 루프 14) 테는 16겹으로 찍으니, 옅어지는 글자(굴 넘김 카드가 걷힐 때)에서 inkA 를 그대로 주면
            //     겹이 쌓여 **진한 테 잔상**이 판 위에 남았다. 겹친 결과가 inkA 가 되게 한 겹을 줄인다 (겹치는 건 대략 6겹)
            //  (10-22 루프 98) 작은 글자(22 미만)는 8방향이면 테가 똑같이 둘러진다 — 판 고르기에 이런 글이 수십 개라 무거웠다
            int dirs = st.fontSize < 22 ? 8 : 16;
            var ink = InkCol; ink.a = inkA >= 0.999f ? 1f : 1f - Mathf.Pow(1f - Mathf.Clamp01(inkA), 1f / (6f * dirs / 16f));
            //  ⚠️ 마우스가 올라간 줄은 IMGUI 가 **hover 상태 색**으로 그린다 — normal 만 바꾸면
            //     테 16겹이 전부 기본 흰색으로 찍혀 **흰 덩어리**가 됐다 (10-18 사장님 화면). 상태 넷을 다 맞춘다
            SetTextCol(st, ink);
            for (int k = 0; k < dirs; k++)
            {
                float a = k * 2f * Mathf.PI / dirs;
                GUI.Label(new Rect(r.x + Mathf.Cos(a) * o, r.y + Mathf.Sin(a) * o, r.width, r.height), text, st);
            }
            SetTextCol(st, fill);
            GUI.Label(r, text, st);
        }

        static void SetTextCol(GUIStyle st, Color c)
        {
            st.normal.textColor = st.hover.textColor = st.active.textColor = st.focused.textColor = c;
            st.onNormal.textColor = st.onHover.textColor = st.onActive.textColor = st.onFocused.textColor = c;
        }

        static bool HasStarMark(string s) => s != null && (s.IndexOf('★') >= 0 || s.IndexOf('☆') >= 0);

        /// <summary>
        /// (10-18 시안 A) 글 속의 ★ · ☆ 를 **둥근 별 그림**으로 바꿔 한 줄로 그린다 (가운데 정렬).
        /// 글자 쪽은 ink 면 굵은 글자 + 테, 아니면 그 스타일 그대로. 반환 = 전체 폭
        /// </summary>
        float StarText(Rect r, string s, GUIStyle st, Color fill, bool ink, bool draw)
        {
            float icon = st.fontSize * 0.98f, pad = st.fontSize * 0.06f;
            var ls = new GUIStyle(st) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
            //  조각으로 나눈다: 글자 덩어리 · 별 하나
            float total = 0f;
            int i0 = 0;
            for (int pass = 0; pass < (draw ? 2 : 1); pass++)
            {
                float x = r.center.x - total * 0.5f;
                float acc = 0f;
                i0 = 0;
                for (int i = 0; i <= s.Length; i++)
                {
                    bool mark = i < s.Length && (s[i] == '★' || s[i] == '☆');
                    if (i == s.Length || mark)
                    {
                        if (i > i0)
                        {
                            string seg = s.Substring(i0, i - i0);
                            float sw = ls.CalcSize(new GUIContent(seg)).x;
                            if (pass == 1)
                            {
                                var sr = new Rect(x + acc, r.y, sw + 2f, r.height);
                                if (ink) InkText(sr, seg, ls, fill, fill.a);
                                else { SetTextCol(ls, fill); GUI.Label(sr, seg, ls); }
                            }
                            acc += sw;
                        }
                        if (mark)
                        {
                            if (pass == 1)
                            {
                                bool lit = s[i] == '★';
                                var ir = new Rect(x + acc + pad, r.center.y - icon * 0.5f, icon, icon);
                                var tex = (lit ? PixelSprites.Star() : PixelSprites.StarRing()).texture;
                                InkRing(ir, tex, lit ? 1f : 0.55f);
                                Shape(ir, lit ? StarLit : new Color(1f, 1f, 1f, 0.30f), tex);
                            }
                            acc += icon + pad * 2f;
                        }
                        i0 = i + 1;
                    }
                }
                total = acc;
            }
            return total;
        }

        void StartShowBegin(int what)
        {
            _startWhat = what;
            _startAt = Time.time;
            if (_guide != null) _guide.DemoRush();
        }

        /// <summary>
        /// 🔴 **타이틀.** 로고는 가운데 위, 고를 것은 오른쪽.
        ///
        /// 슬라임 모양은 뺐다 (09-04 사장님) — 뒤에 진짜 슬라임이 돌고 있어서
        /// 로고의 슬라임과 섞여 보였다. 이름 하나로 간다.
        /// </summary>
        /// <summary>
        /// 🔴 **타이틀 무대** — 왼쪽 아래에 진짜 플레이어 캐릭터가 돌고, 나머지를 가림막으로 덮는다.
        /// 타이틀과 설정이 **같이** 쓴다 (09-16 다듬기 4단계). 설정 화면 왼쪽이 텅 비어 있었고,
        /// 타이틀 → 설정으로 넘어갈 때 슬라임만 뚝 사라져 다른 화면으로 튀어 보였다.
        /// 같은 자리 같은 슬라임이면 **같은 방에서 오른쪽 글자만 바뀐** 것으로 읽힌다.
        /// </summary>
        /// <summary>
        /// 🔴 로고 **안에서 거품이 부글거린다** (09-17 사장님: "로고에 부글 거리는 에니도 넣어주고").
        ///
        /// **게임에 이미 있는 표현을 그대로 가져온다** — 새로 지어내지 않는다.
        /// 지어냈다가 한 번 실패했다: 왼쪽 위에서 오는 빛을 계산해 흰 광을 얹었더니
        /// 캐릭터에 없는 것이라 안 닮았다 ("이 빛반사가 아니고").
        /// 슬라임 몸(TickBubbles)과 **같은 배합·같은 박자**다:
        /// 몸 색 × 0.58 로 어둡게, 아래서 위로, 0.12 까지 나타나고 0.72 부터 터지며 부푼다.
        /// 🔴 어두워야 한다 — 밝게 하면 표면 **위에 얹힌 것**으로 보인다 (09-03 사장님).
        ///
        /// ⛔ 걷어낸 것: 좌에서 우로 **훑고 지나가던 윤기**. 두 판에 걸쳐 네모 판도 세로 줄무늬도
        ///    잡았지만 사장님이 연출 자체를 빼자고 하셨다 (09-17: "윤기가 흝고 지나가는 건 빼고").
        ///    대신 **구를 칠하듯** 밝은 쪽을 밝게 하는 쪽으로 갔다 — <see cref="LogoArt"/> 의 Lite · Shade.
        ///    (되살리려면 이 커밋의 앞 판을 본다: 흰색 판을 좁은 세로 띠로 오려 내 덧칠하는 방식이었다)
        ///
        /// ⚠️ 거품은 <see cref="LogoArt.Spot"/> 의 r 을 **넘으면 안 된다** — 그게 몸 밖으로 안 새는 한계다.
        /// </summary>
        void LogoLife(Rect r, float fade)
        {
            if (fade <= 0.01f) return;
            var spots = LogoArt.Spots;
            if (spots == null || spots.Length == 0) return;

            //  ---- 거품 ----
            var dim = LogoArt.Body * LogoArt.BubbleDim;
            var disc = PixelSprites.Disc().texture;
            float now = Time.time;
            for (int i = 0; i < spots.Length; i++)
            {
                var s = spots[i];
                //  🔴 자리마다 빠르기도 박자도 어긋낸다. 다 같으면 부글부글이 아니라
                //     한 번 번쩍이는 것으로 보인다 (게임의 BubbleFrom 주석과 같은 까닭).
                float sp = Mathf.Lerp(0.30f, 0.62f, s.seed);
                //  🔴 **쉬는 참을 둔다.** 자리마다 늘 하나씩 떠 있으면 부글거림이 아니라
                //     글자에 낀 **점박이 무늬**가 된다 (09-17 화면).
                //     1.45 주기로 돌려 1 을 넘는 동안은 아무것도 안 뜬다 — 세 번에 한 번꼴로 빈다.
                float t = Mathf.Repeat(now * sp + s.seed * 1.45f, 1.45f);
                if (t > 1f) continue;

                float fin = Mathf.Clamp01(t / 0.12f);               // 나타나고
                float pop = Mathf.Clamp01((t - 0.72f) / 0.28f);     // 끝에서 터진다
                float grow = fin * (1f - pop);
                if (grow <= 0.01f) continue;

                //  🔴 크기를 **고르게 두지 않는다.** 다 같으면 규칙적인 무늬로 보인다 —
                //     끓는 것은 작은 게 잔뜩에 가끔 큰 게 하나 올라온다 (게임의 BubbleFrom 과 같은 규칙).
                //  ⚠️ 0.62 로는 작은 쪽이 거의 안 보였다 (09-17 화면) — 올린다.
                //     다만 1.0 을 넘기면 안 된다: 터질 때 1.75 배까지 부푸는데 그때 획 밖으로 샌다.
                float big = s.seed < 0.18f ? 1.00f : 0.76f;
                //  0.85 를 곱해 둔다 — 터질 때 1.75 배까지 부푸는데, 한계를 꽉 채워 두면 그때 샌다
                float rad = s.r * r.height * 0.85f * big
                          * (0.55f + 0.45f * Mathf.Clamp01(t / 0.72f)) * (1f + 0.75f * pop);
                //  몸 안에서 **위로** 오른다. 여유 안에서만 움직인다
                float rise = (t - 0.5f) * s.r * r.height * 0.5f;

                float cx = r.x + s.u * r.width;
                float cy = r.y + s.v * r.height - rise;
                //  (10-18) 글자판 로고 — 거품도 제 글자를 따라 뜨고 늘고 준다
                var LL = LogoArt.Letters;
                if (LL != null && s.letter >= 0 && s.letter < LL.Length)
                {
                    LogoLetterXf(s.letter, LL.Length, Time.unscaledTime, out float lift, out float lsx, out float lsy, out float la);
                    if (la < 0.99f) continue;
                    var pl = LL[s.letter].place;
                    float lx = r.x + (pl.x + pl.width * 0.5f) * r.width, lb = r.y + (pl.y + pl.height) * r.height;
                    cx = lx + (cx - lx) * lsx;
                    cy = lb - lift * r.height + (cy - lb) * lsy;
                }
                var c = dim; c.a = LogoArt.BubbleMix * grow * fade;
                Shape(new Rect(cx - rad, cy - rad, rad * 2f, rad * 2f), c, disc);
            }

        }

        // ---------------- 로고 애니 (10-18 사장님 "로고도 화질 좋게 애니도") ----------------
        //  🔴 글자마다 따로: ① 처음 뜰 때 하나씩 떨어져 철퍽 ② 6초마다 왼쪽부터 한 번 출렁
        //     ③ 누르면 그 글자가 흔들리고 친구가 높이 뛴다. 친구는 마지막에 i 위로 톡 떨어진다.
        //  ⚠️ 처음 뜨는 연출은 **한 번만** (설정 갔다 올 때마다 다시 떨어지면 거슬린다)
        float _logoIntroAt = -1f, _logoPokeAt = -9f, _logoFriendPokeAt = -9f;
        int _logoPoke = -1;
        const float LogoDropGap = 0.06f, LogoDropT = 0.30f, LogoIntroLead = 0.20f;

        /// 글자 i 의 지금 모양 — 위로 뜬 높이(로고 높이 비율) · 가로 · 세로 배율 · 보이는 정도
        void LogoLetterXf(int i, int n, float now, out float lift, out float sx, out float sy, out float a)
        {
            lift = 0f; sx = sy = 1f; a = 1f;
            float t0 = _logoIntroAt + LogoIntroLead + i * LogoDropGap;
            float u = (now - t0) / LogoDropT;
            if (u < 0f) { a = 0f; return; }
            if (u < 1f)
            {
                //  위에서 점점 빨라지며 떨어진다 (세로로 늘어난 채)
                lift = 1.6f * (1f - u * u);
                sy = 1f + 0.18f * u; sx = 1f - 0.10f * u;
                a = Mathf.Clamp01(u * 4f);
                return;
            }
            //  닿은 뒤 — 납작해졌다 출렁이며 선다 (게임 착지와 같은 성질)
            float tl = now - (t0 + LogoDropT);
            float j = Mathf.Exp(-tl * 6f) * Mathf.Cos(tl * 2.4f * 6.2832f);
            sy = 1f - 0.26f * j; sx = 1f + 0.20f * j;

            //  6초마다 물결 — 처음 연출이 끝난 뒤부터
            float introEnd = _logoIntroAt + LogoIntroLead + n * LogoDropGap + LogoDropT + 1.2f;
            if (now > introEnd)
            {
                float wt = Mathf.Repeat(now - introEnd, 6f) - i * 0.07f;
                if (wt > 0f && wt < 0.42f)
                {
                    float b = Mathf.Sin(wt / 0.42f * Mathf.PI);
                    lift += 0.10f * b;
                    sy *= 1f + 0.06f * b; sx *= 1f - 0.04f * b;
                }
            }
            //  누른 글자 (이웃은 반만)
            if (_logoPoke >= 0)
            {
                float pt = now - _logoPokeAt;
                int dd = Mathf.Abs(i - _logoPoke);
                if (pt < 1.2f && dd <= 2)
                {
                    float k = dd == 0 ? 1f : dd == 1 ? 0.45f : 0.18f;
                    float pj = Mathf.Exp(-(pt - dd * 0.05f) * 5f) * Mathf.Sin(Mathf.Max(0f, pt - dd * 0.05f) * 3.2f * 6.2832f);
                    sy *= 1f + 0.22f * k * pj; sx *= 1f - 0.16f * k * pj;
                }
            }
        }

        /// 글자 자리(로고 안 비율)를 지금 그릴 화면 자리로. 밑동 가운데를 축으로 늘고 준다
        Rect LogoLetterRect(Rect logoR, Rect place, float lift, float sx, float sy)
        {
            float x = logoR.x + place.x * logoR.width, y = logoR.y + place.y * logoR.height;
            float w = place.width * logoR.width, h = place.height * logoR.height;
            float cx = x + w * 0.5f, by = y + h - lift * logoR.height;
            return new Rect(cx - w * sx * 0.5f, by - h * sy, w * sx, h * sy);
        }

        /// 로고 그리기 — 글자판이면 글자마다, 아니면 옛 한 장
        void LogoDraw(Rect logoR, float fade)
        {
            var L = LogoArt.Letters;
            if (L == null) { Shape(logoR, new Color(1, 1, 1, 0.96f * fade), LogoArt.Get()); LogoLife(logoR, 0.96f * fade); return; }
            float now = Time.unscaledTime;
            if (_logoIntroAt < 0f) _logoIntroAt = now;

            //  누르기 — 가장 가까운 글자
            var ev = Event.current;
            if (ev != null && ev.type == EventType.MouseDown && logoR.Contains(ev.mousePosition))
            {
                float best = 1e9f; int bi = -1;
                for (int i = 0; i < L.Length; i++)
                {
                    float cx = logoR.x + (L[i].place.x + L[i].place.width * 0.5f) * logoR.width;
                    float d = Mathf.Abs(cx - ev.mousePosition.x);
                    if (d < best) { best = d; bi = i; }
                }
                _logoPoke = bi; _logoPokeAt = now; _logoFriendPokeAt = now;
                Play(Sfx.Land, 0.5f, 1.15f + 0.03f * bi);
            }
            if (ev != null && ev.type != EventType.Repaint) return;

            var tex = LogoArt.Get();
            var col = new Color(1, 1, 1, 0.96f * fade);
            //  🔴 테를 **전부** 깐 뒤 칠을 얹는다 — 글자마다 테+칠을 그리면 옆 글자 테가 칠을 덮는다
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < L.Length; i++)
                {
                    LogoLetterXf(i, L.Length, now, out float lift, out float sx, out float sy, out float a);
                    if (a <= 0.01f) continue;
                    var c = col; c.a *= a;
                    GUI.color = c;
                    GUI.DrawTextureWithTexCoords(LogoLetterRect(logoR, L[i].place, lift, sx, sy), tex, pass == 0 ? L[i].uvInk : L[i].uvFill);
                }
            GUI.color = Color.white;
            LogoLife(logoR, 0.96f * fade);
            if (LogoArt.HasFriend) LogoFriend(logoR, fade);
        }

        /// (10-18 시안 D) 로고의 i 점 자리에 앉은 친구 — 숨 쉬고 · 깜빡이고 · 가끔 통 뛴다.
        /// 마지막 글자가 떨어진 뒤 톡 떨어져 앉고, 로고를 누르면 높이 뛴다
        void LogoFriend(Rect logoR, float fade)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            float t = Time.unscaledTime;
            var L = LogoArt.Letters;
            int fl = LogoArt.FriendLetter;
            float R = LogoArt.FriendR * logoR.height;
            float cx = logoR.x + LogoArt.FriendU * logoR.width;
            float bottom = logoR.y + LogoArt.FriendV * logoR.height;
            float a = 0.96f * fade;
            //  앉은 글자를 따라 오르내린다 (글자 꼭대기가 움직인 만큼)
            if (L != null && fl >= 0 && fl < L.Length)
            {
                LogoLetterXf(fl, L.Length, t, out float lift, out float sx, out float sy, out float la);
                var pl = L[fl].place;
                float topNow = LogoLetterRect(logoR, pl, lift, sx, sy).y, top0 = logoR.y + pl.y * logoR.height;
                bottom += topNow - top0;
            }
            float hop = 0f, sq = 0.035f * Mathf.Sin(t * 2.2f), sway = 0f;
            //  처음 — 글자가 다 떨어진 뒤 위에서 톡
            float fin = _logoIntroAt + LogoIntroLead + (L != null ? L.Length : 0) * LogoDropGap + LogoDropT + 0.15f;
            float fu = (t - fin) / 0.35f;
            if (fu < 0f) return;
            if (fu < 1f) { hop = R * 6f * (1f - fu * fu); a *= Mathf.Clamp01(fu * 4f); sq = -0.12f; }
            else
            {
                float pk = (t - _logoFriendPokeAt) / 0.7f;
                float hp = Mathf.Repeat(t - fin, 5.2f) / 0.5f;
                if (pk >= 0f && pk < 1f)
                {
                    hop = Mathf.Sin(pk * Mathf.PI) * R * 3.2f;          // 눌렀을 때 — 높이
                    sway = 14f * Mathf.Cos(pk * Mathf.PI);
                }
                else if (hp < 1f)
                {
                    hop = Mathf.Sin(hp * Mathf.PI) * R * 1.3f;
                    sway = 9f * Mathf.Cos(hp * Mathf.PI);     // 오를 때 장식이 뒤로 · 내릴 때 앞으로
                    if (hp < 0.12f) sq = 0.18f * (1f - hp / 0.12f);
                }
                else if (hp < 1.4f) sq = 0.20f * (1f - (hp - 1f) / 0.4f);   // 내려앉으며 눌림
                float land = t - (fin + 0.35f);
                if (land < 0.3f) sq = 0.24f * (1f - land / 0.3f);
            }
            bool blink = Mathf.Repeat(t + 1.3f, 3.7f) < 0.13f;
            float look = Mathf.Sin(t * 0.4f) > 0.6f ? 1f : (Mathf.Sin(t * 0.4f) < -0.6f ? -1f : 0f);
            PalDraw(cx, bottom - hop, R, FriendTints[0], "leaf", sq, look, blink, a, sway);
        }

        void TitleStage(float w, float h)
        {
            //  🔴 왼쪽 아래에 **진짜 플레이어 캐릭터**가 돈다 (09-04 사장님, 시안 2).
            //     뒤의 판을 비추는 게 아니라, 시범 인스턴스로 **작은 판 하나**를 따로 돌린다 —
            //     그래야 큰 판이 비쳐서 지저분해지는 일이 없다.
            float sw2 = w * 0.34f, sh2 = h * 0.34f;
            //  (10-18) 0.055 → 0.09 — 굴 방 왼쪽 벽에 걸려 벽 테가 시범 판 자리만큼 끊겨 보였다
            float sx2 = w * 0.09f, sy2 = h - h * 0.09f - sh2;

            //  (10-18) 방 그림을 먼저 굽는다 — 시범 판 바탕색(_roomDemoCol)이 여기서 정해진다
            var room = LobbyRoomTex((int)w, (int)h, new Rect(sx2, sy2, sw2, sh2));
            if (_guide != null && _guideCam != null)
            {
                if (_guideSlide != GuideTitle || _guide.DemoEdge != _roomDemoCol)
                {
                    _guideSlide = GuideTitle;
                    _guide.DemoEdge = _roomDemoCol;   // 시범 판 둘레도 방 색으로 (네모가 안 보이게)
                    _guide.SetupDemo(_guideCam, TitleMap, TitleKeys, _gravity);
                }
                //  🔴 배경을 타이틀과 **같은 색**으로. 안내판 무대 색(StageBg) 이면
                //     여기서 네모난 상자로 떠 보인다.
                //  (10-18) 로비가 굴 속 방이 됐다 — 시범 판 바탕은 **방 속 그 자리 색** (LobbyRoomTex 가 잰다)
                _guideCam.backgroundColor = _roomDemoCol;
                _guideCam.rect = new Rect(sx2 / w, 1f - (sy2 + sh2) / h, sw2 / w, sh2 / h);
                _guideCam.enabled = true;
            }

            //  🔴 가림막을 **네 조각**으로 — 슬라임 자리만 비운다.
            //     통째로 덮으면 IMGUI 가 카메라보다 위라 슬라임이 가려진다.
            //     (틈을 두면 어느 카메라도 안 지우는 자리가 생긴다 — 딱 붙인다)
            var scrim = BgCol; scrim.a = 1f;
            var st = Solid(scrim);
            GUI.DrawTexture(new Rect(0, 0, w, sy2), st);
            GUI.DrawTexture(new Rect(0, sy2 + sh2, w, h - sy2 - sh2), st);
            GUI.DrawTexture(new Rect(0, sy2, sx2, sh2), st);
            GUI.DrawTexture(new Rect(sx2 + sw2, sy2, w - sx2 - sw2, sh2), st);

            //  🔴 굴 배경도 **같은 네 조각에만** 그린다 (09-16 사장님: 타이틀이 허전하다).
            //  ⚠️ 통째로 그리면 **시범 슬라임을 덮는다** — IMGUI 는 카메라보다 위에 그려지므로,
            //     가림막을 네 조각으로 나눠 슬라임 자리를 비워 둔 것이다. 배경도 같은 사정이다.
            //     오려 낸 조각마다 **그림 전체 자리**를 넘겨야 네 조각이 한 그림으로 이어진다.
            var pieces = new[] {
                new Rect(0, 0, w, sy2),
                new Rect(0, sy2 + sh2, w, h - sy2 - sh2),
                new Rect(0, sy2, sx2, sh2),
                new Rect(sx2 + sw2, sy2, w - sx2 - sw2, sh2) };
            //  🔴 (10-18 사장님 시안 A) 흐린 덩어리(CaveBackdrop) → **굴 속 넓은 방** 그림 (SnakeController.LobbyRoom.cs)
            foreach (var piece in pieces)
            {
                if (piece.width <= 1f || piece.height <= 1f) continue;
                GUI.BeginGroup(piece);
                GUI.DrawTexture(new Rect(-piece.x, -piece.y, w, h), room);
                GUI.EndGroup();
            }

            //  🔴 (10-09 디테일 루프 2) 시범 판 둘레를 **로비 바탕색으로 녹인다**.
            //     시범 판은 가장자리가 어둡게 녹아서, 로비 바탕이 밝아진 뒤로 오려 낸 네모가 검게 드러났다.
            //     IMGUI 는 카메라 위에 그려지므로, 네모 안쪽 가장자리에 바탕색 → 투명 띠를 덮는다.
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                var fade = PixelSprites.Fade().texture;
                float fw = sw2 * 0.24f, fh = sh2 * 0.24f;
                GUI.color = _roomDemoCol;
                GUI.DrawTextureWithTexCoords(new Rect(sx2, sy2, fw, sh2), fade, new Rect(0, 0, 1, 1));            // 왼
                GUI.DrawTextureWithTexCoords(new Rect(sx2 + sw2 - fw, sy2, fw, sh2), fade, new Rect(1, 0, -1, 1)); // 오른
                var m = GUI.matrix;
                //  위 — 왼쪽이 짙은 띠를 시계 방향 90° 돌리면 위쪽이 짙어진다
                var top = new Vector2(sx2 + sw2 * 0.5f, sy2 + fh * 0.5f);
                GUIUtility.RotateAroundPivot(90f, top);
                GUI.DrawTexture(new Rect(top.x - fh * 0.5f, top.y - sw2 * 0.5f, fh, sw2), fade);
                GUI.matrix = m;
                var bot = new Vector2(sx2 + sw2 * 0.5f, sy2 + sh2 - fh * 0.5f);
                GUIUtility.RotateAroundPivot(-90f, bot);
                GUI.DrawTexture(new Rect(bot.x - fh * 0.5f, bot.y - sw2 * 0.5f, fh, sw2), fade);
                GUI.matrix = m;
                GUI.color = Color.white;
            }
            //  (10-18) 천장에서 물이 똑똑 — 로고 · 메뉴 · 친구보다 뒤
            LobbyDrips(w, h);
        }

        void Title(float w, float h)
        {
            TitleStage(w, h);

            //  ---- 시작 연출 : 슬라임이 홈으로 들어가는 동안 글자가 사라진다 ----
            float fade = 1f;
            if (_startAt >= 0f)
            {
                float u = (Time.time - _startAt) / StartShow;
                fade = Mathf.Clamp01(1f - u / 0.26f);        // 글자·단추가 먼저 빠진다
                float cover = Mathf.Clamp01((u - 0.74f) / 0.26f);

                if (cover > 0f)
                {
                    //  마지막에 화면을 덮는다 — 슬라임 자리까지 같이
                    var cc = BgCol; cc.a = cover;
                    GUI.DrawTexture(new Rect(0, 0, w, h), Solid(cc));
                }
                if (u >= 1f)
                {
                    _startAt = -1f;
                    if (_guideCam != null) _guideCam.enabled = false;
                    _title = false;
                    if (_startWhat == 1)
                    {
                        //  목록을 안 거치고 **하던 데로** 바로
                        _menu = false; Load(NextUncleared());
                    }
                    else
                    {
                        //  진행을 지우고 **튜토리얼 판(1-0)으로** 바로. ResetAll 이 Load(0) 한다
                        ResetAll();
                    }
                    return;
                }
            }

            //  ---- 구한 친구들 — 로고 · 메뉴보다 뒤 (SnakeController.Lobby.cs) ----
            LobbyFriends(w, h, fade);

            //  ---- 로고 : 가운데, 위에서 조금 내려온 자리 ----
            //  🔴 **로고는 글자가 아니라 그림이다** (09-16 사장님: "SlimeEscape 를 혹시 텍스트가 아니고
            //     모양으로 만들 수 있어?"). 폰트로 찍은 글자에 장식을 덧붙이던 방식은 세 번 고쳐도 어색했다 —
            //     압정 → 철봉에 나사 → 빨랫줄에 구슬. 글자와 장식이 **따로 놀았기** 때문이다.
            //     이제 LogoArt 가 열한 글자를 획으로 그린다.
            //  ⚠️ **흰색으로 곱한다** — 슬라임 색과 빛 반사가 그림 안에 이미 구워져 있다.
            //     여기서 딴 색을 곱하면 그 색에 물들어 버린다 (09-16 사장님: "슬라임 색으로 바꿔줘 / 빛반사도 좀").
            //  ⛔ 걷어낸 것: 폰트 글자 · 형광 밑줄 · 글자 밑 슬라임 띠 · 흘러내리던 방울
            //     (되돌리려면 커밋 f526725 · 94b2206)
            float logoH = Mathf.Clamp(Mathf.Min(w, h) * 0.150f, 44f, 120f);
            float logoW = logoH * LogoArt.Aspect;
            float maxLogoW = w * 0.62f;
            if (logoW > maxLogoW) { logoW = maxLogoW; logoH = logoW / LogoArt.Aspect; }
            float ly = h * 0.115f;
            var logoR = new Rect(w * 0.5f - logoW * 0.5f, ly, logoW, logoH);
            LogoDraw(logoR, fade);

            //  ---- 고를 것 : 오른쪽 ----
            float rowH = Mathf.Clamp(h * 0.085f, 38f, 64f);
            float colW = Mathf.Clamp(w * 0.30f, 200f, 380f);
            float rx = w - Mathf.Clamp(w * 0.10f, 28f, 120f) - colW;
            float ry = h * 0.44f, gap = rowH * 1.12f;

            //  연출이 도는 동안에는 아무것도 못 누른다 — 두 번 누르면 두 번 넘어간다
            if (_startAt >= 0f) return;

            if (_askWipe)
            {
                WipeWarn(new Rect(rx, ry - rowH, colW, rowH), rowH);

                if (BtnText(new Rect(rx, ry, colW, rowH), "지우고 새로 하기"))
                { _askWipe = false; StartShowBegin(0); return; }
                if (BtnText(new Rect(rx, ry + gap, colW, rowH), "그만두기"))
                { _askWipe = false; return; }
                return;
            }

            if (BtnText(new Rect(rx, ry, colW, rowH), "새로 하기"))
            {
                if (HasSave) { _askWipe = true; return; }
                StartShowBegin(0); return;
            }
            //  이어할 게 없으면 못 누른다 — BtnText 가 흐리게 그린다
            if (BtnText(new Rect(rx, ry + gap, colW, rowH), "이어하기", HasSave))
            { StartShowBegin(1); return; }

            if (BtnText(new Rect(rx, ry + gap * 2f, colW, rowH), "설정"))
            {
                //  🟢 슬라임은 **끄지 않는다** (09-16) — 설정도 같은 무대(TitleStage)를 쓴다.
                //     예전엔 여기서 껐다: "안 끄면 설정 화면 왼쪽에 슬라임이 그대로 남는다" — 이제 그게 바라는 것이다.
                _title = false; _settingsFrom = 0; _settings = true; return;
            }

            //  🔴 웹에서는 **숨긴다** — 브라우저 탭은 게임이 못 닫아서 눌러도 아무 일도 안 일어났다 (09-13)
            if (Application.platform != RuntimePlatform.WebGLPlayer
                && BtnText(new Rect(rx, ry + gap * 3f, colW, rowH), "나가기"))
            {
                //  🔴 웹에서는 아무 일도 안 일어난다 — 브라우저 탭은 게임이 못 닫는다.
                //     윈도우·안드로이드·iOS 에서만 실제로 꺼진다.
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                return;
            }
        }

        /// <summary>
        /// 설정. 🔴 **정말 쓰는 것만** 둔다 — 안 쓰는 항목을 늘어놓으면
        /// 고르는 데 시간만 들고, 저마다 저장·불러오기 자리가 하나씩 는다.
        /// </summary>
        /// 화면 칸 r 이 덮는 중요한 칸 수 — 슬라임 몸 3 · 홈 2 · 남은 조각 1 (힌트 안내 띠 자리 고르기)
        float NoteCover(Rect r)
        {
            if (_cam == null || _L == null || _st == null) return 0f;
            float cell = Screen.height / (2f * _cam.orthographicSize);
            var big = new Rect(r.x - cell * 0.5f, r.y - cell * 0.5f, r.width + cell, r.height + cell);
            float n = 0f;
            System.Func<int, bool> under = c =>
            {
                Vector3 sp = _cam.WorldToScreenPoint(CellPos(c));
                return big.Contains(new Vector2(sp.x, Screen.height - sp.y));
            };
            foreach (int c in _st.Body) if (under(c)) n += 3f;
            foreach (var d in _L.Doors) foreach (int c in d.Cells) if (under(c)) n += 2f;
            for (int i = 0; i < _L.Foods.Count; i++) if (!SnakeEngine.IsEaten(_st, i) && under(_L.Foods[i])) n += 1f;
            return n;
        }

        /// 진행을 지우기 전 경고 한 줄 (타이틀 「새로 하기」 · 설정 「진행 지우기」 같이 씀).
        /// (10-19 루프 31) 타이틀만 가는 옛 글꼴에 **주황빛**이었다 — 주황은 조각 몫(색 규칙) → 무채색 굵은 글자 + 테
        void WipeWarn(Rect r, float rowH)
        {
            const string t = "지금까지 한 것이 지워집니다";
            var ws = new GUIStyle(_sMid) { alignment = TextAnchor.MiddleRight, fontSize = Px(Mathf.Clamp(rowH * 0.36f, 12f, 18f)) };
            if (MenuFontHas(t)) { ws.font = _menuFont; InkText(r, t, ws, new Color(0.78f, 0.81f, 0.80f, 1f), 1f); }
            else { ws.normal.textColor = new Color(1f, 1f, 1f, 0.75f); GUI.Label(r, t, ws); }
        }

        void Settings(float w, float h)
        {
            //  🔴 타이틀과 **같은 무대** (09-16) — 왼쪽이 텅 비어 있었다. 통째로 덮던 가림막 대신
            //     타이틀의 네 조각 가림막을 쓴다. 게임·판 고르기에서 들어와도 같은 슬라임이 돈다.
            TitleStage(w, h);
            LobbyFriends(w, h, 1f);   // (10-11 루프) 로비에서 넘어올 때 친구 · 선반이 사라지지 않게

            //  타이틀과 **같은 짜임**이라야 넘어갈 때 어색하지 않다 — 오른쪽에 글자만.
            var big = new GUIStyle(_sBig)
            {
                fontSize = Px(Mathf.Clamp(Mathf.Min(w, h) * 0.085f, 24f, 64f)),
                alignment = TextAnchor.MiddleCenter,
            };
            if (_menuFont != null) big.font = _menuFont;   // (10-18) 메뉴와 같은 굵은 글자 + 테
            float ly2 = h * 0.17f, lh2 = big.fontSize * 1.6f;
            InkText(new Rect(0, ly2, w, lh2), "설정", big, new Color(0.90f, 0.93f, 0.91f, 1f), 1f);
            float tw3 = big.CalcSize(new GUIContent("설정")).x;
            var rule2 = FrameCol; rule2.a = 0.55f;
            Bar(new Rect(w * 0.5f - tw3 * 0.60f, ly2 + lh2 * 0.86f, tw3 * 1.20f,
                         Mathf.Max(2f, h * 0.0035f)), rule2);

            float bh = Mathf.Clamp(h * 0.085f, 38f, 64f);
            float bw = Mathf.Clamp(w * 0.30f, 200f, 380f);
            float bx = w - Mathf.Clamp(w * 0.10f, 28f, 120f) - bw;
            float by = h * 0.44f, gap = bh * 1.12f;
            //  (10-19 루프 18) 가로 폰에선 끝 단추 「돌아가기」가 화면 바닥에 붙었다 →
            //     제목 아래 ~ 방 바닥선(88%) 위 사이 가운데에 묶음을 둔다 (넉넉한 PC 는 원래 자리). 모자라면 간격을 줄인다
            float top2 = ly2 + lh2 + bh * 0.15f, bot2 = h * 0.88f;
            gap = Mathf.Min(gap, Mathf.Max(bh, (bot2 - top2 - bh * 1.12f) / 4f));
            float stack = bh * 0.12f + gap * 4f + bh;
            by = Mathf.Min(by, top2 + Mathf.Max(0f, (bot2 - top2 - stack) * 0.5f) + bh * 0.12f);

            //  판 안의 소리 조절과 **같은 막대**를 쓴다 — 두 군데 생김새가 다르면 딴 기능처럼 보인다
            var vr = new Rect(bx, by + bh * 0.42f, bw, Mathf.Max(6f, bh * 0.16f));
            if (_mute)
            {
                Shape(vr, HoleCol, PixelSprites.Round().texture);
            }
            else
            {
                float nv2 = VolumeBar(vr, _volume);
                if (!Mathf.Approximately(nv2, _volume))
                {
                    _volume = nv2;
                    PlayerPrefs.SetFloat(VolKey, _volume);   // 저장(Save)은 손을 뗄 때 한 번 — VolumeBar
                }
            }
            var vs = new GUIStyle(_sSmall)
                     { alignment = TextAnchor.MiddleRight, fontSize = Px(Mathf.Clamp(bh * 0.30f, 11f, 16f)) };
            //  (10-18) 메뉴와 같은 굵은 글자 + 테
            string vt = _mute ? "소리 꺼짐" : "소리  " + Mathf.RoundToInt(_volume * 100) + "%";
            var vr2 = new Rect(bx, by - bh * 0.12f, bw, bh * 0.50f);
            if (MenuFontHas(vt)) { vs.font = _menuFont; InkText(vr2, vt, vs, new Color(0.90f, 0.93f, 0.91f, 1f), _mute ? 0.35f : 1f); }
            else { vs.normal.textColor = new Color(1, 1, 1, _mute ? 0.30f : 0.72f); GUI.Label(vr2, vt, vs); }

            if (BtnText(new Rect(bx, by + gap, bw, bh), _mute ? "소리 켜기" : "음소거"))
            {
                _mute = !_mute;
                PlayerPrefs.SetInt(MuteKey, _mute ? 1 : 0); PlayerPrefs.Save();
            }
            //  (10-19 루프 31) 지우기를 물을 땐 이 자리에 **무엇이 지워지는지** 적는다 — 전엔 단추 글만 「정말 지웁니다」로 바뀌었다
            if (_askReset) WipeWarn(new Rect(bx, by + gap * 2f, bw, bh), bh);
            else if (BtnText(new Rect(bx, by + gap * 2f, bw, bh), "조작 안내 다시 보기"))
            { _settings = false; _intro = true; _introFrom = 3; return; }

            if (_askReset)
            {
                if (BtnText(new Rect(bx, by + gap * 3f, bw, bh), "정말 지웁니다"))
                {
                    _settings = false; ResetAll();
                    //  지우고 나면 타이틀로 — 거기서 이어하기가 흐려진 걸 봐야 지워진 게 보인다
                    _title = true; _guideSlide = -1;
                    return;
                }
                if (BtnText(new Rect(bx, by + gap * 4f, bw, bh), "그만두기"))
                { _askReset = false; return; }
            }
            else
            {
                if (BtnText(new Rect(bx, by + gap * 3f, bw, bh), "진행 지우기"))
                { _askReset = true; return; }
                if (BtnText(new Rect(bx, by + gap * 4f, bw, bh), "돌아가기"))
                {
                    _settings = false;
                    if (_settingsFrom == 2) _menu = true;
                    else if (_settingsFrom == 1) { }        // 판으로 그냥 돌아간다
                    else _title = true;
                    return;
                }
            }
        }

        void Intro(float w, float h)
        {
            float s = Mathf.Clamp(h * 0.055f, 22f, 52f);          // 색 조각 한 변
            float gap = s * 1.5f;
            float y = h * 0.5f - gap * 2.6f;
            //  🔴 (10-09 디테일 루프 7) 설명 묶음을 **글 길이에 맞춰 가운데**에 둔다.
            //     전에는 왼쪽 끝(가운데 - 320)에 붙어 있어 제목 · 조작 줄(가운데 정렬)과 어긋나 왼쪽으로 쏠렸다.
            string[] lines = { "이게 나. 한 칸씩 움직인다", "조각을 먹으면 몸이 길어진다",
                               "여기를 몸으로 채운다. 남아도 모자라도 안 된다", "머리의 마름모가 여기 앉아야 끝난다" };
            float maxW = 0f;
            foreach (var ln in lines) maxW = Mathf.Max(maxW, _sMid.CalcSize(new GUIContent(ln)).x);
            float blockW = s * 1.5f + maxW;
            float x = Mathf.Max(16f, w * 0.5f - blockW * 0.5f);

            //  🔴 판 위에 **그냥 겹쳐 그리고 있었다** — 설명 글이 뒤의 판(홈·조각)과 섞여 안 읽혔다 (09-13 화면).
            //  ⚠️ (10-09) 0.94 로 덮었더니 뒤 판이 **흐린 네모로 비쳐** 지저분했다 → 완전히 덮는다.
            var veil = BgCol; veil.a = 1f;
            Tex(new Rect(0, 0, w, h), veil);
            //  (10-18 다듬기 루프 3) 단색 덮개 → 로비와 같은 **굴 속 방** (설명 카드는 그 위에 또렷하게)
            GUI.DrawTexture(new Rect(0, 0, w, h), LobbyRoomTex((int)w, (int)h, Rect.zero));
            //  설명 네 줄 뒤에 옅은 카드 — 한 묶음으로 읽히게
            var cardR = new Rect(x - s * 0.9f, y - s * 0.75f, blockW + s * 1.8f, gap * 3f + s * 2.5f);
            InkBehind(cardR, PixelSprites.Soft().texture, 1f);
            Shape(cardR, veil, PixelSprites.Soft().texture);   // 카드는 반투명이라 테두리 판이 비치지 않게 바탕을 한 겹 다시
            Shape(cardR, new Color(1f, 1f, 1f, 0.045f), PixelSprites.Soft().texture);

            //  (10-18 다듬기 루프 3) 제목도 메뉴와 같은 굵은 글자 + 테
            var tS = new GUIStyle(_sBig) { fontSize = Px(Mathf.Clamp(s * 0.85f, 22f, 44f)) };
            if (_menuFont != null) tS.font = _menuFont;
            InkText(new Rect(0, y - gap * 2.1f, w, s * 1.6f), "슬라임 탈출", tS, new Color(0.90f, 0.93f, 0.91f, 1f), 1f);

            //  글 폭은 **화면 안에서** 잰다 — 620 고정이라 세로 폰(390)에서 오른쪽이 잘렸다 (09-13).
            float tw = w - (x + s * 1.5f) - 16f;
            Row(x, y, s, BodyCol, new Color(0, 0, 0, 0), lines[0], _sMid, false, tw);
            y += gap;
            Row(x, y, s, Floor, FoodCol, lines[1], _sMid, false, tw);
            y += gap;
            //  🔴 홈 테두리는 **FrameCol**(형광 초록)이다. HoleEdge 는 칸이 앉을 때
            //     한 번 번쩍이는 색이라, 여기 쓰면 게임에 없는 색을 가르치게 된다.
            Row(x, y, s, FrameCol, HoleCol, lines[2], _sMid, false, tw);
            y += gap;
            Row(x, y, s, HoleCol, CoreCol, lines[3], _sMid, true, tw);
            y += gap * 1.5f;

            string keys = Touchy ? "버튼으로 움직인다  ·  되돌리기는 몇 번이든 된다"
                                 : "← ↑ ↓ →  움직이기      Z  되돌리기      R  처음부터";
            GUI.Label(new Rect(0, y, w, s), keys, Fit(_sMid, keys, w - 32f));
            //  ⛔ 여기 있던 「처음부터 다시」(진행 초기화) 단추를 뺐다 (09-13, todo 「없어야 할 것」).
            //     규칙을 보러 ? 로 들어오는 자리라 실수로 누르기 쉬웠고, 초기화가 세 군데였다.
            //     지우는 길은 타이틀 「새로 하기」(물어봄) · 설정 「진행 지우기」 둘로 충분하다.

            //  (10-19 루프 32) 화면 아래에 못박아 두었더니 굴 방 **바닥 테두리 선이 글자를 가로질렀다** →
            //     조작 안내 바로 아래, 바닥선(약 86%) 위에서 멈춘다
            GUI.Label(new Rect(0, Mathf.Min(y + s * 1.8f, h * 0.86f - s), w, s),
                Touchy ? "화면을 누르면 시작" : "아무 키나 누르면 시작", _sSmall);
        }

        //  ⛔ Styles 는 SnakeController.Widgets.cs 로 옮겼다 (09-17 리팩토링).

        // ---- 화면 넘김 (09-16 다듬기 4단계) ----
        //  🔴 화면이 바뀔 때 새 화면이 **배경색에서 스며 나온다** (0.22초). 전에는 뚝 끊겨 바뀌었다 —
        //     판 고르기 → 판, 판 → 다음 판, 판 → 목록이 한 프레임에 통째로 갈려서 "튄다".
        //  ⚠️ 넘기지 않는 것: 타이틀 ↔ 설정 (같은 무대라 슬라임만 한 번 어두워진다) ·
        //     결과 화면 (별이 하나씩 박히는 제 등장이 있다).
        //  타이틀 → 판은 시작 연출이 배경색으로 **다 덮은 뒤** 넘어가므로, 여기서 스며 나오면 한 줄로 이어진다.
        //  🔴 조작 안내로 **어디서** 들어왔나 — 0 첫 실행 · 1 판 · 2 판 고르기 · 3 설정 (09-16 사장님:
        //     "조작 안내 들어가면 어디서 들어가든 판이 판 목록으로 가짐"). 나갈 때 그 자리로 돌려보낸다.
        int _introFrom;
        //  🔴 힌트 아이콘이 **나타난 시각**. 나타날 때 한 번 번쩍이려고 둔다
        //     (09-16 사장님: "? 왼쪽에 **번쩍 하면서** 아이콘으로 표시되는 게 나을듯").
        float _hintAt = -9f;
        bool _hintWasStuck;
        const float HintFlash = 1.8f;   // 번쩍이 가라앉기까지

        int _room = -1;              // 지금 방 — 0 판 · 1 타이틀/설정 · 2 판 고르기 · 3 안내 화면
        int _roomLevel = -1;         // 판이면 몇 번째 판인가 (판이 바뀌어도 넘긴다)
        float _roomAt = -9f;         // 방이 바뀐 시각
        const float RoomFade = 0.22f;

        void OnGUI()
        {
            OnGUIBody();
            //  🔴 몸통(OnGUIBody)은 화면마다 **중간에 return** 한다 — 넘김 막을 거기 넣으면 화면마다 빠진다.
            //     그래서 몸통이 다 그린 **뒤에** 여기서 한 번 덮는다.
            if (_demo || Event.current.type != EventType.Repaint) return;
            int room = (_title || _settings) ? 1 : _menu ? 2 : _intro ? 3 : 0;
            int lv = room == 0 ? _index : -1;
            if (room != _room || lv != _roomLevel)
            {
                //  결과 화면에서 다음 판으로 넘어갈 때도 판 번호가 바뀌므로 여기서 걸린다 — 그건 넘겨도 된다
                if (_room != -1) _roomAt = Time.unscaledTime;
                _room = room; _roomLevel = lv;
            }
            float u = (Time.unscaledTime - _roomAt) / RoomFade;
            if (u < 1f)
            {
                var c = BgCol;
                c.a = 1f - u * (2f - u);          // 빨리 걷히다 끝에 부드럽게 (ease-out)
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Solid(c));
            }

            //  🔴 **굴에 들어섰다고 알린다** (09-16 사장님: "굴 바뀌는 게 약하다").
            //     굴이 바뀐 판에 들어설 때만 한 번, 굴 번호와 이름이 떴다 사라진다.
            //  🔴 **여기가 맨 끝이다.** 판 화면 그리는 도중에 불렀더니 뒤에 오는 홈 점·걸음/커트 줄이
            //     그 위로 올라와 글자가 포개졌다 (09-17 폰 화면). 다 그린 뒤에 얹어야 안 덮인다.
            //     넘김 막보다도 뒤다 — 화면이 바뀌며 스며 나오는 동안에도 알림은 보여야 한다.
            if (room == 0) CaveBanner(Screen.width, Screen.height);
            //  판 걸러내기 표 — 개발자 모드에서만 뜬다 (09-20)
            PickHud(Screen.width, Screen.height);
        }

        void OnGUIBody()
        {
            if (_demo) return;          // 시범은 판만 보여준다. 글자는 본판이 그린다.
            //  스크립트가 다시 읽힌 직후 한 프레임은 판이 없다 — Update 가 곧 다시 연다 (09-15)
            if (_L == null || _st == null) return;
            //  🔴 안내판이 안 뜨는 판에서는 시범 카메라를 꺼둔다.
            //     안 끄면 화면 한 귀퉁이에 시범이 그대로 남는다.
            //  타이틀은 시범을 **직접 켠다** (아래 Title 참고). 여기서 끄면 안 된다.
            //  설정도 같은 무대를 쓴다 (09-16, TitleStage) — 설정을 나가면 다음 프레임에 여기서 꺼진다.
            if (_guideCam != null && _guideCam.enabled && !_title && !_settings
                && (!Def.tutorial || _menu || _intro))
                _guideCam.enabled = false;
            Styles();
            float w = Screen.width, h = Screen.height;
            var def = Def;
            int filled = SnakeEngine.Filled(_L, _st);
            int need = _L.Target.Count;

            //  🔴 타이틀·설정이 제일 앞이다. 뒤에 두면 판 화면이 먼저 그려져
            //     한 프레임 깜빡인다.
            if (_title)   { Title(w, h); return; }
            if (_settings) { Settings(w, h); return; }

            if (_intro)
            {
                Intro(w, h);
                // 버튼을 눌렀으면 GUI.Button이 이미 먹었다. 그 밖을 눌렀을 때만 닫는다
                if (Event.current.type == EventType.MouseDown && !_askReset) CloseIntro();
                return;
            }

            if (_result) { Result(w, h); return; }
            if (_menu) { Menu(w, h); return; }

            // ---- 다 깼으면 결과만 보여준다 ----
            //    🔴 WebGL은 파일을 못 쓴다. 이 화면이 기록을 돌려받는 유일한 통로다.
            if (_allDone)
            {
                //  🔴 (10-18 사장님 엔딩 시안 A) 먼저 「굴 밖으로」 장면 (SnakeController.Ending.cs).
                //     아무 키나 누르면 아래의 친구 시험용 기록 표로 넘어온다
                if (!_endTable) { EndingScene(w, h); return; }
                //  (10-19 루프 33) 표로 넘어오면 덮개가 없어 **마지막 판이 표 뒤로 비쳤다** → 엔딩 배경을 어둡게 깐다
                if (Event.current.type == EventType.Repaint)
                {
                    GUI.DrawTexture(new Rect(0, 0, w, h), EndingTex((int)w, (int)h));
                    GUI.DrawTexture(new Rect(0, 0, w, h), Solid(new Color(BgCol.r, BgCol.g, BgCol.b, 0.86f)));
                }
                GUI.Label(new Rect(0, 40, w, 30), "다 깼습니다. 고맙습니다!", _sBig);
                GUI.Label(new Rect(0, 74, w, 24),
                    "이 화면을 찍어서 보내주세요", _sMid);
                // 🔴 표는 줄이 밀리면 안 된다. 화면 폭에 맞춰 상자를 잡고 글씨를 줄인다.
                //    (08-30: 좁은 화면에서 머리글이 세 줄로 접혀 판을 덮었다)
                float bw = Mathf.Min(w - 32f, 620f);
                float bh = Mathf.Min(h - 190f, 74f + 20f * (SnakeLog.Runs.Count + 2));
                var box = new Rect(w * 0.5f - bw * 0.5f, 104f, bw, bh);
                GUI.Box(box, GUIContent.none);
                var tbl = new GUIStyle(_sSmall)
                {
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = false,
                    fontSize = Mathf.Clamp(Mathf.RoundToInt(bw / 36f), 9, 15),
                };
                tbl.normal.textColor = new Color(1f, 1f, 1f, 0.78f);
                //  (10-22 루프 89) 칸에 드는 줄 수만큼 — 넘치면 최근 판만 (머리글 한 줄 빼고)
                float lineH = Mathf.Max(1f, tbl.lineHeight);
                int fitRows = Mathf.Max(1, Mathf.FloorToInt((box.height - 44f) / lineH) - 1);
                GUI.Label(new Rect(box.x + 12, box.y + 8, box.width - 24, box.height - 44),
                          SnakeLog.Table(fitRows), tbl);
                GUI.Label(new Rect(box.x + 12, box.yMax - 32, box.width - 24, 24),
                          SnakeLog.Summary(), tbl);
                GUI.Label(new Rect(0, h - 56, w, 22),
                    "재미있었는지 · 어디서 막혔는지 · 그만두고 싶었는지 한 줄만 적어주시면 큰 도움이 됩니다", _sMid);
                GUI.Label(new Rect(0, h - 32, w, 20), "R  처음부터 다시", _sSmall);
                return;
            }

            // 🔴 가르치는 판은 **오른쪽 안내판이 전부**다. 판 위에는 아무것도 안 얹는다.
            //    제목·남은 홈·걸음·커트가 네 줄로 쌓여 어디를 볼지 몰랐다 (08-31).
            //  🔴 튜토리얼 판은 여기서 **빠져나간다.** 띠를 아래에 두면 안 그려진다
            //     (09-04 사장님: "튜토리얼 스테이지에서는 버튼 안 보여").
            if (def.tutorial)
            {
                //  🔴 여기서 매 프레임 NullReferenceException 이 났다 (09-05 에디터 로그에서
                //     한 판에 8575건). 스택이 OnGUI 한 줄뿐이라 어느 문장인지 못 집었다.
                //     원인으로 짚은 것은 **지워진 그림**이다 (PixelSprites 에 HideAndDontSave 가
                //     없었다). 고쳤지만 확인은 못 했으니, **한 번만** 자세히 남겨 다음에 알게 한다.
                //     ⚠️ 삼키는 게 아니라 **한 줄로 줄이는 것**이다 — 8575줄이면 아무도 안 본다.
                try { Guide(w, h); }
                catch (System.Exception e)
                {
                    if (!_guideBlew) { _guideBlew = true; Debug.LogError("[안내판] " + e); }
                }
                string ts0 = "";
                int tg = Stars(def);
                for (int k = 0; k < 3; k++) ts0 += k < tg ? "★" : "☆";
                TopBar(w, h, def.id + "   " + ts0, () => { _menu = true; _volPanel = false; }, true, true);
                //  🔴 손가락 패드도 그린다 (09-08 사장님). 여기서 빠져나가느라 안 그려져
                //     **처음 만지는 사람에게 되돌리기가 아예 없었다.**
                //     ⚠️ 폭을 게임이 차지한 만큼만 준다 — 안 그러면 오른쪽 안내판을 덮는다.
                //     세로일 때는 안내판이 **아래 띠**라 패드는 그 위 자리만 쓴다 (09-12).
                if (Touchy && !_replay)
                {
                    if (Tall(w, h)) Pad(w, h * (1f - GuideH));
                    else Pad(w * (1f - GuideW), h);
                }
                if (_volPanel) VolumeModal(w, h);
                return;
            }

            // ---- 플레이어가 보는 것 : 번호 · 남은 홈 · 조작. 그게 전부다 ----
            // 🔴 판 이름은 없앴다. 생성기가 붙인 이름은 열네 판이 전부 "홈 하나"라
            //    되풀이되는 이름은 없느니만 못했다 (08-31 사장님: "너무 다 짜쳐서").
            //  🔴 상단 띠 — **나가는 길**이 여기 있다. 이기든 지든 늘 보인다.
            //  ⚠️ 여기에 def.id 를 _sBig 로 또 찍고 있었다 — 띠 이름표 뒤로 **흐린 판 이름이 겹쳐** 보였다 (09-13 화면).
            //     띠를 먼저 그려 그 **실제 높이**를 받고, 점·걸음 줄을 그 아래에 둔다.
            //     42·66 고정 픽셀이었을 때 폰(띠가 커진다)에서 "문 0/2" 가 ? 단추와 겹쳤다.
            float barY;
            {
                string stars = "";
                int got = Stars(def);
                for (int k = 0; k < 3; k++) stars += k < got ? "★" : "☆";
                barY = TopBar(w, h, def.id + "   " + stars, () => { _menu = true; _volPanel = false; }, true, true);
            }

            //  ⛔ 굴 알림(CaveBanner)은 **OnGUI 맨 끝**으로 옮겼다.
            //     여기(띠 바로 뒤)에서 그렸더니 **뒤에 오는 홈 점·걸음/커트 줄이 그 위에 올라와**
            //     글자가 포개져 안 읽혔다 (09-17 폰 844x390 화면). 맨 마지막에 그려야 안 덮인다.

            //  🔴 (10-09 디테일 루프 3) **정보 한 줄 · 알약 하나** — 글자 원(○●) · 「문 0/2」 · 걸음/커트가
            //     두 줄로 흩어져 판 위 허공에 떠 있었다. 어두운 알약 하나에 모은다:
            //       [ ● ● ○ ○ ○ │ 문 0/2 │ ☆ 0걸음 · 커트 15 ]
            //     홈 점은 글자가 아니라 **도형 점**으로 — 채운 칸은 홈 테 색으로 밝다.
            //     ⚠️ 칸이 많으면(14 넘게) 점 대신 「채움 n/m」 글로 줄인다 — 알약이 화면을 가로지른다.
            {
                var st = new GUIStyle(_sSmall) { alignment = TextAnchor.MiddleLeft };
                //  (10-18 다듬기 루프 6) 메뉴 · 이름표와 같은 둥근 글꼴로 맞춘다 — 작아서 테는 안 두르고 밝기만 올린다
                if (_menuFont != null) { st.font = _menuFont; st.fontSize = Px(14f * _uiScale); SetTextCol(st, new Color(0.86f, 0.90f, 0.89f, 0.92f)); }
                float ph = Mathf.Max(24f, 26f * _uiScale), pad = 12f * _uiScale, gapX = 10f * _uiScale;
                float dot = Mathf.Max(7f, 9f * _uiScale), dg = 5f * _uiScale;
                bool useDots = need <= 14;
                string fillTxt = useDots ? null : "채움 " + filled + "/" + need;
                string doorTxt = null;
                if (_L.Doors.Count > 1)
                {
                    int openCount = 0;
                    for (int i = 0; i < _L.Doors.Count; i++) if ((_st.Dm & (1 << i)) != 0) openCount++;
                    doorTxt = "문 " + openCount + "/" + _L.Doors.Count;
                }
                string stepTxt = null;
                if (_L.Star >= 0 || def.cut > 0)
                {
                    stepTxt = _steps + "걸음";   // (10-10) 앞의 ★/☆ 는 친구 아이콘으로 — 아래에서 그린다
                    if (def.cut > 0) stepTxt += "  ·  커트 " + def.cut;
                }
                float w0 = useDots ? need * (dot + dg) - dg : st.CalcSize(new GUIContent(fillTxt)).x;
                float w1 = doorTxt != null ? st.CalcSize(new GUIContent(doorTxt)).x : 0f;
                float fic = _L.Star >= 0 ? ph * 0.74f : 0f;                  // 친구 아이콘 자리
                float sep = gapX * 2f + 1f;
                //  (10-19 루프 26) 친구 아이콘이 「0걸음」에 붙어 걸음 아이콘처럼 읽혔다 → 제 칸을 따로 (구분선)
                float w2 = stepTxt != null ? st.CalcSize(new GUIContent(stepTxt)).x + (fic > 0f ? fic * 0.8f + sep : 0f) : 0f;
                float pw = pad * 2f + w0 + (doorTxt != null ? sep + w1 : 0f) + (stepTxt != null ? sep + w2 : 0f);
                float px = w * 0.5f - pw * 0.5f, py = barY + 6f * _uiScale;
                var pill = BgCol; pill.a = 1f;   // 불투명 — 반투명이면 양 끝 반원과 겹치는 자리가 진해진다
                //  ⚠️ Round 를 길게 늘이면 끝이 **렌즈 모양**이 된다 (10-09 화면) — 가운데 네모 + 양 끝 반원
                PillInk(new Rect(px, py, pw, ph), 1f);
                Shape(new Rect(px + ph * 0.5f, py, pw - ph, ph), pill, Solid(Color.white));
                Shape(new Rect(px, py, ph, ph), pill, PixelSprites.Disc().texture);
                Shape(new Rect(px + pw - ph, py, ph, ph), pill, PixelSprites.Disc().texture);
                float x = px + pad, cy = py + ph * 0.5f;
                if (useDots)
                {
                    var on = RailOf(0);
                    for (int i = 0; i < need; i++)
                    {
                        var dr = new Rect(x + i * (dot + dg), cy - dot * 0.5f, dot, dot);
                        if (i < filled) Shape(dr, on, PixelSprites.Disc().texture);
                        else
                        {
                            Shape(dr, new Color(1f, 1f, 1f, 0.35f), PixelSprites.Disc().texture);
                            var inner = new Rect(dr.x + dot * 0.22f, dr.y + dot * 0.22f, dot * 0.56f, dot * 0.56f);
                            var hole = BgCol; hole.a = 1f; Shape(inner, hole, PixelSprites.Disc().texture);
                        }
                    }
                }
                else GUI.Label(new Rect(x, py, w0 + 4f, ph), fillTxt, st);
                x += w0;
                var sepCol = new Color(1f, 1f, 1f, 0.16f);
                if (doorTxt != null)
                {
                    x += gapX; Bar(new Rect(x, cy - ph * 0.28f, 1f, ph * 0.56f), sepCol); x += 1f + gapX;
                    GUI.Label(new Rect(x, py, w1 + 4f, ph), doorTxt, st); x += w1;
                }
                if (stepTxt != null)
                {
                    x += gapX; Bar(new Rect(x, cy - ph * 0.28f, 1f, ph * 0.56f), sepCol); x += 1f + gapX;
                    if (fic > 0f)
                    {
                        FriendIcon(new Rect(x - fic * 0.1f, cy - fic * 0.52f, fic, fic), _st.Sc != 0);
                        x += fic * 0.8f;
                        x += gapX; Bar(new Rect(x, cy - ph * 0.28f, 1f, ph * 0.56f), sepCol); x += 1f + gapX;
                    }
                    GUI.Label(new Rect(x, py, w2 + 4f, ph), stepTxt, st);
                }
            }

            //  ⛔ "몸 N칸 · 홈 M칸" 줄은 일반 판에서 뺐다 (09-12 사장님: "튜토일 때만 알려주면 됨").
            //     튜토리얼은 위에서 빠져나가 오른쪽 안내판의 Coach() 가 같은 걸 말한다.

            // 🔴 지도 대신 **지나온 길**을 보여준다. 어디서 갈렸는지가 남는다.
            //  🔴 몸 길이 줄(88)과 겹치지 않게 내렸다
            if (_dev && _trail.Count > 1)
                GUI.Label(new Rect(0, 110, w, 20),
                    string.Join(" › ", _trail.GetRange(Mathf.Max(0, _trail.Count - 6), Mathf.Min(6, _trail.Count))),
                    _sSmall);

            if (_won)
            {
                var ws = new GUIStyle(_sMid);
                if (_menuFont != null) { ws.font = _menuFont; ws.fontSize = Px(18f * _uiScale); }
                InkText(new Rect(0, h - 44f * _uiScale, w, 28f * _uiScale), "문이 열렸다", ws, new Color(0.90f, 0.93f, 0.91f, 1f), 1f);
            }
            else
            {
                // 🔴 오래 막혔을 때만 도움을 내민다. 처음부터 떠 있으면 아무도 안 푼다.
                if (Stuck)
                {
                    //  ⛔ 힌트 단추는 **위 띠의 ? 왼쪽**으로 옮겼다 — 전구 아이콘이고, 나타날 때 번쩍인다
                    //     (09-16 사장님: *"? 왼쪽에 번쩍 하면서 아이콘으로 표시되는 게 나을듯"*).
                    //     여기 **오른쪽 아래**에 210px 짜리 글자 단추("어느 홈부터? (H)" 등)로 떠 있었다.
                    //     그리는 곳은 위 띠를 그리는 함수다. 단계마다 다르던 글은 아이콘 하나로 합쳤다 —
                    //     눌러 보면 순서대로 열리므로 하는 일은 같다.

                    // 민 방향을 잠깐 크게 보여준다 — 답이 아니라 **다음 한 수**다
                    //  🔴 (10-09 디테일 루프 9) 판 한가운데 금색 큰 글씨 → **머리 옆 화살표 말풍선**.
                    //     가운데 글은 판을 가렸고, 어느 쪽으로 가라는 건지 머리와 떨어져 있어 한 번 더 읽어야 했다.
                    //     말로 해야 하는 것(진 자리 · 몸 놓기)은 판이 아니라 위쪽 정보 줄 아래 알약에 띄운다.
                    if (Time.time - _nudgeShow < 2.2f)
                    {
                        float age = Time.time - _nudgeShow;
                        float fadeA = Mathf.Clamp01(age / 0.15f) * Mathf.Clamp01((2.2f - age) / 0.35f);
                        bool lost = _lostSet != null && _lostSet.IsLost(_st);   // 판별기가 아직 없으면 진 자리로 안 친다
                        if (lost || _nudgeDir == SnakeEngine.Dir.Drop)
                        {
                            string say = lost ? "여긴 이미 진 자리다. 되돌리세요" : "여기서 몸을 놓으세요";
                            var ns2 = new GUIStyle(_sMid) { alignment = TextAnchor.MiddleCenter };
                            ns2.normal.textColor = new Color(StarLit.r, StarLit.g, StarLit.b, fadeA);
                            float tw2 = ns2.CalcSize(new GUIContent(say)).x + 36f * _uiScale, th2 = 30f * _uiScale;
                            var pc = BgCol; pc.a = 0.88f * fadeA;
                            var pr = new Rect(w * 0.5f - tw2 * 0.5f, barY + 42f * _uiScale, tw2, th2);
                            PillInk(pr, fadeA);
                            Shape(new Rect(pr.x + th2 * 0.5f, pr.y, pr.width - th2, th2), pc, Solid(Color.white));
                            Shape(new Rect(pr.x, pr.y, th2, th2), pc, PixelSprites.Disc().texture);
                            Shape(new Rect(pr.xMax - th2, pr.y, th2, th2), pc, PixelSprites.Disc().texture);
                            GUI.Label(pr, say, ns2);
                        }
                        else if (_cam != null)
                        {
                            //  머리 화면 자리 + 한 칸 크기(화소)
                            Vector3 sp = _cam.WorldToScreenPoint(CellPos(_st.Head));
                            float cell = Screen.height / (2f * _cam.orthographicSize);
                            Vector2 dir = _nudgeDir == SnakeEngine.Dir.Up ? Vector2.down
                                        : _nudgeDir == SnakeEngine.Dir.Down ? Vector2.up
                                        : _nudgeDir == SnakeEngine.Dir.Left ? Vector2.left : Vector2.right;
                            float bob = 0.12f * Mathf.Sin(age * 9f);
                            Vector2 c = new Vector2(sp.x, Screen.height - sp.y) + dir * cell * (1.05f + bob);
                            float d = cell * 0.78f;
                            var bub = BgCol; bub.a = 0.9f * fadeA;
                            var ring = StarLit; ring.a = fadeA;
                            InkRing(new Rect(c.x - d * 0.56f, c.y - d * 0.56f, d * 1.12f, d * 1.12f), PixelSprites.Disc().texture, fadeA);
                            Shape(new Rect(c.x - d * 0.56f, c.y - d * 0.56f, d * 1.12f, d * 1.12f), ring, PixelSprites.Disc().texture);
                            Shape(new Rect(c.x - d * 0.5f, c.y - d * 0.5f, d, d), bub, PixelSprites.Disc().texture);
                            var ar = new GUIStyle(_sBig) { alignment = TextAnchor.MiddleCenter, fontSize = Px(Mathf.Clamp(d * 0.62f, 14f, 40f)) };
                            ar.normal.textColor = ring;
                            GUI.Label(new Rect(c.x - d * 0.5f, c.y - d * 0.52f, d, d), "↑↓←→"[(int)_nudgeDir].ToString(), ar);
                        }
                    }
                    string note = _tooBig ? "이 판은 너무 커서 다음 걸음은 못 알려드립니다"
                                : _hint == 1 ? "먼저 채울 홈이 깜빡입니다"
                                : _hint == 2 ? "잿빛 조각은 먹으면 안 됩니다"
                                : _nudges > 0 ? "다음 걸음을 " + _nudges + "번 봤습니다. 이 판은 별 셋을 못 받습니다"
                                : null;
                    //  (10-18 다듬기 루프 7) 가로 폰에서 이 줄이 **판 바닥 위에 겹쳐** 안 읽혔다 — 어두운 알약을 깔고 그 위에.
                    //     긴 줄표(—)는 마침표로 (문구 규칙)
                    if (note != null)
                    {
                        var ns = new GUIStyle(_sSmall) { alignment = TextAnchor.MiddleCenter };
                        if (MenuFontHas(note)) { ns.font = _menuFont; ns.fontSize = Px(14f * _uiScale); }
                        SetTextCol(ns, new Color(0.88f, 0.91f, 0.90f, 0.95f));
                        float nw = ns.CalcSize(new GUIContent(note)).x + 28f * _uiScale, nh = 24f * _uiScale;
                        var nr = new Rect(w * 0.5f - nw * 0.5f, h - 66f * _uiScale, nw, nh);
                        //  (10-19 루프 17) 가로 폰에선 판이 화면 아래까지 차서 이 띠가 **홈 · 몸을 덮었다** →
                        //     아래 · 위(정보 알약 밑) 중 슬라임 · 홈 · 남은 조각을 덜 가리는 쪽에 둔다
                        var top = new Rect(nr.x, 88f * _uiScale, nw, nh);
                        if (NoteCover(top) < NoteCover(nr)) nr = top;
                        PillInk(nr, 0.9f);
                        Pill(nr, new Color(BgCol.r, BgCol.g, BgCol.b, 0.94f));
                        GUI.Label(nr, note, ns);
                    }
                }

                //  (10-23 루프 106) 키보드 교체 판(50판)에 Tab 안내가 없었다 — 폰엔 「바꾸기」 단추가 있는데 PC 는 알 길이 없었다
                if (!Touchy)
                    GUI.Label(new Rect(0, h - 34, w, 22),
                        _L.Pads.Count > 0
                          ? "← ↑ ↓ →      Space  몸 놓기      Z  되돌리기      R  처음부터"
                          : _L.Twin && _L.SwapKey
                          ? "← ↑ ↓ →      Tab  바꾸기      Z  되돌리기      R  처음부터"
                          : "← ↑ ↓ →      Z  되돌리기      R  처음부터", _sSmall);

                // ⛔ 판 아래 안내 문장(Coach)은 일반 판에서 뺐다 (09-12 사장님: "튜토일 때만").
                //    튜토리얼에서는 오른쪽 안내판(Guide)이 그대로 Coach() 를 보여준다.
            }

            //  (10-19 루프 27) 높이 70 에 못박혀 **정보 알약 아랫줄에 겹쳤다** → 힌트 안내 띠와 같은 어두운 알약,
            //     아래 · 위 중 슬라임 · 홈을 덜 가리는 쪽 (NoteCover)
            if (_replay && !_won)   // (루프 28) 문이 열리면 「문이 열렸다」와 겹쳐서 감춘다 — 재생도 끝난 때다
            {
                string rt =$"정답 재생 중  {_replayAt}/{def.sol.Length}  ·  아무 키나 누르면 멈춤";
                var rs = new GUIStyle(_sSmall) { alignment = TextAnchor.MiddleCenter };
                if (MenuFontHas(rt)) { rs.font = _menuFont; rs.fontSize = Px(14f * _uiScale); }
                SetTextCol(rs, new Color(0.88f, 0.91f, 0.90f, 0.95f));
                float rw = rs.CalcSize(new GUIContent(rt)).x + 28f * _uiScale, rh = 24f * _uiScale;
                var rr = new Rect(w * 0.5f - rw * 0.5f, h - 66f * _uiScale, rw, rh);
                var rtop = new Rect(rr.x, 88f * _uiScale, rw, rh);
                if (NoteCover(rtop) < NoteCover(rr)) rr = rtop;
                PillInk(rr, 0.9f);
                Pill(rr, new Color(BgCol.r, BgCol.g, BgCol.b, 0.94f));
                GUI.Label(rr, rt, rs);
            }

            if (Touchy && !_replay) Pad(w, h);

            //  🔴 팝업은 **맨 마지막**에 그린다. 앞에 두면 십자·힌트 단추가 그 위에 얹힌다.
            if (_volPanel) VolumeModal(w, h);

            // ---- 개발자가 보는 것 : F1 ----
            if (!_dev) { if (DevAllowed && !HideDevHint) GUI.Label(new Rect(w - 60, h - 22, 52, 18), "F1", _sSmall); return; }

            GUI.Box(new Rect(12, 12, 620, 82), GUIContent.none);
            GUILayout.BeginArea(new Rect(22, 18, 600, 70));
            bool onCore = _L.Core < 0 || _st.Head == _L.Core;
            GUILayout.Label($"{_index + 1}/{_set.levels.Length}  {def.id}  {_L.W}x{_L.H}" +
                            (Cleared(def.id) ? "  (깬 판)" : "") +
                            $"   ·   홈 {filled}/{need}   ·   길이 {_st.Length}/{need}" +
                            (_L.Core >= 0 ? (onCore ? "   ·   머리 심에 있음" : "") : ""));
            GUILayout.Label($"최단 {def.best}걸음 · 이미 진 상태 {def.lost:0.0}% · 헤맴 {def.wander}" +
                            (_lostSet != null && _lostSet.Ready ? $" · 상태 {_lostSet.States}" : " · (못 잼)") +
                            $"      N/P 판   K 손맛   F3 정답재생   G 중력 {(_gravity ? "켬" : "끔")}");
            GUILayout.Label("기록: " + SnakeLog.Summary() +
                            (_run != null ? $"   ·   지금 판 {Time.time - _runStart:0}초" +
                                            (_run.lostSeconds > 0.5f ? $" (이미 진 상태 {_run.lostSeconds:0}초)" : "") : ""));
            GUILayout.EndArea();

            if (!_showPanel) return;
            var r = new Rect(Screen.width - 322, 12, 310, 212);
            GUI.Box(r, GUIContent.none);
            GUILayout.BeginArea(new Rect(r.x + 12, r.y + 10, r.width - 24, r.height - 20));
            GUILayout.Label("손맛 조절 — K로 닫기");
            K.stepTime = Row("한 칸 시간", K.stepTime, 0.03f, 0.30f);
            K.follow = Row("따라붙는 정도", K.follow, 0f, 1f);
            K.segmentSize = Row("마디 크기", K.segmentSize, 0.5f, 1f);
            K.growPop = Row("길어질 때 부풂", K.growPop, 0f, 0.6f);
            K.fallTime = Row("떨어지는 시간", K.fallTime, 0.03f, 0.50f);
            K.landSquash = Row("착지 눌림", K.landSquash, 0f, 1f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("저장")) { PlayerPrefs.SetString(KnobKey, JsonUtility.ToJson(K)); PlayerPrefs.Save(); }
            if (GUILayout.Button("기본값")) { PlayerPrefs.DeleteKey(KnobKey); K = new Knobs(); }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        static float Row(string label, float v, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(110));
            v = GUILayout.HorizontalSlider(v, min, max, GUILayout.Width(120));
            GUILayout.Label(v.ToString("0.00"), GUILayout.Width(42));
            GUILayout.EndHorizontal();
            return v;
        }
    }
}
