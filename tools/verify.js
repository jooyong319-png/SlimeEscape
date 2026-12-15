// 판 자료를 **엔진으로 되짚어** 검사한다 (2026-09-05).
//
// 유니티 ConformanceCheck 는 에디터를 켜야 한다. 그 전에 여기서 걸러낸다.
//   node tools/verify.js
'use strict';
const fs = require('fs');
const path = require('path');
const E = require('./engine.js').SlimeEngine;
const LP = path.join(__dirname, '../game/Assets/Resources/levels.json');
const SYM = Object.fromEntries(E.DIRS.map(([, , c], i) => [c, i]));
const quick = process.argv.includes('--quick');

const d = JSON.parse(fs.readFileSync(LP, 'utf8'));
let bad = 0, warn = 0;
const say = (id, msg) => { bad++; console.log('🔴 ' + id + ' — ' + msg); };
const hmm = (id, msg) => { warn++; console.log('⚠️ ' + id + ' — ' + msg); };

const counts = [7, 6, 7, 6, 6, 8, 6, 10, 7, 10, 9, 10, 4, 24];
// rev10의 각 판은 한 번씩, 같은 순서로 옮겨야 한다.
const previous = d.levels.filter(l => l.previousId);
if (previous.length !== 98 || previous.some((l, i) =>
  l.previousId !== (i < 86 ? '1-' + i : 'C-' + (i - 85)) || (l.chapter === 14) !== (i >= 86)))
  say('기록', '이전 판 번호와 대응 확인');
