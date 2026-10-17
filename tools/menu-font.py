# 메뉴 글꼴 (Jua) 을 메뉴에 쓰는 글자만 남겨 자른다 (2026-10-18, 로비 메뉴 시안 A)
#  🔴 메뉴 단추(BtnText) · 설정 제목에 **새 글자**를 쓰면 여기 LABELS 에 넣고 다시 돌린다 — 없으면 그 글자가 빈칸으로 나온다
#  원본: https://github.com/google/fonts/raw/main/ofl/jua/Jua-Regular.ttf (OFL, 예약 이름 없음)
#  쓰기: python tools/menu-font.py <Jua-Regular.ttf>
import sys, os
from fontTools.ttLib import TTFont
from fontTools import subset
LABELS = ["새로 하기", "이어하기", "설정", "나가기", "소리 켜기", "음소거", "조작 안내 다시 보기",
          "진행 지우기", "정말 지웁니다", "그만두기", "돌아가기", "지우고 새로 하기"]
chars = set("".join(LABELS)) | set(chr(c) for c in range(0x20, 0x7f))
f = TTFont(sys.argv[1])
o = subset.Options(); o.name_IDs = ['*']; o.layout_features = ['*']
s = subset.Subsetter(o); s.populate(unicodes={ord(c) for c in chars}); s.subset(f)
out = os.path.join(os.path.dirname(__file__), '..', 'game', 'Assets', 'Resources', 'Fonts', 'menu.ttf')
f.save(out); print(out, os.path.getsize(out))
