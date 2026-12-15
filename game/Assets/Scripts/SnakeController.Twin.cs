using System.Collections.Generic;
using UnityEngine;

namespace SlimeEscape
{
    // 조작을 넘겨도 몸의 윤곽과 방울은 남긴다. 흰 열쇠와 빛은 움직이는 쪽에만 둔다.
    public partial class SnakeController
    {
        readonly List<SpriteRenderer> _twinSegs = new List<SpriteRenderer>();
        readonly List<Vector2> _twinPos = new List<Vector2>();
        bool _twinSnap = true;
        readonly List<SpriteRenderer> _twinLinks = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _twinBubbles = new List<SpriteRenderer>();
        static readonly Color TwinCol = new Color32(0x4c, 0x99, 0x80, 0xff);
        static readonly Color TwinKeyRing = new Color32(0xbb, 0xe6, 0xcc, 0xff);
        static readonly Color TwinKeyCore = new Color32(0x34, 0x73, 0x62, 0xff);
        SpriteRenderer _twinRing, _twinCore;

        //  🔴 (10-10) **조종이 넘어가는 순간** — 전에는 딱 바뀌기만 해서 어느 쪽으로 넘어갔는지 놓쳤다.
        //     ① 넘겨준 슬라임에서 넘겨받는 슬라임으로 작은 불빛이 날아가고 ② 넘겨받은 쪽에 빛 고리가 퍼지고
        //     ③ 쉬게 된 쪽은 살짝 움츠러들었다 돌아온다. 전부 0.5초 안에 끝난다 — 다음 걸음을 막지 않는다.
        float _padExplainAt = -9f;
        bool ExplainPad => _L.Swaps.Count > 0 && Time.time - _padExplainAt < 2.6f;
        // 교체 칸을 밟으면 기존 머리도 한 칸 이동한다. 두 머리의 옛 좌표로 교체를 추측할 수 없다.
        void BeginSwapFx()
        {
            _swapFxAt = Time.time;
            _padExplainAt = -9f;
            _swapFrom = CellPos(_st.Ob[0]);
            _swapTo = CellPos(_st.Head);
        }

        float _swapFxAt = -9f;
        Vector2 _swapFrom, _swapTo;
        SpriteRenderer _swapRing, _swapSpark;
        const float SwapFxSec = 0.75f;   // 0.5 는 눈에 다 안 들어왔다 (10-10)

        //  🔴 **교체 칸 '&'** — 09-23 에 규칙만 넣고 **그림이 없었다** (10-08 화면: 판에 아무것도 안 보였다).
        //     색 규칙(초록=슬라임 · 주황=조각 · 형광 테=홈 · 보라=포탈)을 피해 **무채색 + 마름모 둘**:
        //     머리의 마름모가 둘 = "머리가 바뀐다". 둘이 번갈아 밝아진다 = 교대
        static readonly Color SwapPad = new Color32(0x6e, 0x7a, 0x8a, 0xff);
        readonly List<(SpriteRenderer pad, SpriteRenderer a, SpriteRenderer b, int cell)> _swapViews
            = new List<(SpriteRenderer, SpriteRenderer, SpriteRenderer, int)>();

        void BuildSwapViews()
        {
            _swapViews.Clear();
            _twinSegs.Clear();
            _twinPos.Clear();
            _twinLinks.Clear();
            _twinBubbles.Clear();
            _twinInk.Clear();
            _twinLinkInk.Clear();
            _twinRing = _twinCore = _swapRing = _swapSpark = null;
            _twinSnap = true;
            if (_L == null || _L.Swaps.Count == 0) return;
            foreach (int c in _L.Swaps)
            {
                var pad = NewSprite("SwapPad", -1);
                pad.sprite = PixelSprites.Round();
                pad.transform.position = CellPos(c);
                pad.transform.localScale = Vector3.one * 0.78f;
                var a = NewSprite("SwapKeyA", 0);
                var b = NewSprite("SwapKeyB", 0);
                a.sprite = b.sprite = PixelSprites.Diamond();
                a.transform.localScale = b.transform.localScale = new Vector3(0.20f, 0.28f, 1f);
                a.transform.position = CellPos(c) + new Vector2(-0.14f, 0f);
                b.transform.position = CellPos(c) + new Vector2(0.14f, 0f);
                _swapViews.Add((pad, a, b, c));
            }
        }

