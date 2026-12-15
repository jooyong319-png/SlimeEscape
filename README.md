# SlimeEscape

몸이 길어지는 슬라임으로 유적의 홈을 채우고, 친구들을 구하며 지상까지 오르는 격자 퍼즐입니다. Unity 6000.3.22f1 · WebGL · 2026-12-15

**본편 96판과 도전 24판**으로 구성되어 있습니다. 본편은 튜토리얼 1-0에서 시작해 1-95에서 지상에 도착합니다. [추가한 22판과 플레이 기록](wiki/expansion.md)에서 변경된 번호와 저장 호환성을 확인할 수 있습니다.

## 바로 실행

Windows에서는 **[play.cmd](play.cmd)** 를 더블클릭합니다. Python 3.8 이상과 로컬 빌드가 필요합니다. [게임 열기](http://127.0.0.1:8777/)로 다시 접속할 수 있습니다. 실행 창에서 Ctrl+C를 누르면 로컬 서버가 종료됩니다.

- **새로 하기**는 튜토리얼로 시작합니다. 진행 중에는 기록을 지울지 한 번 더 묻습니다.
- **판 고르기**에서 본편과 도전을 오갑니다. 도전은 처음부터 열려 있습니다. 본편의 마지막 굴에서 탈출하면 엔딩과 기록이 나옵니다.
- 방향키 또는 WASD로 이동합니다. Z로 되돌리고 R로 다시 시작합니다. 휴대폰에서는 화면을 밀거나 방향 버튼을 누릅니다.
- **?** 를 누르면 그 판과 관련된 시범을 볼 수 있습니다. 좌우로 넘기고 Esc로 닫습니다. 두 슬라임이 있는 판은 Q / Tab 또는 교체 칸을 씁니다.
- **이어하기**는 본편에서 처음으로 남은 판을 엽니다. 브라우저와 주소가 같아야 진행을 이어갈 수 있습니다. 이전 98판의 기록을 이어받습니다. 이전에 본편을 끝냈다면 1-24부터 추가 판을 진행하고 마지막에 1-95에서 탈출할 수 있습니다.

## 개발 환경

`game/` 을 Unity 6000.3.22f1로 엽니다. WebGL Build Support, Node 18 이상, Python 3.8 이상이 필요합니다. 기본 씬은 `Assets/Scenes/Main.unity`입니다. 씬이 없는 경우에만 `SlimeEscape › 씬 다시 만들기`를 실행합니다.

```powershell
node tools/verify.js --quick  # 구성, 중복, 일반 풀이와 친구 구출 풀이 재생
node --max-old-space-size=6100 tools/verify.js  # 전 판 최단 경로 재탐색
node tools/twin-test.js
python tools/braces.py
```

[120판 구성](wiki/expansion.md) · [이전 굴별 플레이 기록](wiki/playthrough.md) · [마감 기록과 플레이테스트 제안](wiki/release.md) · [굴 구성](wiki/stage-plan.md) · [판 선정 근거](wiki/curation.md)

## 🔴 판단이 갈리면

**`docs/project-brief.md` 로 결정한다.** 맥락은 `wiki/` —
처음이면 `wiki/index.md` (지금 상태 한눈에) → `wiki/SCHEMA.md` → `wiki/todo.md` 순.
`wiki/todo.md` 맨 아래에 **이미 밟은 덫 45개**가 있다. 손대기 전에 훑어볼 것.

## 규칙 (전부)

1. 머리를 **상하좌우 한 칸**. 몸이 따라온다
2. 🔴 **중력 있음.** 몸이 통째로 떨어진다 — **위로 k칸 오르려면 길이가 k+1 이상**
3. 조각을 먹으면 **길이 +1**. 낙하 중 먹은 조각은 다음 걸음에 반영된다
4. 벽·자기 몸에 부딪히는 걸음은 **막힌다**. 죽지 않는다 — 못 갈 뿐
5. **표시된 홈을 몸으로 정확히 채우면** 열린다. 몸을 남기고 머리만 나와 다음 홈으로 간다
6. **심(心)** `*` `%` `@` — 머리가 마지막에 있어야 할 칸
7. 되돌리기 무제한 (`Z`) · 처음부터 (`R`)
8. 🔴 **홈을 다 채우면 그 자리에서 판이 끝난다** — 친구는 **그 전에** 구해야 한다

## 판 기호

```
#  벽              .  빈칸            S  시작
+  조각            o  수정 속 친구 (몸 안 늘어남)
=  홈1  *  홈1의 심        -  홈2  %  홈2의 심        ~  홈3  @  홈3의 심
1 2 3  문벽 (같은 번호 홈을 채우면 사라진다)
B  미는 상자       P Q / p q  포탈 짝
I  얼음 (밟는 바닥 — 좌우로 미끄러진다)
X  금 간 바닥 (딛고 서지만 지나가면 무너진다)
!  스위치          4  처음에 닫힌 벽    5  처음에 열린 벽
Z  두 번째 슬라임   &  교체 칸 (이 칸이 없는 두 슬라임 판은 Q / Tab으로 교체)
```

## 설계 원칙 ↔ 코드 위치

| 원칙 | 어디에 강제돼 있나 |
|---|---|
| 🔴 규칙은 **두 벌**이고 늘 같아야 한다 | `Scripts/SnakeEngine.cs` ↔ `tools/engine.js` |
| 길이가 안 맞는 판은 못 만든다 | `SnakeEngine.Parse` 가 예외를 던진다 |
| 씬에 손으로 배치한 것 없음 | `Editor/ProjectBootstrap.cs` 가 코드로 만든다 |
| 🔴 연출이 칸을 안 속인다 | `SnakeController.Animate` — 끌림은 **시간차**로만 |

## 판 자료

- `game/Assets/Resources/levels.json`이 배포본입니다. 판마다 후보 이름 `sourceId`, 일반 풀이 `sol`, 친구 구출 풀이 `starSol`을 담습니다.
- `tools/levels-pool.json`은 판을 선별하기 전 원본입니다. 기존 생성 도구 중에는 `levels.json`을 직접 덮어쓰는 것이 있습니다. 새 후보를 만들 때는 별도 사본에서 작업하세요.
- 번호가 같은 판이라도 내용이 달라질 수 있습니다. 저장 키를 바꿀 기준과 검사는 [마감 기록](wiki/release.md)을 참고하세요.

## Unity 배치 검사와 빌드

Unity에서 같은 프로젝트를 열어 두지 않은 상태로, 저장소 루트의 PowerShell에서 실행합니다. 각 단계가 끝나고 종료 코드가 0인지 확인합니다.

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Unity.exe"
$common = @('-batchmode','-nographics','-buildTarget','WebGL','-projectPath',"$PWD\game")
& $unity @common -executeMethod SlimeEscape.SnakeController.TestCampaign -logFile "$PWD\tools\unity-flow.log" | Out-Null
& $unity @common -quit -executeMethod SlimeEscape.EditorTools.BuildWeb.Run -logFile "$PWD\tools\unity-web.log" | Out-Null
python tools/zipweb.py
```

브라우저에서 전 판을 재생하려면 위 빌드 명령의 `BuildWeb.Run`을 `BuildWeb.Review`로 바꿉니다. 검사 전용 결과물은 `build/qa/walk`에 생깁니다. `python -m http.server 8781 --bind 127.0.0.1 --directory build/qa/walk`로 띄우고 새 브라우저 프로필에서 엽니다. Enter로 처음부터 시작하고 콘솔에 `[Board]`가 나올 때마다 J를 누르면 그 판의 구출 풀이를 재생합니다. 엔딩 기록에서 Enter, C, Enter로 도전에 들어갑니다. 마지막 `[ReviewDone]`을 확인합니다. 일반 빌드에는 이 재생 기능이 없습니다.

진행 검사는 Play 모드에서 한 판씩 실행되므로 `-quit`을 붙이지 않습니다. WebGL 빌드는 먼저 `ConformanceCheck.Check()`로 일반 풀이와 친구 구출 풀이를 모두 확인합니다. 빌드 결과물은 Git에 포함되지 않습니다.

## 웹 빌드 확인

```bash
python tools/play.py --no-browser       # http://127.0.0.1:8777
```

📛 **`index.html` 을 파일로 바로 열면 안 뜬다** — 브라우저가 `.wasm` 읽기를 막는다.
📛 **zip 을 PowerShell `Compress-Archive` 로 묶으면 안 된다** — 경로에 역슬래시가 들어가
itch.io 에서 하위 폴더가 통째로 404 난다. 반드시 `python tools/zipweb.py`.
(`wiki/todo.md` 덫 43 · `docs/distribution.md`)

## ⚠️ 손대기 전에 알아야 할 것

- 🔴 **규칙은 두 벌이다.** 한쪽만 고치면 적합성 검사가 깨진다. **양쪽을 같이 고칠 것**
- **판당 조각은 26개까지** — 비트마스크 한계. 양쪽 엔진 공통
- 🔴 **판 자료를 일괄로 고치기 전에 사본을 뜬다.** 전에 판 일곱 개를 날렸다
- 🔴 **어렵다/쉽다는 도구가 못 잰다.** 여덟 번 틀렸다 — 사장님이 해보고 판단하신다.
  도구는 객관적인 것만 거른다 (풀린다 · 최단해 하나 · 기믹이 실제로 발동 · 안 겹침)
- HUD는 `OnGUI` 기반입니다. PC 가로, 모바일 가로·세로 화면과 글꼴을 WebGL에서 확인하세요.
