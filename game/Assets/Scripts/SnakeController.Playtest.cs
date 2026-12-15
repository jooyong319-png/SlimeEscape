#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SlimeEscape
{
    public partial class SnakeController
    {
        // 배치 전용. 저장·로그를 쓰지 않고 실제 컨트롤러로 본편과 도전을 전부 통과한다.
        bool _campaignTest;
        const string TestKey = "SlimeEscape.Playtest";

        public static void TestCampaign()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch mode only");
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            SessionState.SetBool(TestKey, true);
            EditorApplication.isPlaying = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BeginPlaytest()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(TestKey, false)) return;
            SessionState.EraseBool(TestKey);
            var controller = GameObject.Find("Game")?.GetComponent<SnakeController>();
            if (!controller) { Debug.LogError("Game controller missing"); EditorApplication.Exit(1); return; }
            controller._campaignTest = true;
            controller._mute = true;
            controller._title = false;
            controller.ReadRecords("");
            controller.Load(0);
            EditorApplication.update += controller.CheckNextLevel;
        }

        void CheckNextLevel()
        {
            try
            {
                void Check(bool ok, string message)
                {
                    if (!ok) throw new InvalidOperationException($"{Def.id} at step {_steps}: {message}");
                }
                Check(Unlocked(_index), "locked");
                if (_index == 0)
                {
                    Check(Def.tutorial && Unlocked(_storyCount) && !Unlocked(4), "initial unlocks");
                    ReadRecords("1-0:15,1-1:13,1-2:15,1-3:18,1-4:19,1-5:21,1-6:31,1-7:26,1-8:43", 9);
                    Check(NextUncleared() == 9 && Unlocked(12) && !Unlocked(13), "old unlocks");
                    ReadRecords(WriteRecords());
                    Check(NextUncleared() == 9 && Stars(_set.levels[0]) == 3 && !Cleared("1-7") && !Cleared("1-8"), "old stars");
                    // 98판을 모두 끝낸 기록에서 옛 최종판과 도전 기록은 제자리에 남는다.
                    var prior = new System.Collections.Generic.List<string>();
                    foreach (var d in _set.levels)
                        if (!string.IsNullOrEmpty(d.previousId)) prior.Add(d.previousId + ":" + d.bestStar);
                    ReadRecords(string.Join(",", prior), 10);
                    ReadRecords(WriteRecords());
                    Check(prior.Count == 98 && _recs.Count == 98 && NextUncleared() == 24, "inserted story");
                    foreach (var d in _set.levels)
                        Check(Stars(d) == (string.IsNullOrEmpty(d.previousId) ? 0 : 3), "mapping " + d.id);
                    Check(Unlocked(_storyCount - 1) && !Cleared("C-13") && Cleared("C-12"), "restored unlocks");
                    // 판을 새로 로드하지 않고 이어가기 대상만 확인한다.
                    _index = 24;
                    Check(NextLevelIndex() == 36, "skip completed stretch");
                    _index = 80;
                    Check(NextLevelIndex() == _storyCount - 1, "keep final escape");
                    _index = 0;
                    Check(NextLevelIndex() == 1, "replay original");
                    ReadRecords("1-24:old,1-85:100059,C-12:28", 10);
                    Check(_priorClears.Contains("1-25") && !Progressed("1-24") &&
                          Stars(_set.levels[_storyCount - 1]) == 1, "moved records");
                    ReadRecords("");
                    Check(!Unlocked(4) && !HasSave && NextUncleared() == 0 && CountRescued() == 0, "empty progress");
                    foreach (string key in new System.Collections.Generic.HashSet<string>(Landscapes) { "meadow" })
                    foreach (string suffix in new[] { "", "-tall" })
                    {
                        var png = Resources.Load<TextAsset>("Scenery/" + key + suffix);
                        Check(png && png.bytes.Length > 0, "missing background " + key + suffix);
                        Resources.UnloadAsset(png);
                    }
                    ToggleChallenge();
                    Check(MenuTarget() == _storyCount, "first challenge");
                    MenuPage(1);
                    Check(MenuTarget() == _storyCount + MenuPer, "second challenge page");
                    MenuPage(1);
                    Check(MenuTarget() == _storyCount + 12, "third challenge page");
                    MenuPage(1);
                    Check(MenuTarget() == _storyCount + 18, "last challenge page");
                    for (int i = 0; i < 3; i++) MenuPage(-1);
                    Check(MenuTarget() == _storyCount, "first challenge page");
                    ToggleChallenge();
                    Step(SnakeEngine.Dir.Right);
                    Undo();
                    Check(_steps == 0 && _st.Head == _L.Start, "undo");
                    Restart();
                }
                // 같은 몸·먹이에서 상자 위치나 금 간 바닥만 바뀌어도 별도 상태여야 한다.
                if (_st.Bx.Count > 0 || Array.Exists(Def.grid, row => row.Contains("X")))
                {
                    var copy = SnakeEngine.StartState(_L);
                    if (copy.Bx.Count > 0)
                    {
                        copy.Bx[0]++;
                        Check(LostSet.Key(copy) != LostSet.Key(_st), "box position ignored");
                        copy.Bx[0]--;
                    }
                    copy.Cm ^= 1;
                    Check(LostSet.Key(copy) != LostSet.Key(_st), "broken floor ignored");
                }
                if (Def.states <= 5000)
                {
                    var hints = LostSet.Build(_L);
                    var from = _st;
                    Check(hints.Ready && hints.ToGo(from) == Def.best, "hint distance");
                    for (int i = 0; i < Def.best; i++)
                    {
                        Check(hints.Nudge(_L, from, out var dir), "no hint");
                        Check(SnakeEngine.Step(_L, from, dir, out from), "invalid hint");
                    }
                    Check(SnakeEngine.IsWin(_L, from), "incomplete hints");
                }
                if (_L.Swaps.Count > 0)
                {
                    var start = _st;
                    SwapKeyPressed();
                    Check(ExplainPad && _st == start && _steps == 0 && _undo.Count == 0, "pad key changed play");
                }
                Check(_scenery && _scenery.sprite && _distance && _chamber, "chamber");
                Check(_boxViews.Count == _st.Bx.Count && _ports.Count == _L.Portal.Count, "object views");
                foreach (var port in _ports)
                    Check(!port.vortex.enabled && !port.ripple.enabled, "unlit portal");
                if (string.IsNullOrEmpty(Def.previousId))
                {
                    foreach (char c in Def.sol)
                    {
                        Step((SnakeEngine.Dir)"↑↓←→↧⇄".IndexOf(c));
                        Animate(1.5f);
                    }
                    Check(_won && _st.Sc == 0 && _steps == Def.best, "normal path");
                    ClearAndAdvance();
                    Check(_result && _resultStars == 1 && Stars(Def) == 1, "normal score");
                    _result = false;
                    Restart();
                }
                int previous = _index;
                foreach (char c in Def.starSol)
                {
                    int before = _steps;
                    int dm = _st.Dm;
                    Step((SnakeEngine.Dir)"↑↓←→↧⇄".IndexOf(c));
                    foreach (var port in _ports)
                        Check(port.vortex.enabled == ((_st.Dm & (1 << port.door)) != 0), "portal power");
                    // 예전 1-38은 포탈에서 나온 즉시 낙하한다. 도착한 바닥이 아닌 두 고리에 파동이 나야 한다.
                    if (Def.previousId == "1-38" && _steps == 8)
                        Check(_warpAt == Time.time && _L.Portal.TryGetValue(_warpIn, out var hop)
                              && hop.To == _warpOut && _warpOut != _st.Head
                              && _ports.TrueForAll(p => p.ripple.enabled), "portal landing cue");
                    if (_st.Swapped)
                        Check(_swapFxAt == Time.time && _swapFrom == CellPos(_st.Ob[0])
                            && _swapTo == CellPos(_st.Head), "swap cue");
                    if (_L.Twin)
                    {
                        var resting = _st.Ob;
                        LateUpdate();
                        Check(_twinSegs.FindAll(part => part.enabled).Count == resting.Count &&
                              _twinBubbles.FindAll(dot => dot.enabled).Count == resting.Count * 2, "resting body");
                        for (int j = 0; j < _twinLinks.Count; j++)
                        {
                            bool adjacent = j + 1 < resting.Count &&
                                (CellPos(resting[j]) - CellPos(resting[j + 1])).sqrMagnitude == 1f;
                            Check(_twinLinks[j].enabled == adjacent && _twinLinkInk[j].enabled == adjacent,
                                  "resting link or portal gap");
                        }
                    }
                    if (((_st.Dm ^ dm) & SnakeEngine.SW) != 0)
                        Check(_swFlipAt == Time.time, "switch cue");
                    for (int i = 0; i < _L.Doors.Count; i++)
                        if ((_st.Dm & (1 << i)) != 0)
                            Check(HomeCoverage(i) == _L.Doors[i].Cells.Count, "completed home indicator");
                    Animate(1.5f);
                    Check(_steps == before + 1 && _landed, "input or landing");
                }
                Check(_won && _st.Sc != 0 && _steps == Def.bestStar, "win");
                ClearAndAdvance();
                Check(_result && _resultStars == 3 && Stars(Def) == 3, "result");
                AdvanceNow();
                if (previous == _storyCount - 1)
                {
                    Check(_allDone && !_result, "no ending");
                    Check(RescuedCount() == _storyCount && _rescuedIdx.Contains(previous), "ending friends");
                    Check(!_guideCam.enabled && _guide._st.Length == 1 && _guide._demoKeys.Length == 0, "ending hero");
                    _guide.Animate(0f);
                    _guide.LateUpdate();
                    Check(_guide._segs[0].enabled && _guide._segInk[0].enabled && _guide._keyCore.enabled
                          && _guide._bubbles.Exists(b => b.sr.enabled), "ending hero layers");
                    _wonAt = Time.time - 10f;
                    Update();
                    Check(_allDone && !_result, "ending re-opened result");
                    LeaveEnding(false);
                    Check(_menu && !_allDone, "no way back");
                    _menu = false;
                    Load(_storyCount);
                }
                else if (previous == _set.levels.Length - 1)
                {
                    Check(_menu && !_allDone && _menuCh != Challenge, "challenge overflow");
                    Check(NextUncleared() == _storyCount - 1 && _recs.Count == _set.levels.Length, "progress");
                    Check(CountRescued() == _set.levels.Length, "all friends");
                    Debug.Log($"[CampaignTest] PASS {_recs.Count} levels, {_storyCount} story, {_recs.Count - _storyCount} challenge");
                    EditorApplication.update -= CheckNextLevel;
                    EditorApplication.Exit(0);
                }
                else Check(_index == previous + 1 && !_result && !_won, "next");
            }
            catch (Exception e)
            {
                EditorApplication.update -= CheckNextLevel;
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
