using System;
using UnityEngine;

namespace SlimeEscape
{
    // 왼쪽 위에서 빛을 받는 돌. 32단위 안에서 도형을 깎고 두 배로 구워 작은 칸에서도 경계가 남게 한다.
    // 스프라이트는 첫 사용 때만 만들고, 판과 도움말 시범이 같은 그림을 쓴다.
    internal static class RelicSprites
    {
        static Sprite _box, _bezel, _vortex, _ripple;
        static readonly Sprite[] Blocks = new Sprite[4], Buttons = new Sprite[2], Plinths = new Sprite[2];

        static Color Paint(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        static Sprite Bake(ref Sprite slot, Func<float, float, Color> sample)
        {
            if (slot != null) return slot;
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    pixels[y * n + x] = sample((x + .5f) * .5f - 16f, (y + .5f) * .5f - 16f);
            t.SetPixels32(pixels);
            t.Apply(false, true);
            slot = Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * .5f, n, 0, SpriteMeshType.FullRect);
            slot.hideFlags = HideFlags.HideAndDontSave;
            return slot;
        }

        // 각을 조금 잘라 낸 돌의 안쪽 깊이. 음수는 바깥.
        static float Inset(float x, float y, float size, float cut)
        {
            float a = size - Mathf.Abs(x), b = size - Mathf.Abs(y);
            return Mathf.Min(Mathf.Min(a, b), (a + b - cut) * .7071f);
        }

        static Color Facet(float x, float y, int top, int left, int right, int bottom)
            => Paint(Mathf.Abs(y) > Mathf.Abs(x) ? (y > 0 ? top : bottom) : (x < 0 ? left : right));

        public static Sprite Box()
        {
            return Bake(ref _box, (x, y) =>
            {
                float u = Mathf.Abs(x), v = Mathf.Abs(y);
                float d = Inset(x, y, 16, 2.5f);
                if (d < 0) return Color.clear;
                // 모서리를 감싼 꺾쇠. 위아래로 뻗은 부분보다 가로 부분이 길다.
                if (u > 7 && v > 8 && (u > 12 || v > 11))
                {
                    if (d < 1) return Facet(x,y, 0xf1e5c8, 0xcbbfa9, 0x897863, 0x675948);
                    if (v < 9 || u < 8 || (u < 13 && v < 12)) return Paint(0x393638);
                    if (v >= 13 && u > 12 && u < 14 && v < 15) return Paint(0x615346);
                    return Facet(x,y, 0xccba95, 0xafa289, 0x98856c, 0xa18e70);
                }
                if (y >= 12) return Paint(y > 15 ? 0xe0e6e4 : 0xa3afbb);
                if (y >= 11 || y < -13) return Paint(0x343e4d);
                if (d < 2) return Facet(x,y, 0xaebac2, 0x82909c, 0x414c60, 0x333c4c);
                float inset = Inset(x, y + 1, 10, 3);
                if (inset < 0) return Paint(0x657384);
                if (inset < 1.5f) return Facet(x,y, 0x293141, 0x303847, 0x8592a4, 0x99a4ae);
                // 양쪽을 향한 두 꺾임 = 옆으로 밀기. 홈의 마름모와 구분되게 중앙을 비운다.
                float a = Mathf.Abs(y + 1);
                float edge = u + a * .8f;
                if (a <= 5.5f && u >= 2 && edge >= 4.5f && edge < 8)
                    return Paint(edge >= 7 || a > 5 ? 0x252c38 : 0xd5d9d2);
                return Paint(0x454f60);
            });
        }

        // 문양의 양 끝을 깎아 둥근 스위치와 사각 문벽에서 같은 두 줄로 보이게 한다.
        static float Seal(float x, float y, bool vertical)
        {
            float along = Mathf.Abs(vertical ? y : x);
            float across = Mathf.Abs(Mathf.Abs(vertical ? x : y) - 3.7f);
            return Mathf.Min(1.65f - across, 7.15f - along - across);
        }

        public static Sprite Block(bool vertical, bool open)
        {
            int index = (vertical ? 2 : 0) + (open ? 1 : 0);
            if (Blocks[index] != null) return Blocks[index];
            return Bake(ref Blocks[index], (x, y) =>
            {
                float u = Mathf.Abs(x), v = Mathf.Abs(y);
                float d = Inset(x, y, 16, 2);
                float seal = Seal(x, y, vertical);
                if (d < 0) return Color.clear;
                // 사라진 칸은 안이 뚫리고 네 모서리만 남는다.
                if (open)
                {
                    if (d < 1.7f && u > 6 && v > 6) return Color.white;
                    return seal >= 0 ? new Color(1, 1, 1, .50f) : Color.clear;
                }
                if (d < 1) return Facet(x,y, 0xf2f3f3, 0xc7cfd9, 0x585963, 0x434554);
                if (d < 4)
                {
                    if (Mathf.Abs(u - v) < .8f) return Paint(0x393e49);
                    return vertical ? Facet(x,y, 0xe5ceab,0xb8a384,0x91816d,0x71634e)
                                    : Facet(x,y, 0xb2c9e3,0x899fb9,0x667796,0x51617a);
                }
                if (d < 5.5f) return Paint(vertical ? 0x473531 : 0x242c40);
                if (seal > 0) return Paint(vertical ? 0xffe0a1 : 0xc6e3ff);
                if (seal > -1.2f) return Paint(vertical ? 0x43312a : 0x1f2a3e);
                return Paint(vertical ? 0x80664e : 0x485e80);
            });
        }

