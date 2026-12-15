using System.Collections.Generic;
using UnityEngine;

namespace SlimeEscape
{
    // 푸른 가로 문양과 따뜻한 세로 문양을 색과 모양 두 가지로 구분한다.
    // 스위치에 새겨진 문양은 지금 막힌 쪽이다. 밟으면 같은 돌이 사라진다.
    public partial class SnakeController
    {
        static readonly Color SwAEdge = new Color32(0xaf, 0xcf, 0xf7, 0xff);
        static readonly Color SwBEdge = new Color32(0xef, 0xd1, 0xa4, 0xff);

        readonly List<(SpriteRenderer stone, SpriteRenderer outline, bool vertical)> _swBlocks
            = new List<(SpriteRenderer, SpriteRenderer, bool)>();
        readonly List<(SpriteRenderer plate, SpriteRenderer cap, SpriteRenderer light, int cell)> _swButtons
            = new List<(SpriteRenderer, SpriteRenderer, SpriteRenderer, int)>();
        float _swLook;
        float _swFlipAt = -9f;
        int _swShown = -1;

        void BuildSwitchViews()
        {
            _swBlocks.Clear();
            _swButtons.Clear();
            ClearLinkSparks();
            _swShown = -1;
            _swFlipAt = -9f;
            _swLook = 0f;
            if (!_L.HasSwitch) return;
            foreach (int c in _L.SwOff) AddSwBlock(c, false);
            foreach (int c in _L.SwOn) AddSwBlock(c, true);
            foreach (int c in _L.Switches)
            {
                var plate = NewSprite("SwPlate", 3);
                plate.transform.position = CellPos(c) + Vector2.down * .40f;
                plate.transform.localScale = new Vector3(.96f, .18f, 1);
                var cap = NewSprite("SwButton", 0);
                var light = NewSprite("SwLight", 4);
                light.sprite = PixelSprites.Soft();
                light.transform.position = CellPos(c) + Vector2.down * .33f;
                _swButtons.Add((plate, cap, light, c));
            }
        }

        void AddSwBlock(int cell, bool vertical)
        {
            var stone = NewSprite("SwBlock", -2);
            stone.sprite = RelicSprites.Block(vertical, false);
            var outline = NewSprite("SwOutline", -1);
            outline.sprite = RelicSprites.Block(vertical, true);
            stone.transform.position = outline.transform.position = CellPos(cell);
            _swBlocks.Add((stone, outline, vertical));
        }

        void TickSwitchViews()
        {
            if (_L == null || !_L.HasSwitch) return;
            bool vertical = (_st.Dm & SnakeEngine.SW) != 0;
            int on = vertical ? 1 : 0;
            bool changed = _swShown != on;
            if (changed && _swShown >= 0) _swFlipAt = Time.time;
            _swShown = on;
            _swLook = Mathf.MoveTowards(_swLook, on, Time.deltaTime / .15f);

            float age = Time.time - _swFlipAt;
            float flash = Mathf.Sin(Mathf.PI * Mathf.Clamp01(age / .82f));
            float punch = Mathf.Sin(Mathf.PI * Mathf.Clamp01(age / .25f));
            foreach (var block in _swBlocks)
            {
                float solid = block.vertical ? _swLook : 1f - _swLook;
                var tint = block.vertical ? SwBEdge : SwAEdge;
                block.stone.enabled = solid > 0f;
                block.stone.color = new Color(1, 1, 1, solid);
                block.stone.transform.localScale = Vector3.one * (.96f + .08f * punch);
                // 사라진 자리의 네 귀퉁이는 고정한다. 방금 바뀐 양쪽을 같은 박자로 밝힌다.
                var mark = Color.Lerp(tint, Color.white, flash * .85f);
                mark.a = Mathf.Max((1f - solid) * .57f, flash * .78f);
                block.outline.enabled = mark.a > .01f;
                block.outline.color = mark;
                block.outline.transform.localScale = Vector3.one * (.95f + .08f * punch);
            }

            foreach (var button in _swButtons)
            {
                bool pressed = _st.Head == button.cell || (_L.Twin && _st.Ob[0] == button.cell);
                float height = pressed ? .16f : .54f;
                if (changed)
                {
                    button.plate.sprite = RelicSprites.Plinth(vertical);
                    button.cap.sprite = RelicSprites.Button(vertical);
                }
                button.cap.transform.position = CellPos(button.cell) + Vector2.up * (-.38f + height * .5f);
                button.cap.transform.localScale = new Vector3(.80f, height, 1);
                // 머리에 가려져도 양쪽 끝에서 눌림을 볼 수 있다.
                var light = Color.Lerp(vertical ? SwBEdge : SwAEdge, Color.white, flash);
                light.a = .35f + .65f * flash;
                button.light.color = light;
                button.light.transform.localScale =
                    new Vector3(.91f + (pressed ? .43f * flash : 0f), .038f + .048f * flash, 1);
            }
        }
    }
}
