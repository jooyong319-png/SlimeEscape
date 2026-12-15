using System.Collections.Generic;
using UnityEngine;

namespace SlimeEscape
{
    //  🔴 SnakeController 의 한 조각 (partial). 필드 · Awake · 판 진행은 SnakeController.cs.
    //     입력 — Update · 걸음 · 되돌리기 · 손가락
    //     2026-09-12 에 4,400줄짜리 한 파일을 구획대로 나눴다 — 내용은 한 글자도 안 바꿨다.
    public partial class SnakeController
    {
        // ---------------- 입력 ----------------
        void Update()
        {
            //  🔴 판을 다 가리는 화면(타이틀 · 설정 · 판 고르기)에서는 **판 카메라를 끈다** (09-12, 모바일 손질).
            //     가림막이 불투명해 안 보일 뿐 매 프레임 판 전체를 그리고 있었다 — 폰에서 가만히 있어도 배터리를 쓴다.
            //     세 화면 모두 IMGUI 로 화면 전체를 불투명하게 먼저 칠하므로 안 지워진 자리가 안 생긴다.
            //     돌아올 때는 다음 프레임 Update 가 켜고 나서 그리므로 빈 프레임이 안 끼어야 한다 — ⚠️ 폰에서 눈으로 확인할 것.
            //  ⚠️ 시범(_demo)의 _cam 은 **안내판 카메라**다 (SetupDemo) — 건드리면 안 된다.
            //  ⚠️ 안내 화면(_intro)은 판 위에 겹쳐 그리는지 확인을 안 해서 넣지 않았다.
            //     소리는 그대로 난다 — AudioListener 는 카메라와 다른 부품이다.
            //  🔴 스크립트가 **게임 도중에 다시 읽히면** (에디터 기본값 "Recompile And Continue Playing")
            //     판(_L)·상태(_st)·기록(_recs)처럼 유니티가 못 담는 것만 빈 채로 되살아난다.
            //     그러면 매 프레임 NullReferenceException 이 쏟아졌다 (09-15, 다듬기 루프에서 잡음).
            //     그 자리에서 기록과 판을 다시 연다. 빌드에서는 일어나지 않는 일이다 — 에디터만 스크립트를 다시 읽는다.
            if (!_demo && _L == null && _set != null && _set.levels != null && _set.levels.Length > 0)
            { LoadProgress(); Load(_index); _guideSlide = -1; }   // 시범도 다시 세우게 한다 (int 라 -2 로 남아 있다)

            if (!_demo && _cam != null) _cam.enabled = !(_title || _settings || _menu);
            if (!_demo && LastStory && !_title && !_settings && !_menu && !_allDone)
                PrepareExit(Screen.width, Screen.height);

            //  타이틀·설정에서는 판 입력을 안 받는다. 화살표를 눌러도 슬라임이 움직이면 안 된다.
            if (!_demo && (_title || _settings))
            {
                //  🔴 판 1-0 은 안내판 자리를 비워두려고 카메라 폭을 줄여 놓는다.
                //     타이틀에서는 그 자리를 아무도 안 비춰서 쓰레기 화소가 뜬다
                //     (09-04 밤에 안내판에서 겪은 그것). 화면을 다 쓰게 되돌린다.
                //  세로 폰 튜토리얼은 폭이 아니라 **높이**를 줄여 둔다 (09-12) — 둘 다 본다.
                if (_cam != null && (_cam.rect.width < 0.999f || _cam.rect.height < 0.999f))
                    _cam.rect = new Rect(0f, 0f, 1f, 1f);
                //  (10-21 루프 60) 키보드만으로도 — 타이틀 엔터 = 이어하기(없으면 새로 하기) · 설정 Esc = 돌아가기
                bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
                if (_title && _askWipe && Input.GetKeyDown(KeyCode.Escape)) { _askWipe = false; return; }
                if (_title && !_askWipe && _startAt < 0f && enter) { StartShowBegin(HasSave ? 1 : 0); return; }
                if (_settings && Input.GetKeyDown(KeyCode.Escape))
                {
                    if (_askReset) _askReset = false;
                    else { _settings = false; if (_settingsFrom == 2) _menu = true; else if (_settingsFrom != 1) _title = true; }
                    return;
                }
                Animate(Time.deltaTime);
                return;
            }

            //  🔴 시범은 사람 입력을 안 받는다. 정해진 방향을 스스로 누르고,
            //     다 하면 처음으로 돌아간다. 그리는 것은 본판과 똑같이 돈다.
            if (_demo)
            {
                if (_L == null) return;
                TickDemo();
                Animate(Time.deltaTime);
                AimCamera(false);
                return;
            }
            if (!_menu) FitBoard(false);
            //  (10-21 루프 66) 「이미 진 자리」 계산은 프레임마다 조금씩 — 한 번에 하면 몇 초 멈췄다 (LostSet.Work)
            // 앞 단계가 없어 바로 한 걸음을 요청할 수 있는 판도 준비가 끝나야 전구를 켠다.
            if (!_lostTried && Stuck && !_menu && !_intro && NextHint() == 3) Lost();
            if (_lostSet != null && !_lostSet.Done && !_won) _lostSet.Work(6f);   // (루프 83) 깼으면 그만 — 결과 화면에서 쓸데없이 돌았다
            // 🔴 이미 진 상태에서 보낸 시간을 잰다. 화면엔 아무 표시도 안 한다.
            if (_run != null && !_won && _lostSet != null && _lostSet.Ready && _lostSet.IsLost(_st))
                _run.lostSeconds += Time.deltaTime;

            if (_intro)
            {
                // 🔴 anyKeyDown 은 **마우스 버튼도 포함한다.**
                //    그대로 두면 버튼을 클릭하는 순간 Update가 먼저 안내 화면을 닫아버려서
                //    OnGUI가 화면을 안 그리고, 버튼이 클릭을 받을 기회가 없다.
                //    (08-30: "초기화 안 되는데" — 원인이 이것이었다)
                //    그래서 **키보드만** 여기서 닫는다. 마우스/터치는 OnGUI가 처리한다.
                bool mouse = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)
                          || Input.GetMouseButtonDown(2) || Input.touchCount > 0;
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) GuidePage(-1);
                else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) GuidePage(1);
                else if (Input.anyKeyDown && !mouse) CloseIntro();
                //  🔴 판은 **계속 숨쉰다** — 타이틀·설정처럼. 입력만 막는다 (09-13).
                //     여기서 그냥 return 했더니, 처음 켤 때(_intro 가 true 로 시작) 판을 연 직후 한 번도
                //     Animate 가 안 돌아 몸 이음매 같은 스프라이트가 **원점(판 왼쪽 위 칸)** 에 남았다 —
                //     안내 화면 덮개 너머로 옅은 밝은 네모가 비친 게 그것이다.
                Animate(Time.deltaTime);
                return;
            }

            // 엔딩은 마지막 판의 승리 상태를 품고 있다. 결과를 또 열거나 아래 판을 조작하지 않는다.
            if (_allDone)
            {
                if (_endTable && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return)
                                  || Input.GetKeyDown(KeyCode.KeypadEnter))) LeaveEnding(false);
                return;
            }

            // 🔴 결과 화면 — 별이 다 나온 뒤에 눌러야 넘어간다. 안 그러면 별을 못 본다.
            if (_result)
            {
                // 별이 나오는 박자에 맞춰 소리를 낸다
                float el = Time.time - _resultAt;
                while (_shown < 3 && el >= StarLead + _shown * StarBeat)
                { if (_shown < _resultStars) Ding(_shown); _shown++; }

                //  🔴 이제 결과 화면에 **단추가 있다.** 마우스·터치로도 넘기면
                //     단추를 누르는 순간 Update 가 먼저 넘겨버려서, OnGUI 가 화면을
                //     안 그리고 **단추가 클릭을 받을 기회가 없다.**
                //     (안내 화면에서 08-30 에 똑같이 겪었다 — "초기화가 안 되는데")
                //     그래서 여기서는 **키보드만** 받는다. 손가락은 단추가 받는다.
                bool mouse = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)
                          || Input.GetMouseButtonDown(2) || Input.touchCount > 0;
                if (el > StarLead + 3 * StarBeat && Input.anyKeyDown && !mouse)
                {
                    if (Input.GetKeyDown(KeyCode.Escape)) ResultMenu();
                    else if (Input.GetKeyDown(KeyCode.R)) RetryResult();
                    else AdvanceNow();
                    return;
                }
                Animate(Time.deltaTime);
                return;
            }

            // 목록 화면에서도 뒤의 판은 계속 숨쉰다. 입력만 OnGUI가 받는다.
            if (_menu)
            {
                //  🔴 목록에서도 개발자 키(F1 · N · P)는 먹게 둔다.
                //     마우스 없이 판에 들어갈 수 있어야 자동 확인이 돌아간다 (09-02).
                //  🔴 유니티 에디터가 F1 을 먹어서 게임까지 안 온다 (09-02).
                //     T 를 같은 뜻으로 둔다 — 혼자 확인할 때 필요하다.
                if (DevAllowed && (Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.T)))
                { _dev = !_dev; if (!_dev) _showPanel = false; }
                //  🔴 판 고르기에서 **나가는 길**이 없었다. Esc 로 타이틀까지 돌아간다.
                if (Input.GetKeyDown(KeyCode.Escape)) { _menu = false; _title = true; return; }
                //  (10-21 루프 60) 엔터 = 다음에 할 판(슬라임이 서 있는 선반)으로
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    int pick = MenuTarget();
                    if (pick >= 0) { _menu = false; Load(pick); }
                    return;
                }
                if (Input.GetKeyDown(KeyCode.C)) { ToggleChallenge(); return; }
                if (_dev && Input.GetKeyDown(KeyCode.N)) { _menu = false; _allDone = false; Load(_index + 1); return; }
                if (_dev && Input.GetKeyDown(KeyCode.P)) { _menu = false; _allDone = false; Load(_index - 1); return; }
                //  굴 넘기기 — 판 고르기는 굴 하나씩 보여준다 (09-12)
                //  🔴 **위아래다** (09-20). 굴은 아래에서 위로 올라간다 — 1굴이 제일 깊고,
                //     위로 갈수록 출구에 가깝다. 좌우로 넘기면 "옆으로 간다" 로 읽혀
                //     탈출하고 있다는 감각이 안 산다. 좌우 키도 함께 받는다(손버릇).
                //  🔴 (10-18 시안 D) 좌우 = **쪽 넘기기** (선반 계단이 오른쪽 위로 간다) · 위아래 = 굴 통째로
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) MenuPage(-1);
                if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) MenuPage(+1);
                if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) MenuChapter(-1);
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) MenuChapter(+1);
                Animate(Time.deltaTime);
                return;
            }

            //  🔴 소리 팝업이 열려 있으면 판은 **멈춘 것처럼** 둔다.
            //     연출은 계속 돌지만 걸음·되돌리기는 안 받는다.
            if (_volPanel)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) _volPanel = false;
                Animate(Time.deltaTime);
                return;
            }

            // 🔴 H — 한 걸음 밀기. 오래 막혔을 때만 열린다.
            if (Input.GetKeyDown(KeyCode.H) && HintAvailable) { OpenHint(); return; }

            // Esc 로 목록으로 — 언제든 나갈 데가 있어야 갇힌 느낌이 안 든다
            if (Input.GetKeyDown(KeyCode.Escape)) { _menu = true; return; }

            if (DevAllowed && (Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.T)))
            { _dev = !_dev; if (!_dev) _showPanel = false; }

            if (_dev && Input.GetKeyDown(KeyCode.F3)) { StartReplay(); return; }
            if (_replay)
            {
                if (Input.anyKeyDown && !Input.GetKeyDown(KeyCode.F3)) { _replay = false; return; }
                if (Time.time >= _replayNext) StepReplay();
                //  ⚠️ (10-18 루프 12) 여기서 Animate 를 안 불러 **재생 중엔 몸이 안 그려졌다** —
                //     판을 다시 시작하며 새로 만든 몸 마디가 자리 · 색을 못 받아 (0,0)에 **흰 네모**로 남았다
                Animate(Time.deltaTime);
                return;                                  // 재생 중엔 사람 입력을 안 받는다
            }
            if (_dev && Input.GetKeyDown(KeyCode.K)) _showPanel = !_showPanel;
            // 검증용 — 테스터를 바꿀 때 진행을 지운다
            if (_dev && Input.GetKeyDown(KeyCode.F2))
            {
                ReadRecords("", false); SaveProgress(); Load(0); return;
            }
            if (_dev && Input.GetKeyDown(KeyCode.G))
            {
                _gravity = !_gravity;
                Load(_index);
                return;
            }
            // 열렸으면 잠깐 두고 다음 방으로 — 손이 멈추지 않게
            // 🔴 출구가 있는 맵에서는 문을 채워도 **판이 안 끝난다.**
            //    문벽이 열릴 뿐이고, 넘어가려면 출구까지 걸어가야 한다.
            // 🔴 홈을 채우면 끝. 문이 스르륵 열리는 걸 보여주고 결과 화면으로 넘어간다.
            //    (출구까지 걸어가게 했더니 지루하기만 했다 — 08-30 사장님)
            // 🔴 다 빨려든 다음에 결과 화면. 연출이 잘리면 "해냈다"가 안 남는다.
            // 🔴 연출이 멈춰도 판은 **반드시** 넘어간다. 연출 하나 때문에 못 깨면 안 된다.
            if (_won && Time.time > _wonAt + WinDelay + FriendExitDelay()
                && (_blobs.Count == 0 || Time.time > _wonAt + WinDelay + 2f))
            { ClearAndAdvance(); return; }

            if (Input.GetKeyDown(KeyCode.R))
            {
                if (_run != null) _run.restart++;
                Restart(); return;
            }
            //  🔴 **판 걸러내기** (09-20 사장님). 표를 찍으면 바로 다음 판으로 넘어간다 —
            //     몇 수 두어 보고 아니다 싶으면 3 을 쳐서 계속 넘긴다. SnakeController.Pick 참고.
            if (_dev && Input.GetKeyDown(KeyCode.Alpha1)) { Pick(1); return; }
            if (_dev && Input.GetKeyDown(KeyCode.Alpha2)) { Pick(2); return; }
            if (_dev && Input.GetKeyDown(KeyCode.Alpha3)) { Pick(3); return; }

            if (_dev && Input.GetKeyDown(KeyCode.N)) { Load(_index + 1); return; }
            if (_dev && Input.GetKeyDown(KeyCode.P)) { Load(_index - 1); return; }
            if (Input.GetKeyDown(KeyCode.Z)) { Undo(); return; }

            // 🔴 **떨어지는 동안에는 방향 입력을 안 받는다** (09-05 사장님).
            //    받으면 낙하 연출이 끊기고 다음 걸음이 바로 시작돼 **"팍" 하고 떨어진다.**
            //    떨어지는 건 내가 하는 게 아니라 **일어나는 일**이다 — 끝날 때까지 기다린다.
            //    ⚠️ 되돌리기(Z)·다시하기(R)·메뉴는 위에서 이미 받았다. 그것까지 막으면 답답하다.
            if (!_landed) { Animate(Time.deltaTime); return; }

            if (Swipe(out var sdir)) { Step(sdir); return; }

            // 🔴 받침대에 몸을 놓는다 — 스페이스. 받침대가 있는 판에서만 뜻이 있다.
            if (_L.Pads.Count > 0 &&
                (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.X)))
            { Step(SnakeEngine.Dir.Drop); return; }

            // 🔴 슬라임 둘 — 조종 바꾸기: Tab · Q (키보드 교체 판에서만. 교체 칸 판은 칸을 밟아야 바뀐다)
            if (_L.Twin && (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Q)))
            {
                SwapKeyPressed();
                return;
            }

            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Step(SnakeEngine.Dir.Up);
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Step(SnakeEngine.Dir.Down);
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Step(SnakeEngine.Dir.Left);
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Step(SnakeEngine.Dir.Right);

            Animate(Time.deltaTime);
        }

        void SwapKeyPressed()
        {
            if (_L.SwapKey) Step(SnakeEngine.Dir.Swap);
            else if (_L.Swaps.Count > 0) { _padExplainAt = Time.time; Play(Sfx.Tap); }
        }

        void Step(SnakeEngine.Dir dir)
        {
            if (_won) return;                 // 열렸으면 그대로 둔다
            int before = _st.Length;
            int fromHead = _st.Head;
            if (!SnakeEngine.Step(_L, _st, dir, out var ns))
            {
                if (_run != null) _run.blocked++;      // 막힌 입력도 답답함의 신호다
                //  (10-18 손맛) 막히면 그쪽으로 살짝 밀렸다 돌아온다 — 아무 반응이 없으면 입력이 씹힌 것 같다.
                //     같은 쪽으로 연달아 박으면 반만 (계속 박으면 시끄럽다)
                var bd = SnakeEngine.Delta[(int)dir];
                if (bd.dx != 0 || bd.dy != 0)
                {
                    var bv = new Vector2(bd.dx, -bd.dy);
                    bool again = bv == _bumpDir && Time.time - _bumpAt < 0.45f;
                    _bumpDir = bv; _bumpAt = Time.time; _bumpAmp = again ? 0.5f : 1f;
                    Play(Sfx.Locked, 0.35f * _bumpAmp, 1.2f);
                }
                return;
            }
            if (_run != null) _run.moves++;
            _nudgeShow = -9f;
            _steps++;
            var dd = SnakeEngine.Delta[(int)dir];
            if (dd.dx != 0 || dd.dy != 0) _lookDir = new Vector2(dd.dx, -dd.dy);
            //  🔴 가는 쪽으로 늘어난다. 옆으로 가면 옆으로, 위아래면 위아래로.
            if (dd.dx != 0)      Jig( JigStep, -JigStep);
            else if (dd.dy != 0) Jig(-JigStep,  JigStep);
            _undo.Push(_st);
            int hadDm = _st.Dm;
            _st = ns;

            // 🔴 **어느 문이 방금 열렸나**를 Dm 이 바뀐 걸로 본다.
            //    WonDoor 로 물으면 안 된다 — 문이 채워지는 순간 엔진이 몸을 핵 하나로 줄여버려서
            //    "몸이 문에 맞나"는 이미 거짓이 되어 있다. (08-30: 판이 아예 안 깨지고 있었다)
            int opened = -1;
            for (int i = 0; i < _L.Doors.Count; i++)
                if ((hadDm & (1 << i)) == 0 && (_st.Dm & (1 << i)) != 0) { opened = i; break; }
            if (opened >= 0) { StartSuck(opened); StartLinkSparks(opened); }

            if (!_won && SnakeEngine.IsWin(_L, _st))
            {
                _wonBy = opened;
                _won = true; _wonAt = Time.time;
                // 🔴 시간은 "열린 순간"에 찍는다. 다음 판으로 넘어가는 1초가 섞이면 안 된다.
                if (_run != null) { _run.cleared = true; _run.seconds = Time.time - _runStart; }
            }

            _freeHeadAt = opened >= 0 && !_won ? Time.time : -9f;
            if (_st.Length > before)
            {
                _pop = K.growPop;
                _segPos.Add(_segPos[_segPos.Count - 1]);               // 새 꼬리는 옛 꼬리 자리에서 시작
            }

            //  🔴 소리 (09-13) — 홈이 다 찼으면 빨려드는 소리 하나만. 셋이 겹치면 뭐가 났는지 모른다.
            //     먹을 때는 몸이 길수록 조금씩 높아진다 — 차오르는 게 귀로도 들린다.
            if (opened >= 0) Play(Sfx.Door);
            else if (_st.Swapped) Play(Sfx.Seat, 0.7f, 1.12f);
            else if (_st.Length > before) Play(Sfx.Eat, 1f, 1f + 0.025f * Mathf.Min(12, _st.Length - 2));
            else Play(Sfx.Step, 1f, UnityEngine.Random.Range(0.94f, 1.06f));
            //  기믹 소리는 위의 소리에 **얹는다** (09-16). 앞 상태는 방금 쌓은 되돌리기 맨 위다.
            if (_undo.Count > 0)
            {
                var prev = _undo.Peek();
                if (((prev.Dm ^ _st.Dm) & SnakeEngine.SW) != 0)
                    Play(Sfx.Tap, 0.95f, (_st.Dm & SnakeEngine.SW) != 0 ? 1.25f : 0.80f);
                bool pushed = prev.Bx.Count != _st.Bx.Count;
                for (int i = 0; !pushed && i < _st.Bx.Count; i++) pushed = prev.Bx[i] != _st.Bx[i];
                if (pushed) Play(Sfx.Push, 1f, UnityEngine.Random.Range(0.95f, 1.05f));
                if (_st.Cm != prev.Cm) Play(Sfx.Crack, 1f, UnityEngine.Random.Range(0.93f, 1.07f));
            }
            if (_st.Slid > 1) Play(Sfx.Slide, Mathf.Clamp01(0.6f + 0.1f * _st.Slid));

            // 🔴 몇 칸을 떨어졌나. Settle은 몸 전체를 같은 칸수만큼 아래로 옮기므로,
            //    머리가 걸음만 했을 때의 줄보다 얼마나 아래에 있는지가 곧 낙하 칸수다.
            int steppedRow = fromHead / _L.W + SnakeEngine.Delta[(int)dir].dy;
            _fall = Mathf.Max(0, _st.Head / _L.W - steppedRow);
            // 포탈은 이동의 마지막 칸에서 발동한다. 출구에서 곧장 떨어져도 양쪽에 파동이 남는다.
            if (_L.Portal.Count > 0 && (dd.dx != 0 || dd.dy != 0))
            {
                int entry = fromHead + (dd.dy * _L.W + dd.dx) * _st.Slid;
                if (_L.Portal.TryGetValue(entry, out var hop) && (hadDm & (1 << hop.Door)) != 0)
                {
                    _warpIn = entry;
                    _warpOut = hop.To;
                    _warpAt = Time.time;
                    _fall = Mathf.Max(0, _st.Head / _L.W - hop.To / _L.W);
                    Play(Sfx.Warp);
                }
            }
            //  🔴 미끄러지는 동안에도 **조작을 막는다** (09-05 사장님: "아무 조작이 안 되는 느낌").
            //     낙하와 같은 장치를 쓴다 — 끝나기 전에는 _landed 가 false 다.
            _slid = Mathf.Max(1, _st.Slid);
            _landed = _fall == 0 && _slid <= 1;

            // 떨어지기 직전 자리 = 최종 자리에서 낙하한 만큼 도로 올린 것
            _mid.Clear();
            //  🔴 판 밖 칸은 안 만든다 — 음수가 들어오면 화면 밖 좌표가 나온다
            for (int i = 0; i < _st.Length; i++)
                _mid.Add(CellPos(Mathf.Max(0, _st.Body[i] - _fall * _L.W)));

            // 🔴 이번 걸음의 '출발선'을 지금 그려지는 자리로 잡는다.
            //    (걸음이 끝나기 전에 또 누르면 튀지 않게)
            _from.Clear();
            _from.AddRange(_segPos);
            //  🔴 상자도 '출발선'을 지금 그려지는 자리로 잡는다 — 걸음이 끝나기 전에
            //     또 누르면 상자가 튄다 (슬라임과 같은 이유다)
            _boxFrom.Clear();
            _boxFrom.AddRange(_boxDrawn);
            _stepT = 0f;
            //  🔴 슬라임 둘 — 조종이 넘어갔으면 **딱 붙인다.** 그리는 몸이 딴 슬라임으로 바뀌었으니
            //     옛 자리에서 미끄러뜨리면 한 슬라임이 판을 가로질러 날아간다.
            if (_st.Swapped)
            {
                SnapToState();
                BeginSwapFx();
            }
            SyncViews();
        }

        void SnapToState()
        {
            while (_segPos.Count > _st.Length) _segPos.RemoveAt(_segPos.Count - 1);
            while (_segPos.Count < _st.Length) _segPos.Add(CellPos(_st.Head));
            for (int i = 0; i < _st.Length; i++) _segPos[i] = CellPos(_st.Body[i]);
            _from.Clear(); _from.AddRange(_segPos);
            _mid.Clear(); _mid.AddRange(_segPos);
            _stepT = 999f;
            _fall = 0; _slid = 1; _land = 0f; _landed = true;
            _twinSnap = true;
        }

        void Undo()
        {
            if (_undo.Count == 0) return;
            if (_run != null) _run.undo++;
            _nudgeShow = -9f;
            _steps = Mathf.Max(0, _steps - 1);   // 되돌리면 걸음도 되돌린다
            bool changedTwin = _st.Swapped;
            _freeHeadAt = _swapFxAt = -9f;
            if (((_st.Dm ^ _undo.Peek().Dm) & _L.AllDoors) != 0)
            {
                ClearSuck();
                ClearLinkSparks();
            }
            _st = _undo.Pop();
            _won = false;
            while (_segPos.Count > _st.Length) _segPos.RemoveAt(_segPos.Count - 1);
            while (_segPos.Count < _st.Length) _segPos.Add(_segPos[_segPos.Count - 1]);
            //  (10-18 손맛) 되돌리기도 **짧게 미끄러져** 돌아간다 — 딱 붙이면 순간이동처럼 보였다.
            //     지금 그려진 자리에서 출발한다. 칸은 이미 되돌려져 있으니 입력은 안 막는다
            //  상자도 딱 붙인다 — 되돌리기는 연출 없이 즉시다
            _boxDrawn.Clear(); _boxFrom.Clear(); _boxSq.Clear();
            _warpIn = _warpOut = -1; _warpAt = -9f;   //  건너뛰기 표시도 지운다
            _from.Clear(); _from.AddRange(_segPos);
            _mid.Clear();
            for (int i = 0; i < _st.Length; i++) _mid.Add(CellPos(_st.Body[i]));
            _stepT = 0f;
            _bumpAt = -9f;
            _pop = 0f;
            _fall = 0; _slid = 1; _land = 0f; _landed = true;
            _twinSnap = true;
            if (changedTwin) SnapToState();
            Play(Sfx.Undo);
            SyncViews();
        }

        /// 화면 점(아래가 0)이 단추 자리인가 — 아래쪽 좌우 단추 띠 · 위쪽 단추 띠
        bool OnButtonZone(Vector2 p)
        {
            float w = Screen.width, h = Screen.height;
            if (h - p.y < h * 0.14f) return true;                       // 위쪽 띠 (← ? 소리 · 이름표)
            if (!Touchy || _replay) return false;
            float pw = (_L != null && Def != null && Def.tutorial && !Tall(w, h)) ? w * (1f - GuideW) : w;
            PadBands(pw, h, out float bl, out float br);
            float b = Mathf.Clamp(Mathf.Min(pw, h) * 0.105f, 44f, 96f * Mathf.Clamp(h / 720f, 1.0f, 2.2f));
            bool low = p.y < b * 3.6f;                                   // 단추 셋 높이 + 여백
            return low && (p.x < bl || (p.x > pw - br && p.x < pw));
        }

        /// 손가락을 그은 방향. 화면 짧은 쪽의 6%를 넘겨야 한 걸음으로 친다.
        bool Swipe(out SnakeEngine.Dir dir)
        {
            dir = SnakeEngine.Dir.Up;
            if (Input.touchCount == 0) { _swiping = false; return false; }
            var tch = Input.GetTouch(0);
            //  (10-20 루프 55) 단추 위에서 시작한 손가락은 밀기로 안 친다 — ← 단추를 누르다 엄지가 조금 미끄러지면
            //     단추 한 걸음 + 밀기 한 걸음, 두 걸음이 갔다. 방향 · 되돌리기 단추 띠(PadBands)와 위쪽 단추 띠
            if (tch.phase == TouchPhase.Began)
            {
                _swipeFrom = tch.position;
                _swiping = !OnButtonZone(tch.position);
                return false;
            }
            if (!_swiping || (tch.phase != TouchPhase.Ended && tch.phase != TouchPhase.Moved)) return false;

            var d = (Vector2)tch.position - _swipeFrom;
            float need = Mathf.Min(Screen.width, Screen.height) * 0.06f;
            if (d.magnitude < need) return false;

            _swipeFrom = tch.position;                 // 이어서 그으면 계속 간다
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y))
                dir = d.x > 0 ? SnakeEngine.Dir.Right : SnakeEngine.Dir.Left;
            else
                dir = d.y > 0 ? SnakeEngine.Dir.Up : SnakeEngine.Dir.Down;   // 화면 y는 위가 +
            return true;
        }

        /// 🔴 상자를 **무겁게** 옮긴다. 슬라임의 Ease(감속)를 쓰면 안 된다 —
        /// 그건 가벼운 것의 곡선이다. 상자는 천천히 떠서 천천히 선다(smoothstep).
        /// 떨어질 때만 점점 빨라진다 — 무거운 건 더 그래야 한다.
        void AnimateBoxes()
        {
            int n = _st == null ? 0 : _st.Bx.Count;
            while (_boxDrawn.Count < n) _boxDrawn.Add(CellPos(_st.Bx[_boxDrawn.Count]));
            while (_boxDrawn.Count > n) _boxDrawn.RemoveAt(_boxDrawn.Count - 1);
            while (_boxFrom.Count < n) _boxFrom.Add(_boxDrawn[_boxFrom.Count]);
            while (_boxFrom.Count > n) _boxFrom.RemoveAt(_boxFrom.Count - 1);
            while (_boxSq.Count < n) _boxSq.Add(0f);
            while (_boxSq.Count > n) _boxSq.RemoveAt(_boxSq.Count - 1);

            for (int i = 0; i < n; i++)
            {
                Vector2 end = CellPos(_st.Bx[i]);
                Vector2 from = _boxFrom[i];
                Vector2 d = end - from;
                if (d.sqrMagnitude < 1e-6f) { _boxDrawn[i] = end; _boxSq[i] = 0f; continue; }

                float raw = (_stepT - BoxLag) / BoxSpan;
                float tt = Mathf.Clamp01(raw);
                bool falling = Mathf.Abs(d.y) > Mathf.Abs(d.x);
                //  낙하는 가속(t²), 밀림은 **버티다 밀려 서서히 선다**(smoothstep)
                float u = falling ? tt * tt : tt * tt * (3f - 2f * tt);
                Vector2 p = Vector2.Lerp(from, end, u);

                if (!falling)
                {
                    //  🔴 다 가고 나서 한 번 떤다 — 무거운 게 놓이는 느낌은 여기서 난다
                    float over = raw - 1f;
                    if (over > 0f)
                        p.x += Mathf.Sin(over * 30f) * BoxShake * Mathf.Exp(-over * 8f) * Mathf.Sign(d.x);
                    //  미는 동안만 옆으로 퍼진다 (가운데서 제일 크고 양끝은 0)
                    _boxSq[i] = BoxSquash * Mathf.Sin(tt * Mathf.PI);
                }
                else _boxSq[i] = 0f;

                _boxDrawn[i] = p;
            }
        }
    }
}
