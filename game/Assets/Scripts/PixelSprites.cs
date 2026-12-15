using UnityEngine;

namespace SlimeEscape
{
    /// <summary>
    /// 🔴 **코드가 그리는 도형 넷.** 납작한 그림은 전부 여기서 나온다 (09-02 확정).
    /// 네모 · 원 · 마름모 · 모서리 깎은 네모 — 색은 SpriteRenderer.color 가 준다.
    ///
    /// 한 번 만들고 계속 돌려 쓴다. 판마다 새로 만들면 텍스처가 쌓인다.
    /// </summary>
    public static class PixelSprites
    {
        static Sprite _solid, _disc;
        static Sprite _round;
        static Sprite _halo;
        static Sprite _diamond;

        /// 벽·바닥용 1×1 흰 사각형 (색은 SpriteRenderer.color로 준다)
        public static Sprite Solid()
        {
            if (_solid != null) return _solid;
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, Color.white); t.Apply();
            _solid = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1, 0, SpriteMeshType.FullRect);
            _solid.hideFlags = HideFlags.HideAndDontSave;
            return _solid;
        }

        /// 먹이용 원. 가장자리를 부드럽게 깎아 픽셀 계단을 줄인다.
        public static Sprite Disc(int size = 32)
        {
            if (_disc != null) return _disc;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            float r = size * 0.5f - 0.5f, c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = Mathf.Clamp01(r - d);
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply();
            _disc = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            _disc.hideFlags = HideFlags.HideAndDontSave;
            return _disc;
        }

        /// <summary>
        /// 🔴 마름모. 머리에 박힌 **열쇠**를 그린다 (09-02 사장님).
        /// 세로로 길게 쓰려고 만든 것이라 가로세로는 localScale 로 따로 준다 —
        /// 네모를 45도 돌려 쓰면 비스듬히 눌려서 마름모가 안 나온다.
        /// </summary>
        public static Sprite Diamond(int size = 64)
        {
            if (_diamond != null) return _diamond;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            float h = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    //  |x| + |y| <= 1 이 마름모다. 가장자리만 한 픽셀 부드럽게.
                    float d = (Mathf.Abs(x + 0.5f - h) + Mathf.Abs(y + 0.5f - h)) / h;
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1f - d) * h * 0.5f)));
                }
            t.Apply();
            _diamond = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            _diamond.hideFlags = HideFlags.HideAndDontSave;
            return _diamond;
        }

        /// <summary>
        /// 🔴 몸통용 **둥근 네모**. 각진 네모는 아무리 색을 잘 써도 블록으로 보인다.
        /// 모서리만 깎아도 "말랑한 것"이 된다 — 슬라임에게는 그게 전부다.
        /// </summary>
        static Sprite[] _drops;

        /// 밑이 퍼진 모양을 몇 단으로 구워 둘 것인가. 많을수록 부드럽지만 텍스처가 는다.
        public const int DropLevels = 7;

        /// <summary>
        /// 🔴 **밑이 퍼진 둥근 네모** (09-03 사장님: "밑에 사이드도 촥").
        /// 0 이면 <see cref="Round"/> 와 똑같이 좌우대칭이고, 단이 오를수록 아래만 넓어진다.
        ///
        /// 마디 밑에 조각을 따로 깔지 않으려고 **모양 자체**를 여러 단으로 굽는다 —
        /// 조각을 깔면 09-02 처럼 비석으로 보일 위험이 있고, 색·자리를 늘 맞춰줘야 한다.
        ///
        /// 넓히는 대신 **위를 좁힌다.** 칸을 넘을 수 없으니 넓힐 자리가 없다.
        /// </summary>
        public static Sprite Drop(int level, int size = 48, float radius = 0.30f)
        {
            if (_drops == null) _drops = new Sprite[DropLevels];
            level = Mathf.Clamp(level, 0, DropLevels - 1);
            if (_drops[level] != null) return _drops[level];

            float taper = 0.17f * level / (DropLevels - 1f);
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            float r = size * radius;
            for (int y = 0; y < size; y++)
            {
                //  y = 0 이 아래다. 아래 절반쯤에서만 부풀고 위로 갈수록 0 이 된다.
                float up = y / (size - 1f);
                float k  = Mathf.Max(0f, 1f - up / 0.55f);
                k = k * k * (3f - 2f * k);                 // 부드럽게 (매끈한 계단)
                float inset = size * 0.5f * taper * (1f - k);
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float dx = Mathf.Max(0f, Mathf.Max((inset + r) - px, px - (size - inset - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - py, py - (size - r)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d + 0.5f)));
                }
            }
            t.Apply();
            _drops[level] = Sprite.Create(t, new Rect(0, 0, size, size),
                                          new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            _drops[level].hideFlags = HideFlags.HideAndDontSave;
            return _drops[level];
        }

        static Sprite _fade;

        /// <summary>
        /// 🔴 **한쪽으로 사라지는 네모** (09-03 사장님: "마지막 칸만 그라데이션으로").
        /// 왼쪽(-X)이 꽉 차고 오른쪽으로 갈수록 투명해진다.
        /// 다른 방향은 돌려서 쓴다 — 왼 0° · 아래 90° · 오른 180° · 위 270°.
        ///
        /// 칸 하나 안에서 서서히 변하는 것은 단색 도형으로는 못 한다.
        /// </summary>
        public static Sprite Fade(int size = 48)
        {
            if (_fade != null) return _fade;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;              // 0 = 왼쪽(꽉 참)
                float a = 1f - u;
                a = a * a * (3f - 2f * a);                // 부드럽게 — 직선이면 끝이 뚝 끊긴다
                var c = new Color(1, 1, 1, a);
                for (int y = 0; y < size; y++) t.SetPixel(x, y, c);
            }
            t.Apply();
            _fade = Sprite.Create(t, new Rect(0, 0, size, size),
                                  new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            _fade.hideFlags = HideFlags.HideAndDontSave;
            return _fade;
        }

        static Sprite _soft;

        /// <summary>
        /// 🔴 **살짝만 둥근 네모** (09-04 사장님). <see cref="Round"/> 는 모서리가 30% 라
        /// 단추처럼 길게 늘이면 알약이 된다. 이건 6% 라 늘여도 네모로 남는다.
        ///
        /// 크게 구워야 한다 — 작게 구워 늘이면 모서리 계단이 그대로 늘어난다.
        /// </summary>
        /// <summary>
        /// 🔴 **가장자리로 갈수록 옅어지는 동그라미** (09-05 사장님).
        /// Soft() 는 둥근 **네모**라 빛무리로 쓰면 네모가 보인다 — 사장님 화면에서 그랬다.
        /// 가운데가 제일 짙고 밖으로 갈수록 사라진다. 딱 끊기는 테가 없어야 빛으로 읽힌다.
        /// 세제곱으로 떨어뜨린다 — 선형이면 가장자리에 옅은 테가 남아 원판처럼 보인다.
        /// </summary>
        public static Sprite Halo(int size = 96)
        {
            if (_halo != null) return _halo;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            float c = (size - 1) * 0.5f, r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / r;
                    float a = Mathf.Clamp01(1f - d);
                    t.SetPixel(x, y, new Color(1, 1, 1, a * a * a));
                }
            t.Apply();
            _halo = Sprite.Create(t, new Rect(0, 0, size, size),
                                  new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            _halo.hideFlags = HideFlags.HideAndDontSave;
            return _halo;
        }

        public static Sprite Soft(int size = 96, float radius = 0.06f)
        {
            if (_soft != null) return _soft;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            float r = size * radius;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - (x + 0.5f), (x + 0.5f) - (size - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - (y + 0.5f), (y + 0.5f) - (size - r)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d + 0.5f)));
                }
            t.Apply();
            _soft = Sprite.Create(t, new Rect(0, 0, size, size),
                                  new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            _soft.hideFlags = HideFlags.HideAndDontSave;
            return _soft;
        }

        static Sprite _speaker;

        /// <summary>
        /// 🔴 **확성기** (09-04 사장님). 몸통 + 벌어지는 원뿔 + 소리 결 둘.
        ///
        /// 이모지로 못 한다 — 잘라낸 글꼴에 없어서 **빌드에서만** 빈칸이 된다
        /// (rev.7-a 의 ※ 사건). 도형으로도 못 한다 — 사다리꼴도 호도 없다.
        /// 그래서 <see cref="Drop"/> · <see cref="Fade"/> 처럼 **모양을 직접 굽는다.**
        ///
        /// 가장자리는 3×3 으로 재서 부드럽게 한다. 안 그러면 원뿔의 빗변이 계단이 된다.
        /// </summary>
        public static Sprite Speaker(int size = 96)
        {
            if (_speaker != null) return _speaker;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float a = 0f;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                            a += Inside((x + (sx + 0.5f) / 3f) / size,
                                        (y + (sy + 0.5f) / 3f) / size) ? 1f : 0f;
                    t.SetPixel(x, y, new Color(1, 1, 1, a / 9f));
                }
            t.Apply();
            _speaker = Sprite.Create(t, new Rect(0, 0, size, size),
                                     new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            _speaker.hideFlags = HideFlags.HideAndDontSave;
            return _speaker;
        }

        static Sprite _bulb;

        /// <summary>
        /// 🔴 **전구** — 힌트 단추 (09-16 사장님: *"? 왼쪽에 번쩍 하면서 아이콘으로 표시되는 게 나을듯"*).
        ///
        /// 물음표는 못 쓴다 — 조작 안내 단추가 이미 `?` 다. 둘을 나란히 두면 무엇이 무엇인지 모른다.
        /// 이모지도 못 쓴다: 잘라낸 글꼴에 없어서 **빌드에서만** 빈칸이 된다 (rev.7-a 의 ※ 사건).
        /// 그래서 <see cref="Speaker"/> · <see cref="Star"/> 처럼 **모양을 직접 굽는다.**
        ///
        /// 머리(둥근 유리) + 목 + 받침. 빛살은 안 넣는다 — 30px 로 줄면 점이 되어 지저분해진다.
        /// 가장자리는 3×3 으로 재서 부드럽게.
        /// </summary>
        public static Sprite Bulb(int size = 96)
        {
            if (_bulb != null) return _bulb;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float a = 0f;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                            a += InBulb((x + (sx + 0.5f) / 3f) / size,
                                        (y + (sy + 0.5f) / 3f) / size) ? 1f : 0f;
                    t.SetPixel(x, y, new Color(1, 1, 1, a / 9f));
                }
            t.Apply();
            _bulb = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            _bulb.hideFlags = HideFlags.HideAndDontSave;
            return _bulb;
        }

        /// 전구 안쪽인가. u·v 는 0~1 (v 는 **아래가 0** — 머리가 위다)
        static bool InBulb(float u, float v)
        {
            //  ⚠️ 받침이 목보다 겨우 조금 넓어 **버섯(또는 도장)** 으로 보였다 (09-17 화면).
            //     전구로 읽히려면 셋의 굵기가 **확실히 갈려야** 한다 — 넓은 머리 · 잘록한 목 · 넓적한 받침.
            float dx = u - 0.5f;
            //  머리 — 둥근 유리. 크고 동그랗게
            float hy = v - 0.615f;
            if (dx * dx + hy * hy <= 0.30f * 0.30f) return true;
            //  목 — 잘록하다. 머리에 파묻혀 짧게만 보인다
            if (Mathf.Abs(dx) <= 0.105f && v >= 0.22f && v <= 0.36f) return true;
            //  받침(소켓) — 목의 **두 배 가까이** 넓다. 이 대비가 전구를 전구로 만든다
            if (Mathf.Abs(dx) <= 0.195f && v >= 0.11f && v <= 0.215f) return true;
            return false;
        }

        static Sprite _star, _starRing;

        /// <summary>
        /// 🔴 **별** (09-12 사장님: "클리어 하면 나오는 별도 도트임").
        /// 전에는 글꼴의 "★" 를 크게 키워 그렸다 — 도트 글꼴이라 계단이 그대로 커졌다.
        /// 글꼴이 바뀌어도 기호는 글꼴마다 생김새·유무가 다르다 (없으면 **빌드에서만** 빈칸).
        /// 그래서 모양을 직접 굽는다. 3×3 으로 재서 가장자리를 부드럽게.
        /// </summary>
        public static Sprite Star(int size = 128) => _star != null ? _star : (_star = BakeStar(size, false));

        /// 속이 빈 별 — 못 받은 별. 채운 별과 **같은 외곽**이라 나란히 두면 자리가 딱 맞는다.
        public static Sprite StarRing(int size = 128) => _starRing != null ? _starRing : (_starRing = BakeStar(size, true));

        // 기기별 글꼴 대체에 의존하지 않는 방향 패드와 뒤로 가기 그림.
        static readonly Texture2D[] Arrows = new Texture2D[4];
        public static Texture2D NavArrow(int dir)
        {
            if (Arrows[dir] != null) return Arrows[dir];
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var v = new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right }[dir];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f) - Vector2.one * (n / 2);
                    float u = Vector2.Dot(p, v), a = Mathf.Abs(p.x * v.y - p.y * v.x);
                    float t = Mathf.Clamp((a + 21f - u) / 2f, 0f, 18f);
                    float tip = new Vector2(a - t, u - (21f - t)).magnitude;
                    float stem = new Vector2(a, u - Mathf.Clamp(u, -21f, 18f)).magnitude;
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(5f - Mathf.Min(stem, tip))));
                }
            tex.Apply(); // InkRing이 알파를 읽는다.
            return Arrows[dir] = tex;
        }

        static Sprite BakeStar(int size, bool ring)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float a = 0f;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                        {
                            float u = (x + (sx + 0.5f) / 3f) / size, v = (y + (sy + 0.5f) / 3f) / size;
                            bool on = InRoundStar(u, v, 1f) && !(ring && InRoundStar(u, v, 0.62f));
                            if (on) a += 1f;
                        }
                    t.SetPixel(x, y, new Color(1, 1, 1, a / 9f));
                }
            t.Apply();
            var s = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        /// <summary>
        /// 🔴 (10-18 사장님 시안 A 「끝만 둥글게」) 별 다섯 끝을 둥글린다 — 뾰족한 별이 말랑한 그림체에서 혼자 날카로웠다.
        /// 조금 작은 별(안쪽 비율 0.46)을 두고 **둘레를 rr 만큼 부풀린다** — 끝과 오목한 데가 같이 둥글어진다.
        /// k 는 가운데로 줄이는 몫 (속 빈 별의 안쪽 선). ⛔ 옛 뾰족한 별: InStar
        /// </summary>
        static bool InRoundStar(float u, float v, float k)
        {
            const float cx = 0.5f, cy = 0.48f, R = 0.405f, inner = 0.46f, rr = 0.065f;
            float px = u - cx, py = v - cy;
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float rad = (i % 2 == 0 ? R : R * inner) * k;
                pts[i] = new Vector2(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad);
            }
            bool inside = false;
            float best = 1e9f;
            var p = new Vector2(px, py);
            for (int i = 0, j = 9; i < 10; j = i++)
            {
                Vector2 a = pts[i], b = pts[j];
                if ((a.y > py) != (b.y > py) && px < (b.x - a.x) * (py - a.y) / (b.y - a.y) + a.x) inside = !inside;
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                best = Mathf.Min(best, (a + ab * t - p).sqrMagnitude);
            }
            float rk = rr * k;
            return inside || best <= rk * rk;
        }

        /// 다섯 뿔 별 안쪽인가. k 로 가운데를 향해 줄인다 (속 빈 별의 안쪽 선).
        /// u·v 는 0~1, v 는 아래가 0 — 뿔 하나가 **위**를 향한다.
        static bool InStar(float u, float v, float k)
        {
            const float cx = 0.5f, cy = 0.47f, R = 0.49f, r = 0.20f;
            float px = u - cx, py = v - cy;
            //  열 꼭짓점을 돌며 한 번 교차 셈 (짝홀)
            bool inside = false;
            for (int i = 0, j = 9; i < 10; j = i++)
            {
                float ai = Mathf.PI * 0.5f + i * Mathf.PI / 5f, aj = Mathf.PI * 0.5f + j * Mathf.PI / 5f;
                float ri = (i % 2 == 0 ? R : r) * k, rj = (j % 2 == 0 ? R : r) * k;
                float xi = Mathf.Cos(ai) * ri, yi = Mathf.Sin(ai) * ri;
                float xj = Mathf.Cos(aj) * rj, yj = Mathf.Sin(aj) * rj;
                if ((yi > py) != (yj > py) && px < (xj - xi) * (py - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }

        /// 확성기 안쪽인가. u·v 는 0~1 (v 는 아래가 0)
        static bool Inside(float u, float v)
        {
            float dy = Mathf.Abs(v - 0.5f);

            //  몸통 — 네모
            if (u >= 0.13f && u <= 0.34f && dy <= 0.14f) return true;

            //  원뿔 — 오른쪽으로 갈수록 벌어진다
            if (u > 0.34f && u <= 0.56f)
            {
                float k = (u - 0.34f) / 0.22f;
                if (dy <= Mathf.Lerp(0.14f, 0.38f, k)) return true;
            }

            //  소리 결 둘 — 원뿔 입 앞쪽으로 퍼지는 두 겹
            float ex = u - 0.56f;
            if (ex > 0.01f)
            {
                float d = Mathf.Sqrt(ex * ex + dy * dy);
                //  앞쪽 100도 안에서만 (뒤로 감기면 원이 된다)
                if (Mathf.Abs(Mathf.Atan2(v - 0.5f, ex)) < 0.90f)
                {
                    if (Mathf.Abs(d - 0.13f) < 0.030f) return true;
                    if (Mathf.Abs(d - 0.24f) < 0.030f) return true;
                }
            }
            return false;
        }

        // ================================================================ 말랑한 덩어리
        static readonly System.Collections.Generic.Dictionary<long, Texture2D> _goo
            = new System.Collections.Generic.Dictionary<long, Texture2D>();
        const int GooH = 64;

        /// <summary>
        /// 🔴 **말랑한 덩어리** (09-13 사장님: "슬라임이라는 이름과 어울리면 좋겠는데").
        /// 단추·이름표·판 고르기 마디가 네모난 판이 아니라 **젤리**로 보이게 한다.
        /// 색은 안 바꾼다 — 무채색 그대로, **모양만** 슬라임 쪽으로 (색 규칙 ③).
        ///
        /// 몸통은 둥근 네모(round = 짧은 변 기준 모서리 비율, 1 이면 캡슐)이고 **위로 갈수록 살짝 좁다** —
        /// 슬라임 몸(<see cref="Drop"/>)과 같은 쪽으로 무게가 아래에 앉는다.
        /// 아래로 방울(drips)이 맺힌다. 방울은 몸통과 **부드럽게 합친다**(smooth-min) —
        /// 목이 이어져 있어야 "매달린 것"으로 읽힌다. 따로 붙이면 떠 있는 점이 된다.
        ///
        /// 텍스처 비율은 몸통 가로세로비(aspect)에 맞춰 굽는다 — 늘여 쓰면 모서리가 찌그러진다.
        /// 몸통 아래 room(몸통 높이의 배수)만큼이 방울 자리다. 그릴 때 그만큼 아래로 늘려 그린다.
        /// 한 번 구운 건 계속 쓴다. 비율은 1/8 단위로 묶어서 가짓수를 줄인다.
        /// </summary>
        /// fat = 방울 반지름 ÷ 몸통 높이. 판 고르기 마디처럼 큰 몸통은 작게(0.17),
        /// 로고 글자 밑처럼 **몸통이 획 하나만 한** 곳은 크게(0.4) 줘야 방울이 보인다 (09-13: 0.13 고정일 때 로고 방울이 점이 됐다).
        public static Texture2D Goo(float aspect, int drips = 0, int seed = 0, float round = 1f, float room = 0.5f,
                                    float fat = 0.13f)
        {
            int aq = Mathf.Clamp(Mathf.RoundToInt(aspect * 8f), 2, 96);
            int rq = Mathf.Clamp(Mathf.RoundToInt(round * 20f), 0, 20);
            drips = Mathf.Clamp(drips, 0, 3);
            int mq = drips > 0 ? Mathf.Clamp(Mathf.RoundToInt(room * 10f), 1, 40) : 0;
            int fq = Mathf.Clamp(Mathf.RoundToInt(fat * 40f), 1, 40);
            seed &= 15;
            long key = (uint)aq | (long)rq << 8 | (long)mq << 16 | (long)seed << 24 | (long)drips << 28 | (long)fq << 32;
            if (_goo.TryGetValue(key, out var hit) && hit != null) return hit;

            int bw = Mathf.Max(8, Mathf.RoundToInt(GooH * aq / 8f)), bh = GooH;
            int rh = Mathf.RoundToInt(bh * mq / 10f);
            int W = bw, H = bh + rh;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };

            //  y = 0 이 아래다. 몸통은 rh ~ H, 방울은 0 ~ rh.
            float hx = bw * 0.5f - 1f, hy = bh * 0.5f - 1f;
            float rad = Mathf.Min(hx, hy) * rq / 20f;
            float cx = W * 0.5f, cy = rh + bh * 0.5f;

            var dx = new float[drips]; var dy = new float[drips]; var dr = new float[drips];
            //  방울은 몸통의 **평평한 밑**에만 — 둥근 모서리 밑에 달면 허공에 매달린다
            float lo = Mathf.Min(rad + 3f, bw * 0.5f), hi = Mathf.Max(bw - rad - 3f, bw * 0.5f);
            for (int i = 0; i < drips; i++)
            {
                float ha = H01(seed * 7 + i * 13 + 1), hb = H01(seed * 11 + i * 5 + 3);
                float slot = (i + 0.5f) / drips + (ha - 0.5f) * 0.5f / drips;
                dx[i] = Mathf.Clamp(bw * slot, lo, hi);
                dr[i] = Mathf.Min(bh * fq / 40f, bw * 0.30f) * Mathf.Lerp(0.8f, 1.15f, hb);
                float len = Mathf.Lerp(0.45f, 1f, hb) * Mathf.Max(0f, rh - dr[i] - 1f);
                dy[i] = Mathf.Max(dr[i] + 1f, rh - len);
            }

            float k = bh * 0.12f;                            // 몸통과 방울이 녹아 붙는 폭
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float up = Mathf.Clamp01((py - rh) / bh);
                    float qx = Mathf.Abs(px - cx) - (hx - bh * 0.05f * up - rad);
                    float qy = Mathf.Abs(py - cy) - (hy - rad);
                    float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                    float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - rad;
                    for (int i = 0; i < drips; i++)
                    {
                        //  목 — 방울에서 몸통 안까지 이어지는 가는 줄기
                        float sy = Mathf.Clamp(py, dy[i], rh + bh * 0.2f);
                        float ex = px - dx[i];
                        float dn = Mathf.Sqrt(ex * ex + (py - sy) * (py - sy)) - dr[i] * 0.42f;
                        float dc = Mathf.Sqrt(ex * ex + (py - dy[i]) * (py - dy[i])) - dr[i];
                        d = SMin(d, SMin(dn, dc, dr[i] * 0.8f), k);
                    }
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(0.5f - d)));
                }
            t.Apply();
            _goo[key] = t;
            return t;
        }

        /// 몸통 높이에 대해 방울 자리가 얼마나 붙는가 — Goo() 가 구운 것과 **같은 반올림**으로 준다
        public static float GooRoom(int drips, float room)
            => drips > 0 ? Mathf.Clamp(Mathf.RoundToInt(room * 10f), 1, 40) / 10f : 0f;

        static float SMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        static float H01(int n)
        {
            n = (n << 13) ^ n;
            return ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 2147483647f;
        }

        public static Sprite Round(int size = 48, float radius = 0.30f)
        {
            if (_round != null) return _round;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            float r = size * radius;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // 모서리에서만 원으로 깎는다
                    float dx = Mathf.Max(0f, Mathf.Max(r - (x + 0.5f), (x + 0.5f) - (size - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - (y + 0.5f), (y + 0.5f) - (size - r)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d + 0.5f)));
                }
            t.Apply();
            _round = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            _round.hideFlags = HideFlags.HideAndDontSave;
            return _round;
        }
    }
}
