using System.Collections.Generic;
using UnityEngine;

namespace SlimeEscape
{
    // 🔴 (10-10 사장님) **구한 친구들이 로비에 모인다 · 친구가 늘수록 로비가 넓어진다.**
    //    *"다 채워도 될것같다 생각해 자율적으로 움직이는 느낌으로"* · *"로비는 그러면 점점 커지면 좋겠내"*
    //    시안: https://claude.ai/artifact/GRjwfprtPHJqCPKHLnJ5nU (②)
    //    친구 수 = 친구(옛 별)가 있는 판 중 **구하고 깬** 판 수 — 별 기록(StarBit)과 같은 자리라 따로 저장하지 않는다.
    //    화면(IMGUI)에 그린다. 판 그림과 같은 모양 언어 — 검은 테 · 윗면 덮개 · 슬라임과 같은 몸.
    public partial class SnakeController
    {
        /// 시험용 — 0 이상이면 기록 대신 이 수만큼 친구를 세운다 (사진 찍을 때)
        public static int LobbyFriendsDebug = -1;

        //  선반 — 화면 비율 (왼 x · 오른 x · 윗면 y · 몇 마리부터 열리나).
        //  ⚠️ 로고(가운데 위) · 메뉴(오른쪽 가운데) · 시범 판(왼쪽 아래)을 피한 빈 자리에만 둔다.
        static readonly Vector4[] Ledges = {
            new Vector4(0.42f, 0.64f, 0.90f, 0),
            new Vector4(0.46f, 0.60f, 0.73f, 3),
            new Vector4(0.62f, 0.73f, 0.61f, 6),
            new Vector4(0.40f, 0.76f, 0.90f, 10),   // 바닥이 오른쪽으로 넓어진다
            new Vector4(0.04f, 0.19f, 0.31f, 14),   // ⚠️ 메뉴 아래 오른쪽(0.78~0.97, 0.94)에 뒀더니 설정의 「돌아가기」를 가렸다 (10-11 폰 화면) → 왼쪽 위로
            new Vector4(0.44f, 0.56f, 0.55f, 18),
            new Vector4(0.25f, 0.38f, 0.50f, 24),
            new Vector4(0.05f, 0.20f, 0.50f, 32),
            new Vector4(0.80f, 0.95f, 0.33f, 40),
        };
        //  🔴 (10-11 루프) **세로 폰(390×844)** 은 로고 · 메뉴 · 시범 판 자리가 달라 가로용 선반이 메뉴 글자를 덮었다.
        //     세로용 자리 — 로고와 메뉴 사이 위쪽 띠 · 메뉴 왼쪽 · 맨 아래 띠. 첫 줄과 넷째 줄이 바닥(넓어지는 것)
        static readonly Vector4[] LedgesTall = {
            new Vector4(0.30f, 0.65f, 0.95f, 0),
            new Vector4(0.08f, 0.38f, 0.37f, 3),
            new Vector4(0.58f, 0.90f, 0.29f, 6),
            new Vector4(0.05f, 0.95f, 0.95f, 10),
            new Vector4(0.10f, 0.40f, 0.29f, 14),   // ⚠️ 0.23 은 설정 화면의 「설정」 제목을 덮었다
            new Vector4(0.05f, 0.30f, 0.52f, 18),
            new Vector4(0.42f, 0.62f, 0.38f, 24),
            new Vector4(0.05f, 0.35f, 0.64f, 32),
            new Vector4(0.66f, 0.95f, 0.40f, 40),
        };
        bool _palTall;
        static readonly string[] Feats = { "leaf", "sprout", "horn", "bow", "none", "leaf", "sprout", "horn" };

        class Pal { public int p; public float x, y, R, t, dur, tx, face = 1f, hop, sw, swv, px = -1f, py, jx0, jy0, jx1, jy1, blink; public int jp, seed; public string st = "idle", feat; public Color tint; }
        readonly List<Pal> _pals = new List<Pal>();
        readonly List<Vector4> _ledgesOn = new List<Vector4>();
        int _palCount = -1;
        float _palLast = -1f;

