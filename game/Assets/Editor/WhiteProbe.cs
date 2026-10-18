using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SlimeEscape.EditorTools
{
    /// <summary>
    /// (10-18 루프 12) 흰 네모 찾기 — Play 중 지정한 시각에 **화면 한 점 위에 그려진 조각**을 전부 적는다.
    /// WhiteProbe.Arm(초, 화면x, 화면y(위가 0), 파일) 로 걸어 두면 그 시각에 한 번 적고 풀린다.
    /// </summary>
    public static class WhiteProbe
    {
        static double _at; static float _x, _y; static string _file; static bool _armed;

        static int _left; static float _every;
        /// delay 초 뒤부터 every 초마다 count 번 적는다 (파일 이름 끝에 _0, _1 …)
        public static void Arm(float delay, float x, float y, string file, int count = 1, float every = 0.5f)
        {
            _at = EditorApplication.timeSinceStartup + delay; _x = x; _y = y; _file = file; _armed = true;
            _left = count; _every = every;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
        }

        /// 지금 바로 한 번 적는다 (ShotTour 의 probe 키가 부른다)
        public static void DumpNow(float x, float y, string file)
        {
            _x = x; _y = y; _file = file; _left = 0;
            Dump();
        }

        static void Tick()
        {
            if (!_armed || EditorApplication.timeSinceStartup < _at) return;
            if (!Application.isPlaying) return;
            _left--;
            if (_left <= 0) { _armed = false; EditorApplication.update -= Tick; }
            else _at = EditorApplication.timeSinceStartup + _every;
            Dump();
        }

        static void Dump()
        {
            var sb = new StringBuilder();
            sb.AppendLine("t=" + Time.time.ToString("0.00"));
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                sb.AppendLine("cam " + cam.name + " en=" + cam.enabled + " rect=" + cam.pixelRect + " pos=" + cam.transform.position + " size=" + cam.orthographicSize);
                if (!cam.enabled) continue;
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    var srr = r as SpriteRenderer;
                    if (srr != null && srr.color.a < 0.2f) continue;
                    var b = r.bounds;
                    var p0 = cam.WorldToScreenPoint(b.min); var p1 = cam.WorldToScreenPoint(b.max);
                    float sy = Screen.height - _y;
                    if (_x >= p0.x - 2 && _x <= p1.x + 2 && sy >= p0.y - 2 && sy <= p1.y + 2)
                        sb.AppendLine("  " + r.GetType().Name + " " + r.name + (srr != null ? " sp=" + (srr.sprite ? srr.sprite.rect.size.ToString() : "NULL") + " col=" + srr.color : "") + " world=" + b.center + " size=" + b.size + " order=" + r.sortingOrder + " parent=" + (r.transform.parent ? r.transform.parent.name : "-"));
                }
            }
            File.WriteAllText(_file + "_" + _left + ".txt", sb.ToString());
        }
    }
}
