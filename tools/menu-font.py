# 메뉴 글꼴 (Jua) 을 이 게임 글자만 남겨 자른다 (2026-10-18, 로비 메뉴 시안 A)
#  🔴 (10-18 두 번째) 단추 · 위 띠 · 친구 수까지 쓰게 되어 **kr.ttf 에 있는 글자 전부**(주아에 있는 것만)를 넣는다.
#     주아에 없는 글자(← · ① 같은 기호)가 든 글은 게임이 알아서 kr 글꼴로 그린다 (MenuFontHas).
#     kr.ttf 에 글자를 더하면 이것도 다시 돌린다.
#  원본: https://github.com/google/fonts/raw/main/ofl/jua/Jua-Regular.ttf (OFL, 예약 이름 없음)
#  쓰기: python tools/menu-font.py <Jua-Regular.ttf>
import sys, os
from fontTools.ttLib import TTFont
from fontTools import subset
LABELS = ["새로 하기", "이어하기", "설정", "나가기", "소리 켜기", "음소거", "조작 안내 다시 보기",
          "진행 지우기", "정말 지웁니다", "그만두기", "돌아가기", "지우고 새로 하기"]
kr = TTFont(os.path.join(os.path.dirname(__file__), '..', 'game', 'Assets', 'Resources', 'Fonts', 'kr.ttf'))
chars = set("".join(LABELS)) | set(chr(c) for c in range(0x20, 0x7f)) | set(chr(c) for c in kr.getBestCmap())
f = TTFont(sys.argv[1])
o = subset.Options(); o.name_IDs = ['*']; o.layout_features = ['*']
s = subset.Subsetter(o); s.populate(unicodes={ord(c) for c in chars}); s.subset(f)
#  🔴 이름을 바꾼다 — 유니티 에디터는 글꼴을 **이름으로** 기억해서, 같은 "Jua" 로 글자를 바꿔 넣으면
#     옛 글자 모양을 그대로 찍었다 (10-18: ★ 자리에 옛 파일 95번 글자 「거」). 이름이 다르면 새 글꼴로 읽는다.
#     (kr.ttf 도 OFL 예약 이름 때문에 SlimeEscape Sans 로 바꿨다 — Fonts/README.md)
NAME = "SlimeEscape Menu"
for rec in f['name'].names:
    if rec.nameID in (1, 4, 16): rec.string = NAME
    elif rec.nameID == 6: rec.string = NAME.replace(' ', '') + "-Regular"
    elif rec.nameID == 3: rec.string = NAME + " 2026-10-18"
out = os.path.join(os.path.dirname(__file__), '..', 'game', 'Assets', 'Resources', 'Fonts', 'menufont.ttf')
f.save(out); print(out, os.path.getsize(out))