        //  🔴 (10-10 루프) 구한 판 번호 — 로비 친구의 색 · 장식을 **판 속에서 구한 그 친구와 같게** 정한다
        //     (Friend.cs: 색 = 판 번호 % 색 수 · 장식 = Feats[(판 번호 × 7 + 3) % 8])
        readonly List<int> _rescuedIdx = new List<int>();

        float _rescuedAt = -9f;
        int _rescuedN;

        int RescuedCount()
        {
            //  ⚠️ 로비를 그릴 때마다 부른다 — 판 전부를 매 프레임 훑지 않게 1초에 한 번만 센다
            if (Time.unscaledTime - _rescuedAt < 1f && _rescuedAt >= 0f) return _rescuedN;
            _rescuedAt = Time.unscaledTime;
            _rescuedN = CountRescued();
            return _rescuedN;
        }

        int CountRescued()
        {
            _rescuedIdx.Clear();
            if (LobbyFriendsDebug >= 0) { for (int i = 0; i < LobbyFriendsDebug; i++) _rescuedIdx.Add(i * 5 + 1); return LobbyFriendsDebug; }
            if (_set == null || _set.levels == null) return 0;
            for (int i = 0; i < _set.levels.Length; i++)
            {
                var lv = _set.levels[i];
                if (lv == null || lv.grid == null || !_recs.TryGetValue(lv.id, out int rec) || rec >= StarBit) continue;
                foreach (var row in lv.grid) if (row != null && row.IndexOf('o') >= 0) { _rescuedIdx.Add(i); break; }
            }
            return _rescuedIdx.Count;
        }

        void LobbySetup(int n)
        {
            _palCount = n;
            _ledgesOn.Clear();
            foreach (var L in (_palTall ? LedgesTall : Ledges)) if (L.w <= n) _ledgesOn.Add(L);
            //  넓은 바닥이 열리면 좁은 첫 선반은 안 그린다 (같은 높이에 겹친다)
            if (n >= 10) _ledgesOn.RemoveAt(0);
            _pals.Clear();
            //  ⚠️ 선반을 무작위로 골랐더니 한 선반에 몰려 겹쳐 섰다 (10-10 45마리 화면).
            //     선반 **넓이만큼** 나눠 앉히고, 선반 안에서도 고르게 띄운다.
            int m = Mathf.Min(n, 60);
            float total = 0f; foreach (var L in _ledgesOn) total += L.y - L.x;
            var per = new int[_ledgesOn.Count]; int given = 0;
            for (int k = 0; k < per.Length; k++) { per[k] = Mathf.FloorToInt(m * (_ledgesOn[k].y - _ledgesOn[k].x) / total); given += per[k]; }
            for (int k = 0; given < m; k = (k + 1) % per.Length) { per[k]++; given++; }
            int i = 0;
            for (int k = 0; k < per.Length; k++)
                for (int j = 0; j < per[k]; j++, i++)
                {
                    var L = _ledgesOn[k];
                    float u = (j + 0.5f) / per[k] + (Hash(i * 7 + 1) - 0.5f) * 0.4f / per[k];
                    _pals.Add(new Pal {
                        p = k, x = Mathf.Lerp(L.x + 0.015f, L.y - 0.015f, u), y = L.z,
                        R = Mathf.Lerp(0.8f, 1.15f, Hash(i * 31 + 5)), t = Hash(i * 53) * 2f, dur = 1f + Hash(i * 59) * 2f,
                        face = Hash(i * 61) < 0.5f ? -1f : 1f, seed = i, blink = Hash(i * 67) * 4f,
                        feat = Feats[Mathf.Abs(LvOf(i) * 7 + 3) % Feats.Length], tint = FriendTints[Mathf.Abs(LvOf(i)) % FriendTints.Length] });
                }
        }

        bool[] _hasFriend;

        /// 이 판에 친구(옛 별 'o')가 있나 — 판 목록에서 한 번만 센다
        bool HasFriend(int li)
        {
            if (_set == null || _set.levels == null) return false;
            if (_hasFriend == null || _hasFriend.Length != _set.levels.Length)
            {
                _hasFriend = new bool[_set.levels.Length];
                for (int i = 0; i < _hasFriend.Length; i++)
                {
                    var g = _set.levels[i] != null ? _set.levels[i].grid : null;
                    if (g != null) foreach (var row in g) if (row != null && row.IndexOf('o') >= 0) { _hasFriend[i] = true; break; }
                }
            }
            return li >= 0 && li < _hasFriend.Length && _hasFriend[li];
        }