        void TickSwapViews()
        {
            if (_swapViews.Count == 0) return;
            //  1.2초마다 밝은 쪽이 넘어간다 — 부드럽게
            float t = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI / 1.2f);
            // 판을 처음 보거나 교체 키를 누르면 해당 칸의 두 마름모를 함께 강조한다.
            float age = ExplainPad ? Time.time - _padExplainAt : Time.time - _bornAt;
            float cue = age < 2.6f ? Mathf.Pow(Mathf.Sin(age * Mathf.PI / 1.3f), 2f) : 0f;
            foreach (var (pad, a, b, cell) in _swapViews)
            {
                if (pad == null) continue;
                bool on = _st != null && _st.Head == cell;
                var pc = Color.Lerp(SwapPad, Color.white, 0.27f * cue);
                pc.a = Mathf.Lerp(on ? 0.75f : 0.52f, 0.95f, cue);
                pad.color = pc;
                a.transform.localScale = b.transform.localScale = new Vector3(0.20f, 0.28f, 1f) * (1f + 0.28f * cue);
                a.color = new Color(1f, 1f, 1f, Mathf.Lerp(Mathf.Lerp(0.40f, 0.96f, t), 1f, cue));
                b.color = new Color(1f, 1f, 1f, Mathf.Lerp(Mathf.Lerp(0.96f, 0.40f, t), 1f, cue));
            }
        }

        void TickSwapFx()
        {
            float t = (Time.time - _swapFxAt) / SwapFxSec;
            bool on = t >= 0f && t < 1f;
            if (_swapRing == null && on)
            {
                //  ⚠️ 차례 8(슬라임 위)에 두었더니 꽉 찬 빛이 몸을 살짝 밝힐 뿐 **보이지 않았다** (10-10 화면).
                //     몸 **뒤**(2)에 깔아 둘레로 번져 나오게 한다
                _swapRing = NewSprite("SwapRing", 2);
                _swapRing.sprite = PixelSprites.Halo();
                _swapSpark = NewSprite("SwapSpark", 9);
                _swapSpark.sprite = PixelSprites.Disc();
            }
            if (_swapRing == null) return;
            _swapRing.enabled = _swapSpark.enabled = on;
            if (!on) return;
            if (_segPos.Count != 0) _swapTo = _segPos[0];
            //  ① 불빛 — 앞 절반 동안 날아간다 (끝에서 살짝 느려진다)
            float f = Mathf.Clamp01(t / 0.5f); f = 1f - (1f - f) * (1f - f);
            _swapSpark.enabled = t < 0.5f;
            _swapSpark.transform.position = Vector2.Lerp(_swapFrom, _swapTo, f) + new Vector2(0f, 0.35f * Mathf.Sin(f * Mathf.PI));
            _swapSpark.transform.localScale = Vector3.one * 0.22f;
            var sc = Color.Lerp(BodyCol, Color.white, 0.5f); _swapSpark.color = sc;
            //  ② 빛 고리 — 불빛이 닿는 순간부터 퍼진다
            float g = Mathf.Clamp01((t - 0.35f) / 0.65f);
            _swapRing.enabled = t >= 0.35f;
            _swapRing.transform.position = _swapTo;
            _swapRing.transform.localScale = Vector3.one * Mathf.Lerp(1.4f, 2.8f, g);
            //  ⚠️ 0.65 는 밝은 바닥 위에서 거의 안 보였다 (10-10 화면) — 더 밝고 진하게
            var rc = Color.Lerp(BodyCol, Color.white, 0.35f); rc.a = 0.95f * (1f - g) * (1f - g * 0.3f); _swapRing.color = rc;
        }

