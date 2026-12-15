using UnityEngine;

namespace SlimeEscape
{
    // 판 안쪽은 완전히 투명하게 오려 둔 풍경. 굴이 바뀔 때만 그림을 읽고 카메라가 움직여도 격자와 겹치지 않는다.
    public partial class SnakeController
    {
        static readonly string[] Landscapes = {
            "depths", "depths", "frost", "frost", "fault", "fault", "shrine", "shrine",
            "vault", "vault", "garden", "garden", "dawn", "night"
        };

        // Resources의 .bytes는 PNG다. 웹 빌드에는 압축한 채로 넣고 필요한 장면만 GPU에 올린다.
        sealed class Landscape
        {
            string _source;
            public Texture2D Texture { get; private set; }
            public Sprite Image { get; private set; }

            public void Select(string name, bool portrait, bool makeSprite)
            {
                string key = portrait ? name + "-tall" : name;
                if (_source == key && Texture != null) return;
                var file = Resources.Load<TextAsset>("Scenery/" + key);
                if (!file) { Debug.LogError("Missing scenery " + key); return; }
                Clear();
                Texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                if (!Texture.LoadImage(file.bytes, true))
                    throw new System.InvalidOperationException("Scenery " + key);
                Resources.UnloadAsset(file);
                _source = key;
                if (!makeSprite) return;
                Image = Sprite.Create(Texture, new Rect(0,0,Texture.width,Texture.height),
                    Vector2.one * .5f, Texture.height, 0, SpriteMeshType.FullRect);
                Image.hideFlags = HideFlags.HideAndDontSave;
            }

            public void Clear()
            {
                if (Image) Destroy(Image);
                if (Texture) Destroy(Texture);
                Image = null; Texture = null; _source = null;
            }
        }

        readonly Landscape _landscape = new Landscape(), _meadow = new Landscape();
        SpriteRenderer _scenery;
        readonly SpriteRenderer[] _dust = new SpriteRenderer[24];
        Material _chamber;
        Texture2D _distance;
        int _landChapter;
        bool _landPortrait;

        // 갈 수 있는 칸의 바깥 모양을 따라 벽을 남긴다. 조각, 금 간 바닥, 얼음과 스위치는
        // 진행 중 바뀌어도 바탕과 섞이지 않는다. 판을 지을 때 한 번만 계산한다.
        void ShapeChamber()
        {
            const int margin = 3, scale = 8, radius = scale*5/2;
            int w = _L.W + 2*margin, h = _L.H + 2*margin;
            int width = w*scale, height = h*scale;
            var mask = new Color32[width*height];
            for (int i=0; i<mask.Length; i++) mask[i].r = 255;
            for (int cy=0; cy<_L.H; cy++)
            for (int cx=0; cx<_L.W; cx++)
            {
                int cell = cy*_L.W+cx;
                if (_L.IsWall(cell) && !_L.Ice.Contains(cell)) continue;
                int x = (margin+cx)*scale, y = (margin+cy)*scale;
                for (int j=-radius; j<scale+radius; j++)
                {
                    float dy = Mathf.Max(0f, Mathf.Abs(j+.5f-scale*.5f)-scale*.5f);
                    int row = (y+j)*width+x;
                    for (int k=-radius; k<scale+radius; k++)
                    {
                        float dx = Mathf.Max(0f, Mathf.Abs(k+.5f-scale*.5f)-scale*.5f);
                        int d = Mathf.RoundToInt(Mathf.Sqrt(dx*dx+dy*dy) * (255f/(2.5f*scale)));
                        if (d < mask[row+k].r) mask[row+k].r = (byte)d;
                    }
                }
            }
            if (_distance) Destroy(_distance);
            _distance = new Texture2D(width,height,TextureFormat.RGBA32,false,true)
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            _distance.SetPixels32(mask);
            _distance.Apply(false,true);
            if (!_chamber)
                _chamber = new Material(Resources.Load<Shader>("Scenery/Chamber")) { hideFlags = HideFlags.HideAndDontSave };
            _chamber.SetTexture("_Distance", _distance);
            _chamber.SetVector("_Bounds", new Vector4(_org.x-margin, _org.y+margin, 1f/w, -1f/h));
            _scenery.sharedMaterial = _chamber;
        }

        void OnDestroy()
        {
            if (_distance) Destroy(_distance);
            if (_chamber) Destroy(_chamber);
            _landscape.Clear();
            _meadow.Clear();
            if (_endTex) Destroy(_endTex);
        }

        void BuildBackdrop()
        {
            _landChapter = ChapterOf(Def);
            _scenery = NewSprite("Scenery", -1);
            _landPortrait = _cam.aspect < 1f;
            SelectScenery();
            ShapeChamber();
            for(int i=0; i<_dust.Length; i++)
            {
                _dust[i] = NewSprite("CaveDust",0);
                _dust[i].sprite = PixelSprites.Disc();
            }
        }

        void SelectScenery()
        {
            _landscape.Select(Landscapes[Mathf.Clamp(_landChapter - 1, 0, Landscapes.Length - 1)], _landPortrait, true);
            _scenery.sprite = _landscape.Image;
            // 같은 동굴의 두 번째 구간은 조금 더 환하다. 13굴에서 처음으로 햇빛이 들어온다.
            float light = _landChapter <= 2 ? .82f : _landChapter % 2 == 0 || _landChapter == CaveDepth ? 1f : .91f;
            _scenery.color = new Color(light,light,light);
        }

        void TickBackdrop()
        {
            if (_demo || !_scenery || !_cam) return;
            float aspect = _cam.aspect;
            bool tall = aspect < 1f;
            if (tall != _landPortrait) { _landPortrait = tall; SelectScenery(); }
            if (!_scenery.sprite) return;
            float h = _cam.orthographicSize * 2f, w = h * aspect;
            Vector2 center = _cam.transform.position;
            _scenery.transform.position = center;
            _scenery.transform.localScale = new Vector3(w / _scenery.sprite.bounds.size.x, h, 1);
            bool ice = _landChapter == 3 || _landChapter == 4;
            bool sun = _landChapter >= 11 && _landChapter <= CaveDepth;
            Color glow = ice ? C32(0xbae5ff) : sun ? C32(0xffedbb) : C32(0xcac7f2);
            for (int i=0; i<_dust.Length; i++)
            {
                int k = 117*i + _landChapter*31;
                float t = Mathf.Repeat(Time.unscaledTime * (.022f + Hash(k)*.036f) + Hash(k+2), 1f);
                float x = Hash(k+5) + Mathf.Sin(t*7+i)*.018f;
                var pt = center + new Vector2(w*(x-.5f), h*(ice ? .5f-t : t-.5f));
                var pos = pt - _org;
                _dust[i].enabled = pos.x < -.4f || pos.x > _L.W+.4f || pos.y > .4f || pos.y < -_L.H-.4f;
                if (!_dust[i].enabled) continue;
                _dust[i].transform.position = pt;
                _dust[i].transform.localScale = Vector3.one * Mathf.Min(w,h) * (.002f + .003f*Hash(k+1));
                glow.a = (ice || sun ? .48f : .28f) * Mathf.Sin(t * Mathf.PI);
                _dust[i].color = glow;
            }
        }
    }
}