        /// 판 고르기 마디 위 친구 표시 — 구했으면 그 판 친구 얼굴(색 · 장식은 판 속과 같은 식), 아니면 작은 수정
        void NodeFriend(Rect r, bool got, int li)
        {
            if (got)
            {
                var tint = FriendTints[Mathf.Abs(li) % FriendTints.Length];
                string feat = Feats[Mathf.Abs(li * 7 + 3) % Feats.Length];
                PalDraw(r.center.x, r.yMax, r.width * 0.5f, tint, feat, 0f, 0f, false, 1f);
            }
            else
            {
                //  🔴 (10-12 사장님 "쭉 해봐" · 시안 B) 작은 회색 수정이 별 옆에서 묻혔다 →
                //     조금 크게 · **밝은 테** · 몇 초에 한 번 별빛처럼 반짝 (판마다 박자를 어긋낸다)
                //     https://claude.ai/artifact/XfsaMZpnfVR7yWFS6rDVjZ
                EnsureHex();
                var c0 = r.center;
                float s = r.height * 1.2f;
                var hr = new Rect(c0.x - s * 0.4f, c0.y - s * 0.5f, s * 0.8f, s);
                Shape(new Rect(hr.x - 1.5f, hr.y - 1.5f, hr.width + 3f, hr.height + 3f), InkCol, _hexSolid.texture);
                //  (10-19 루프 22) 속이 빈 수정은 판 안의 「친구가 갇힌 수정」과 이어지지 않았다 → 안에 그 친구를 흐리게
                {
                    var tint = FriendTints[Mathf.Abs(li) % FriendTints.Length];
                    string feat = Feats[Mathf.Abs(li * 7 + 3) % Feats.Length];
                    PalDraw(c0.x, hr.yMax - s * 0.20f, hr.width * 0.30f, tint, feat, 0f, 0f, false, 0.75f);
                }
                Shape(hr, new Color(0.80f, 0.86f, 0.92f, 0.30f), _hexSolid.texture);
                Shape(hr, new Color(0.96f, 0.98f, 1f, 1f), _hexRing.texture);
                float ph = Mathf.Repeat(Time.unscaledTime * 0.45f + li * 0.37f, 1f);
                if (ph < 0.12f)
                {
                    float a = 1f - ph / 0.12f, len = s * (0.35f + 0.25f * (1f - a)), th = Mathf.Max(1.2f, s * 0.07f);
                    var sc = new Color(1f, 1f, 1f, a);
                    var sp = new Vector2(hr.xMax - s * 0.12f, hr.y + s * 0.18f);
                    Shape(new Rect(sp.x - len * 0.5f, sp.y - th * 0.5f, len, th), sc, Solid(Color.white));
                    Shape(new Rect(sp.x - th * 0.5f, sp.y - len * 0.5f, th, len), sc, Solid(Color.white));
                }
            }
        }

        int LvOf(int i) => i < _rescuedIdx.Count ? _rescuedIdx[i] : i;

        /// 같은 선반에서 x 가까이에 친구가 몇이나 있나 — 걸어갈 곳은 덜 붐비는 쪽으로
        int Crowd(int p, float x, Pal self)
        {
            int c = 0;
            foreach (var o in _pals) if (o != self && o.p == p && Mathf.Abs(o.x - x) < 0.03f) c++;
            return c;
        }