        void TickTwinView()
        {
            TickSwapViews();
            var ob = (_L != null && _L.Twin && _st != null) ? _st.Ob : null;
            TickSwapFx();
            int n = ob != null ? ob.Count : 0;
            if (n == 0) return; // 판이 바뀌면 BuildSwapViews에서 모두 비운다.

            while (_twinSegs.Count < n)
            {
                int i = _twinSegs.Count;
                _twinSegs.Add(NewSprite("Twin", 3));
                _twinPos.Add(CellPos(ob[i]));
                if (i > 0)
                {
                    var link = NewSprite("TwinLink", 5);
                    link.sprite = PixelSprites.Round();
                    _twinLinks.Add(link);
                }
                for (int k = 0; k < 2; k++)
                {
                    var bubble = NewSprite("TwinBubble", 7);
                    bubble.sprite = PixelSprites.Disc();
                    _twinBubbles.Add(bubble);
                }
            }

            float age = Time.time - _swapFxAt;
            float settle = Mathf.Sin(Mathf.Clamp01(age / 0.32f) * Mathf.PI);
            var tint = Color.Lerp(BodyCol, TwinCol, Mathf.SmoothStep(0f, 1f, age / 0.21f));
            for (int i = 0; i < _twinSegs.Count; i++)
            {
                var seg = _twinSegs[i];
                bool on = i < n;
                seg.enabled = _twinBubbles[2 * i].enabled = _twinBubbles[2 * i + 1].enabled = on;
                if (i > 0) _twinLinks[i - 1].enabled = false;
                if (!on) continue;

                Vector2 want = CellPos(ob[i]);
                _twinPos[i] = _twinSnap ? want : Vector2.MoveTowards(_twinPos[i], want, Time.deltaTime * 9f);

                // 밑면을 고정하고 교대 직후에만 살짝 눌렀다가 천천히 숨을 쉰다.
                float breath = Mathf.Sin(Time.time * 1.8f - i * 0.55f);
                float squash = 0.045f + 0.035f * breath + 0.095f * settle;
                float w = K.segmentSize * (1f + 0.30f * squash);
                float h = K.segmentSize * (1f - squash);
                seg.sprite = PixelSprites.Drop(Mathf.RoundToInt(1f + 14f * squash));
                seg.color = tint;
                seg.transform.localScale = new Vector3(w, h, 1f);
                seg.transform.position = _twinPos[i] + Vector2.up * ((h - K.segmentSize) * 0.5f);
                TickTwinBubbles(i, seg.transform.position, w, h);

                // 포탈 양쪽의 마디나 나란히 닿은 꼬리와 머리는 잇지 않는다.
                if (i == 0) continue;
                int a = ob[i - 1], b = ob[i];
                if (Mathf.Abs(_L.X(a) - _L.X(b)) + Mathf.Abs(_L.Y(a) - _L.Y(b)) != 1) continue;
                var prev = _twinSegs[i - 1].transform;
                var link = _twinLinks[i - 1];
                link.enabled = true;
                link.color = tint;
                FitBodyLink(link, prev.position, seg.transform.position, prev.localScale.x, prev.localScale.y, w, h);
            }
            _twinSnap = false;

            // 열쇠는 몸을 따라 내려앉는다. 빛나는 흰 심 대신 연한 민트색 테만 남긴다.
            if (_twinRing == null)
            {
                _twinRing = NewSprite("TwinKeyRing", 10);
                _twinCore = NewSprite("TwinKeyCore", 11);
                _twinRing.sprite = _twinCore.sprite = PixelSprites.Diamond();
            }
            var head = _twinSegs[0].transform;
            float height = head.localScale.y;
            _twinRing.transform.position = _twinCore.transform.position = head.position + Vector3.up * (0.12f * height);
            _twinRing.transform.localScale = new Vector3(0.36f, 0.50f * height, 1f);
            _twinCore.transform.localScale = new Vector3(0.19f, 0.27f * height, 1f);
            _twinRing.color = TwinKeyRing;
            _twinCore.color = TwinKeyCore;
        }

        void TickTwinBubbles(int segment, Vector2 center, float w, float h)
        {
            // 동시에 떠오르지 않도록 마디별로 시차를 둔다.
            for (int k = 0; k < 2; k++)
            {
                int index = segment * 2 + k;
                var bubble = _twinBubbles[index];
                float t = Mathf.Repeat(Time.time * (0.31f + 0.09f * Hash(index + 5)) + index * 0.41f, 1f);
                float x = (k == 0 ? -0.24f : 0.23f) + 0.045f * Mathf.Sin(t * 5f + segment);
                bubble.transform.position = center + new Vector2(x * w, (t - 0.5f) * 0.6f * h);
                bubble.transform.localScale = Vector3.one * Mathf.Lerp(0.055f, 0.11f, t);
                var color = TwinCol * 0.55f;
                color.a = 0.46f * Mathf.Sin(t * Mathf.PI);
                bubble.color = color;
            }
        }
    }
}