        public static Sprite Plinth(bool vertical)
        {
            int index = vertical ? 1 : 0;
            if (Plinths[index] != null) return Plinths[index];
            return Bake(ref Plinths[index], (x,y) =>
            {
                float u = Mathf.Abs(x);
                if (u > 14 && y > 5 + (16 - u) * 5) return Color.clear;
                if (y > 9) return Paint(0xb1b4b8);
                if (y < -9) return Paint(0x393746);
                if (u > 10 && u < 14) return Paint(0xb9a27f);
                if (u < 8 && Mathf.Abs(y) < 3.5f) return Paint(vertical ? 0xffd589 : 0xb1d2ff);
                return Paint(0x596375);
            });
        }

        public static Sprite Button(bool vertical)
        {
            int index = vertical ? 1 : 0;
            if (Buttons[index] != null) return Buttons[index];
            return Bake(ref Buttons[index], (x, y) =>
            {
                // 낮고 둥근 석판. 위로 솟은 면만 밝게, 아래쪽은 받침에 들어간다.
                float u = Mathf.Abs(x);
                float top = 15.8f - Mathf.Pow(u / 16f, 4) * 12;
                if (y > top) return Color.clear;
                if (top - y < 3) return Paint(vertical ? 0xffe8bd : 0xd3e4fa);
                if (u > 12 || y < -9)
                    return Paint(vertical ? 0xa28b68 : 0x788ca7);
                float seal = Seal(x * .92f, (y - 2f) * .78f, vertical);
                if (seal > 0) return Paint(vertical ? 0xffe2a0 : 0xcce7ff);
                if (seal > -1f) return Paint(0x292431);
                return Paint(vertical ? 0x76563d : 0x3e5170);
            });
        }

        public static Sprite Bezel()
        {
            return Bake(ref _bezel, (x,y) =>
            {
                float r = Mathf.Sqrt(x*x+y*y);
                if (r > 15.9f) return Color.clear;
                if (r < 10.5f) return Paint(0x100921);
                // 여덟 조각의 돌. 쐐기 사이 틈을 안쪽으로 갈수록 좁힌다.
                float sector = Mathf.PI * .25f;
                float angle = Mathf.Atan2(y,x);
                float offset = Mathf.Repeat(angle + sector * .5f, sector) - sector * .5f;
                if ((sector * .5f - Mathf.Abs(offset)) * r < .7f) return Paint(0x221c34);
                float key = ((y - .55f * x) / r + 1.2f) * .43f;
                float depth = Mathf.Min(16 - r, r - 10.5f);
                if (depth < 1.2f)
                    return Color.Lerp(Paint(0x413654), Paint(0xdaaef1), r > 13 ? key : 1 - key);
                if (Mathf.Abs(offset) < .1f && Mathf.Abs(r - 13.2f) < 1.3f)
                    return Paint(0xf4dcff);
                return Color.Lerp(Paint(0x503572), Paint(0xaf7ee7), key);
            });
        }

        public static Sprite Vortex()
        {
            return Bake(ref _vortex,(x,y) =>
            {
                float r = Mathf.Sqrt(x*x+y*y);
                if (r > 16) return Color.clear;
                if (r < 3.25f) return Paint(0x110927);
                float turn = Mathf.Atan2(y,x) - r * .30f;
                float wave = .5f + .5f * Mathf.Cos(3f * turn);
                float inner = Mathf.Clamp01((r - 3f) / 6f);
                if (r > 14.5f) return Paint(0xe6bcff);
                float crest = Mathf.Pow(wave, 3f) * inner;
                Color c = Color.Lerp(Paint(0x180c35), Paint(0x8240ca), inner * (.35f + .65f * wave));
                return Color.Lerp(c, Paint(0xffdcff), crest);
            });
        }

        public static Sprite Ripple()
        {
            return Bake(ref _ripple, (x,y) =>
            {
                float edge = Mathf.Abs(Mathf.Sqrt(x*x+y*y) - 14f);
                return new Color(1, 1, 1, Mathf.Clamp01(2f - edge));
            });
        }
    }
}