        void PalPick(Pal a)
        {
            float r = Random.value; a.t = 0f;
            var L = _ledgesOn[a.p];
            if (r < 0.40f) { a.st = "idle"; a.dur = 0.8f + Random.value * 2.4f; }
            else if (r < 0.84f)
            {
                a.st = "walk";
                //  후보 셋 중 덜 붐비는 곳
                float best = a.x; int bc = int.MaxValue;
                for (int k = 0; k < 3; k++)
                {
                    float cx = Mathf.Clamp(a.x + (Random.value - 0.5f) * 0.22f, L.x + 0.015f, L.y - 0.015f);
                    int cc = Crowd(a.p, cx, a);
                    if (cc < bc) { bc = cc; best = cx; }
                }
                a.tx = best;
                a.face = a.tx > a.x ? 1f : -1f;
            }
            else
            {
                //  다른 선반으로 — 가로로 겹치고 높이 차가 적당한 곳
                var opts = new List<int>();
                for (int i = 0; i < _ledgesOn.Count; i++)
                {
                    var Q = _ledgesOn[i];
                    if (i == a.p || a.x < Q.x - 0.06f || a.x > Q.y + 0.06f || Mathf.Abs(Q.z - L.z) > 0.24f) continue;
                    opts.Add(i);
                }
                if (opts.Count == 0) { a.st = "idle"; a.dur = 1f; return; }
                int q = opts[Random.Range(0, opts.Count)];
                var Qd = _ledgesOn[q];
                a.st = "jump"; a.jx0 = a.x; a.jy0 = a.y; a.jp = q; a.jy1 = Qd.z; a.dur = 0.75f;
                a.jx1 = Mathf.Clamp(a.x + (Random.value - 0.5f) * 0.06f, Qd.x + 0.015f, Qd.y - 0.015f);
                a.face = a.jx1 > a.x ? 1f : -1f;
            }
        }

        void PalStep(Pal a, float dt, float w, float h)
        {
            a.t += dt;
            if (a.st == "idle") { a.hop = 0f; if (a.t > a.dur) PalPick(a); }
            else if (a.st == "walk")
            {
                float d = a.tx - a.x, sp = 0.045f;
                if (Mathf.Abs(d) < 0.002f) { PalPick(a); return; }
                a.x += Mathf.Sign(d) * Mathf.Min(Mathf.Abs(d), sp * dt);
                a.hop = Mathf.Abs(Mathf.Sin(a.t * 7.5f)) * 0.55f;
            }
            else if (a.st == "jump")
            {
                float u = Mathf.Min(1f, a.t / a.dur);
                a.x = Mathf.Lerp(a.jx0, a.jx1, u);
                float peak = Mathf.Min(a.jy0, a.jy1) - 0.10f;
                a.y = (1 - u) * (1 - u) * a.jy0 + 2 * (1 - u) * u * peak + u * u * a.jy1;
                a.hop = 0f;
                if (u >= 1f) { a.p = a.jp; a.y = a.jy1; a.st = "land"; a.t = 0f; a.dur = 0.25f; }
            }
            else if (a.st == "land") { a.hop = 0f; if (a.t > a.dur) { a.st = "idle"; a.t = 0f; a.dur = 0.6f + Random.value; } }
        }

