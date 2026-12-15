# -*- coding: utf-8 -*-
"""웹 빌드를 itch.io 에 올릴 zip 으로 묶는다.

🔴 **PowerShell 의 Compress-Archive 를 쓰면 안 된다** (2026-09-08).
   윈도우 PowerShell 5.1 은 zip 안의 경로를 `Build\\web.data` 처럼 **역슬래시**로 적는다.
   ZIP 규격은 `/` 라서, 받는 쪽(itch.io)은 그걸 폴더가 아니라 **파일 이름 한 덩어리**로 읽는다.
   그러면 index.html 은 열리는데 `Build/web.wasm` 은 404 가 나고,
   화면엔 스타일도 캔버스도 없는 **회색 바탕에 글씨 하나**만 남는다.
   ⚠️ 로컬 서버(폴더 그대로)에서는 멀쩡히 돌아서 **빌드 문제로 착각하기 딱 좋다.**

   python tools/zipweb.py
"""
from pathlib import Path
import zipfile

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / 'build' / 'web'
OUT = SRC.parent / 'SlimeEscape-web.zip'
FONTS = ROOT / 'game' / 'Assets' / 'Resources' / 'Fonts'
REQUIRED = {'index.html', 'TemplateData/icon.png', 'Build/web.loader.js',
            'Build/web.framework.js', 'Build/web.data', 'Build/web.wasm'}

files = {p.relative_to(SRC).as_posix(): p for p in SRC.rglob('*') if p.is_file()}
missing = REQUIRED - files.keys()
if missing:
    raise SystemExit(f"웹 빌드에 빠진 파일이 있습니다. {sorted(missing)}")

for name in ('OFL.txt', 'OFL-Jua.txt'):
    files['Licenses/' + name] = FONTS / name

# 직전 배포본은 새 파일을 검증한 뒤에만 교체한다.
temp = OUT.with_suffix('.zip.tmp')
try:
    with zipfile.ZipFile(temp, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
        for name, src in sorted(files.items()):
            archive.write(src, name)
    with zipfile.ZipFile(temp) as archive:
        if set(archive.namelist()) != files.keys() or any('\\' in n for n in archive.namelist()):
            raise SystemExit("ZIP 경로를 확인하세요.")
        bad = archive.testzip()
        if bad is not None:
            raise SystemExit(f"압축 파일 손상 {bad}")
    temp.replace(OUT)
finally:
    temp.unlink(missing_ok=True)

print(f"파일 {len(files)}개 · {OUT.stat().st_size / (1024 ** 2):.1f} MB → {OUT}")
print('index.html · 웹 빌드 · 글꼴 라이선스 · 경로와 무결성 확인 완료')
