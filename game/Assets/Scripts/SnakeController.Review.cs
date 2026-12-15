#if SLIME_CAMPAIGN_REVIEW && UNITY_WEBGL && !UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace SlimeEscape
{
    // BuildWeb.Review 전용. 빈 브라우저에서 Enter로 시작한다. 각 판이 표시된 뒤 J로 계속한다.
    public partial class SnakeController
    {
        IEnumerator Start()
        {
            if (_demo) yield break;
            while (_title || _menu || _intro) yield return null;
            _mute = true;
            Time.maximumDeltaTime = 1.5f;
            Time.timeScale = 8f;
            int completed = 0, inputs = 0;
            while (completed < _set.levels.Length)
            {
                if (completed != _index || !Unlocked(_index))
                    throw new System.InvalidOperationException($"Review order {completed} {Def.id}");
                yield return new WaitForSeconds(2.2f);
                yield return null;
                Debug.Log($"[Board] {Def.id}");
                while (!Input.GetKeyDown(KeyCode.J)) yield return null;
                // 움직일 수 있는 다른 첫 수를 시험하고 되돌린다.
                string path = Def.starSol;
                for (int d = 0; d < 4; d++)
                {
                    if ("↑↓←→"[d] == path[0]) continue;
                    var initial = _st;
                    Step((SnakeEngine.Dir)d);
                    if (_steps == 0) continue;
                    yield return null;
                    Undo();
                    if (_st != initial || _steps != 0) throw new System.InvalidOperationException("Undo " + Def.id);
                    yield return null;
                    break;
                }
                for (int i = 0; i < path.Length; i++)
                {
                    while (!_landed) yield return null;
                    Step((SnakeEngine.Dir)"↑↓←→↧⇄".IndexOf(path[i]));
                    inputs++;
                    if (_steps != i + 1) throw new System.InvalidOperationException($"Step {Def.id} {i}");
                    if (i % 3 == 2 || _won || !_landed || _st.Swapped) yield return null;
                    else Animate(0.8f);
                }
                if (!_won) throw new System.InvalidOperationException("Win " + Def.id);
                while (!_result) yield return null;
                yield return new WaitForSeconds(1.55f);
                if (_resultStars != 3 || Stars(Def) != 3 || _steps != Def.bestStar)
                    throw new System.InvalidOperationException("Stars " + Def.id);
                Debug.Log($"[Cleared] {Def.id} {_steps} {_resultStars}");
                completed++;
                if (LastStory) Time.timeScale = 1f;
                AdvanceNow();
                if (_allDone)
                {
                    Debug.Log("[Walkout]");
                    while (!_endTable) yield return null;
                    Debug.Log("[Summary]");
                    // 플레이어의 키로 판 고르기와 도전에 들어간다.
                    while (_allDone || _menu) yield return null;
                    Time.timeScale = 8f;
                }
            }
            Time.timeScale = 1f;
            if (!_menu || _allDone || _menuCh == Challenge) throw new System.InvalidOperationException("Return");
            Debug.Log($"[ReviewDone] {completed} {inputs}");
        }
    }
}
#endif