        /// 타이틀에서 TitleStage 다음 · 로고 앞에 부른다
        void LobbyFriends(float w, float h, float fade)
        {
            int n = RescuedCount();
            bool tall = Tall(w, h);
            if (n != _palCount || tall != _palTall) { _palTall = tall; LobbySetup(n); }
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            float now = Time.unscaledTime;
            float dt = _palLast < 0f ? 0f : Mathf.Min(0.05f, now - _palLast);
            _palLast = now;
            float sh = Mathf.Min(w, h);   // ⚠️ 높이로 재면 세로 폰에서 친구 · 선반이 폭에 비해 너무 컸다
            float th = Mathf.Max(10f, sh * 0.032f);
            foreach (var L in _ledgesOn) LobbyLedge(new Rect(L.x * w, L.z * h, (L.y - L.x) * w, th), fade);
            float baseR = Mathf.Clamp(sh * 0.024f, 8f, 26f);
            _pals.Sort((a, b) => a.y.CompareTo(b.y));
            foreach (var a in _pals)
            {
                PalStep(a, dt, w, h);
                float sq = 0f;
                if (a.st == "walk" && a.hop < 0.08f) sq = 0.12f;
                if (a.st == "land") sq = 0.22f * (1f - a.t / a.dur);
                if (a.st == "idle") sq = 0.035f * Mathf.Sin(now * 2.2f + a.seed);
                float look = (a.st == "idle" && Mathf.Sin(now * 0.5f + a.seed) > 0.7f) ? -1f : a.face;   // 가끔 시범 판(왼쪽) 쪽을 본다
                bool blink = ((now + a.blink) % 4.2f) < 0.13f;
                float R = baseR * a.R;
                //  (10-18 손맛) 머리 장식이 늦게 따라 흔들린다 — 걷거나 뛴 반대쪽으로 기울었다 선다
                float sx = a.x * w, sy = a.y * h - a.hop * R;
                if (dt > 0f && a.px >= 0f)
                {
                    float vx = (sx - a.px) / dt / R, vy = (sy - a.py) / dt / R;
                    float want = Mathf.Clamp(vx * 4f + vy * 1.5f * a.face, -30f, 30f);
                    a.swv += ((want - a.sw) * 140f - a.swv * 9f) * dt;
                    a.sw += a.swv * dt;
                }
                a.px = sx; a.py = sy;
                PalDraw(sx, sy, R, a.tint, a.feat, sq, look, blink, fade, a.sw);
            }

            //  🔴 (10-11 루프) 친구 수 — 왼쪽 위 알약에 **얼굴 아이콘 + 숫자**만 (시안의 「친구 N」, 글자는 안 늘린다)
            if (n > 0)
            {
                var ns = new GUIStyle(_sMid) { alignment = TextAnchor.MiddleLeft, fontSize = Px(Mathf.Clamp(h * 0.032f, 14f, 22f)) };
                ns.normal.textColor = new Color(1f, 1f, 1f, 0.88f * fade);
                string num = n.ToString();
                if (MenuFontHas(num)) ns.font = _menuFont;   // (10-18) 폭을 재기 전에
                float ph = Mathf.Clamp(h * 0.055f, 30f, 44f), pad = Mathf.Clamp(h * 0.026f, 14f, 30f);
                float ic = ph * 0.72f, tw = ns.CalcSize(new GUIContent(num)).x;
                var pr = new Rect(pad, pad, ph * 0.35f + ic + 8f * _uiScale + tw + ph * 0.45f, ph);
                PillInk(pr, fade);
                Pill(pr, new Color(BgCol.r, BgCol.g, BgCol.b, 0.92f * fade));
                PalDraw(pr.x + ph * 0.35f + ic * 0.5f, pr.y + ph * 0.5f + ic * 0.42f, ic * 0.5f, FriendTints[0], "leaf", 0f, 1f, false, fade);
                //  (10-18) 메뉴와 같은 굵은 글자 + 테
                var nr = new Rect(pr.x + ph * 0.35f + ic + 8f * _uiScale, pr.y, tw + 8f, ph);
                if (MenuFontHas(num)) { ns.font = _menuFont; InkText(nr, num, ns, new Color(0.90f, 0.93f, 0.91f, fade), fade); }
                else GUI.Label(nr, num, ns);
            }
        }

        /// 바위 선반 — 몸 · 윗면 덮개 · 봉긋한 아랫단, 판과 같은 검은 테
        void LobbyLedge(Rect r, float a)
        {
            var cave = CaveOf(1);
            var soft = PixelSprites.Soft().texture;
            var disc = PixelSprites.Disc().texture;
            InkBehind(r, soft, a);
            var body = cave.rock; body.a = a;
            Shape(r, body, soft);
            float capH = r.height * 0.42f;
            var capR = new Rect(r.x - 2f, r.y - capH * 0.35f, r.width + 4f, capH);
            InkBehind(capR, soft, a);
            int bumps = Mathf.Max(3, Mathf.RoundToInt(r.width / (capH * 1.6f)));
            float bw = capR.width / bumps;
            var ink = InkCol; ink.a = a;
            var top = cave.top; top.a = a;
            var dk = Color.Lerp(cave.top, cave.rock, 0.35f); dk.a = a;
            float p = UiInkPx;
            for (int i = 0; i < bumps; i++)
                Shape(new Rect(capR.x + i * bw - p, capR.y + capH * 0.45f - p, bw + 2f * p, capH * 0.8f + 2f * p), ink, disc);
            for (int i = 0; i < bumps; i++)
                Shape(new Rect(capR.x + i * bw, capR.y + capH * 0.45f, bw, capH * 0.8f), dk, disc);
            Shape(capR, top, soft);
            var hi = Color.Lerp(cave.top, Color.white, 0.28f); hi.a = a;
            Shape(new Rect(capR.x + 3f, capR.y + 1f, capR.width - 6f, Mathf.Max(1.5f, capH * 0.16f)), hi, Solid(Color.white));
        }