const shapes = new Set();
const origins = new Set();
const chapters = counts.flatMap((count, i) => Array(count).fill(i + 1));
const main = chapters.indexOf(14);
if (d.levels.length !== chapters.length || !d.gravity) say('본편', '구성 또는 중력 확인');
for (const [i, l] of d.levels.entries()) {
  const expected = i < main ? '1-' + i : 'C-' + (i - main + 1);
  if (l.id !== expected || l.chapter !== chapters[i] || !!l.tutorial !== (i === 0) || l.demo)
    say(l.id, '판 번호, 굴 또는 튜토리얼이 맞지 않는다');
  if (!l.sourceId || origins.has(l.sourceId)) say(l.id, '후보 이름 누락 또는 중복');
  origins.add(l.sourceId);
  const g = l.grid.join('');
  if (g.split('o').length !== 2 || g.includes(':')) say(l.id, '친구 수 또는 무중력 칸 확인');
  const shape = l.grid.map(r => r.replace(/[^%=*@~-]/g, '.')).join('|');
  if (shapes.has(shape)) say(l.id, '겹치는 홈 배치');
  shapes.add(shape);
  const def = { grid: l.grid, gravity: true, clear: l.clear || 'all', id: l.id };

  // 판이 네모난가
  const w = l.grid[0].length;
  if (l.grid.some(r => r.length !== w)) { say(l.id, '줄 길이가 들쭉날쭉'); continue; }

  //  🔴 **조각 개수 규칙** — 홈이 셋이면 (칸수-1)×셋 만큼 조각이 있어야 한다.
  //     어기면 유니티가 판을 아예 못 읽고 ArgumentException 을 던진다.
  //     09-05 에 구경용 판이 이걸 어겨서 게임이 멈췄다 — 사장님 화면에서 봤다.
  //     솔버까지 안 가고 **여기서** 걸러야 한다.
  {
    const sizes = [['=', '*'], ['-', '%'], ['~', '@']]
      .map(p => l.grid.join('').split('').filter(c => p.includes(c)).length)
      .filter(n => n > 0);
    const need = (l.clear || 'all') === 'all'
      ? sizes.reduce((s, n) => s + n - 1, 0)
      : (sizes[0] || 1) - 1;
    const have = l.grid.join('').split('+').length - 1;
    if (have < need) { say(l.id, '조각이 모자란다 — ' + need + '개가 필요한데 ' + have + '개다'); continue; }
  }

  //  🔴 구경용 판은 **안 깨져도 된다.** 읽히기만 하면 된다 (09-05 사장님).
  if (l.demo) { try { E.parse(def); } catch (e) { say(l.id, '판을 못 읽는다: ' + e.message); } continue; }

  // 마지막 홈을 채우면 즉시 끝이다. 입력을 건너뛰거나 승리 후에 친구를 주울 수 없다.
  try {
    const L = E.parse(def);
    if (L.doors.some(door => door.core < 0)) say(l.id, '심이 없는 홈');
    for (const rescue of [false, true]) {
      const path = rescue ? l.starSol : l.sol;
      if (!path || path.length !== (rescue ? l.bestStar : l.best)) throw Error('수순 길이 오류');
      let state = E.startState(L);
      if (state.sc || state.fm || state.bx.some(c => '+o'.includes(g[c]))) throw Error('시작 위치를 확인하세요');
      let slides = 0, presses = 0, swaps = 0, pushes = 0, warps = 0;
      const offsets = [-w, w, -1, 1];
      for (const ch of path) {
        if (E.isWin(L, state) || SYM[ch] === undefined) throw Error('잘못된 입력 ' + ch);
        const prev = state;
        state = E.step(L, state, SYM[ch]);
        if (!state) throw Error('수순이 막힌다');
        const portal = L.portal.get(prev.body[0] + offsets[SYM[ch]]);
        if (portal && (prev.dm & (1 << portal[1]))) warps++;
        if (state._n > 1) slides++;
        if ((state.dm ^ prev.dm) & 8) presses++;
        if (state._sw2) swaps++;
        if (state.bx.join() !== prev.bx.join()) pushes++;
      }
      // 일반 풀이와 구출 풀이에서 이 판의 중심 동작이 실제로 일어나야 한다.
      if (l.previousId === '1-7' && !pushes) throw Error('상자를 밀지 않는다');
      if (['1-19', '1-61', 'C-12'].includes(l.previousId) && !slides) throw Error('얼음에서 미끄러지지 않는다');
      if (['1-52', '1-61'].includes(l.previousId) && presses < 2) throw Error('두 번째 전환이 없다');
      if (['C-11', 'C-12'].includes(l.previousId) && (presses < 3 || swaps < 4)) throw Error('교대와 스위치 순서 확인');
      if (!l.previousId) {
        for (const [tile, used] of [['B', pushes], ['I', slides], ['X', state.cm], ['!', presses], ['Z', swaps], ['P', warps]])
          if (g.includes(tile) && !used) throw Error(tile + ' 장치가 풀이에 쓰이지 않는다');
        if (l.sourceId === 'fork-first' && l.sol[0] === l.starSol[0]) throw Error('첫 수가 같다');
        if (l.sourceId === 'portal-return' && rescue && warps < 2) throw Error('포탈을 되짚지 않는다');
        if (l.sourceId === 'twin-encore' && (presses < 4 || swaps < 6)) throw Error('마지막 교대 순서 확인');
      }
      if (!E.isWin(L, state, rescue)) throw Error(rescue ? '구출 수순 오류' : '클리어 실패');
    }
    if (l.cut < l.bestStar || l.bestStar < l.best) say(l.id, '커트 또는 구출 걸음 오류');
    if (!l.tutorial && l.bestStar === l.best) say(l.id, '구출을 위한 우회가 없다');
  } catch (e) { say(l.id, e.message); continue; }
  if (quick) continue;

  // 최단이 맞는가 · 유일한가
  const a = E.solve(def);
  if (!a.ok) { say(l.id, '풀리지 않는다'); continue; }
  if (a.moves !== l.best) say(l.id, 'best 가 ' + l.best + ' 인데 실제 최단은 ' + a.moves);
  if (a.shortest !== 1) hmm(l.id, '최단해가 여럿이다 (' + a.shortest + ')');

  // 별을 먹는 최단 · 3별 커트라인
  const hasStar = l.grid.some(r => r.includes('o'));
  if (!hasStar) { hmm(l.id, '별이 없다'); continue; }
  const s = E.solve(def, { needStar: true });
  if (!s.ok) { say(l.id, '별을 먹고는 못 깬다'); continue; }
  if (s.moves !== l.bestStar) say(l.id, 'bestStar 가 ' + l.bestStar + ' 인데 실제는 ' + s.moves);
  //  🔴 3별은 **별을 먹고** 커트라인 안에 들어야 한다. 09-04 에 이걸 best 로 잡았다가
  //     47판 중 34판이 3별 불가능해졌다.
  if (l.cut < s.moves) say(l.id, '3별 불가능 — 커트 ' + l.cut + ' < 별최단 ' + s.moves);
}
console.log((quick ? '수순 재생' : '수순 재생 + 최단 탐색') + '\n판 ' + d.levels.length + '개 · 🔴 ' + bad + '건 · ⚠️ ' + warn + '건');
process.exit(bad ? 1 : 0);