        // 작은 장식을 수십 개 그리는 엔딩에서 픽셀마다 고리를 새로 구우면
        // 첫 등장 때 오래 멈춘다. 불투명한 친구는 같은 모양을 조금 크게 깔아 테를 낸다.
        void PalOutline(Rect r, Texture2D tex, float a)
        {
            if (_allDone) InkBehind(r, tex, a);
            else InkRing(r, tex, a);
        }

        /// 친구 한 마리 (화면 좌표). bottom = 발 닿는 높이
        void PalDraw(float cx, float bottom, float R, Color tint, string feat, float sq, float look, bool blink, float a, float sway = 0f)
        {
            float bw = R * 2f * (1f + sq), bh = R * 1.84f * (1f - sq);
            var body = new Rect(cx - bw * 0.5f, bottom - bh, bw, bh);
            var drop = PixelSprites.Drop(0).texture;
            PalOutline(body, drop, a);
            var t = tint; t.a = a;
            Shape(body, t, drop);
            float topY = body.y;
            var ink = InkCol; ink.a = a;
            var disc = PixelSprites.Disc().texture;
            float e = Mathf.Max(2f, R * 0.16f), ex = look * bw * 0.09f, ey = topY + bh * 0.40f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = cx + s * bw * 0.20f + ex;
                if (blink) Shape(new Rect(x - e * 0.6f, ey + e * 0.35f, e * 1.2f, Mathf.Max(1f, e * 0.3f)), ink, Solid(Color.white));
                else Shape(new Rect(x - e * 0.5f, ey, e, e), ink, disc);
            }
            PalFeature(cx, topY, R, feat, a, sway);
        }

        void PalFeature(float cx, float topY, float R, string feat, float a, float sway = 0f)
        {
            var disc = PixelSprites.Disc().texture;
            var dia = PixelSprites.Diamond().texture;
            //  장식은 머리에 붙은 자리를 축으로 기운다
            var m0 = GUI.matrix;
            if (Mathf.Abs(sway) > 0.05f) GUIUtility.RotateAroundPivot(sway, new Vector2(cx, topY));
            var m = GUI.matrix;
            var leaf = LeafCol; leaf.a = a;
            switch (feat)
            {
                case "leaf":
                {
                    var lr = new Rect(cx + R * 0.05f, topY - R * 0.32f, R * 0.70f, R * 0.32f);
                    GUIUtility.RotateAroundPivot(-32f, lr.center);
                    PalOutline(lr, disc, a); Shape(lr, leaf, disc);
                    break;
                }
                case "sprout":
                {
                    Shape(new Rect(cx - R * 0.05f, topY - R * 0.36f, R * 0.10f, R * 0.40f), leaf, Solid(Color.white));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var lr = new Rect(cx + (s < 0 ? -R * 0.42f : 0f), topY - R * 0.52f, R * 0.42f, R * 0.20f);
                        GUI.matrix = m;
                        GUIUtility.RotateAroundPivot(s * 22f, lr.center);
                        Shape(lr, leaf, disc);
                    }
                    break;
                }
                case "horn":
                {
                    var hr = new Rect(cx - R * 0.14f, topY - R * 0.42f, R * 0.28f, R * 0.58f);
                    var hc = new Color(0.85f, 0.87f, 0.89f, a);
                    PalOutline(hr, dia, a); Shape(hr, hc, dia);
                    break;
                }
                case "bow":
                {
                    var bc = new Color(0.91f, 0.88f, 0.83f, a);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var br = new Rect(cx + (s < 0 ? -R * 0.46f : R * 0.04f), topY - R * 0.20f, R * 0.42f, R * 0.30f);
                        PalOutline(br, dia, a); Shape(br, bc, dia);
                    }
                    break;
                }
            }
            GUI.matrix = m0;
        }
    }
}
