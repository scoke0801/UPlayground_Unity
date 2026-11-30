"""RiverBasin4km 퍼즐 제안 위치 지도 생성. 같은 도형 목록으로 SVG와 검수용 PNG를 만든다."""
import base64, csv, io, json, sys
from pathlib import Path
from xml.sax.saxutils import escape
from PIL import Image, ImageDraw, ImageFont

root, preview = Path(sys.argv[1]), Path(sys.argv[2])
out = root / "docs/work-status/river-basin-puzzle-evidence"
out.mkdir(parents=True, exist_ok=True)
Image.MAX_IMAGE_PIXELS = None
minimap = Image.open(root / "Assets/10.Datas/Map/RiverBasin4km/Minimap.png").convert("RGB")
plan = json.loads((root / "Tools/RiverBasinWorld/Rebuild/terrain-plan-4km.json").read_text(encoding="utf-8"))
saved = {}
with open(root / "Tools/RiverBasinWorld/Rebuild/offroute-blockout-4km.csv", encoding="utf-8-sig") as f:
    for r in csv.DictReader(f):
        saved.setdefault(r["id"], []).append((float(r["x"]), float(r["z"])))
saved.pop("B5", None)  # 철거된 교량

CHANNEL = [(2100,1660),(2160,1600),(2200,1560),(2240,1520),(2260,1500),(2300,1500),(2340,1460),
           (2380,1420),(2420,1420),(2460,1380),(2480,1360)]
SIGHT = [(2320,970),(2300,2116)]
ZONES = [("A", 1536,2560,2304,2816, "A · 2순위"), ("B", 1792,3072,1280,1792, "B · 1순위"),
         ("C", 0,768,256,1280, "C · 후순위"), ("D", 3328,3840,256,768, "D · 후순위")]
VISIBLE = [(2320,970),(2170,1160),(2039,1250),(1740,1860)]
HIDDEN = [(1975,1295),(1908,1340),(1780,1436),(1654,1532),(1622,1620)]
M1 = (2100,1660)
P1 = [("P1-①",2010,1560),("P1-②",2090,1505),("P1-③",2170,1450)]
P2 = (2400,1420)
P3 = [("P3-a",1980,1720),("P3-b",2210,1700),("P3-c",2130,1770)]

CYAN, YELLOW, ORANGE, MAGENTA, RED, WHITE, DARK = "#38e1ff","#ffd83d","#ff8a1f","#ff4fd0","#ff3b3b","#ffffff","#111820"


class Canvas:
    def __init__(self, box, k, panel):
        self.x0, self.x1, self.z0, self.z1 = box
        self.k = k
        self.mw, self.mh = round((self.x1-self.x0)*k), round((self.z1-self.z0)*k)
        self.w, self.h = self.mw + panel, self.mh
        crop = minimap.crop((self.x0, 4096-self.z1, self.x1, 4096-self.z0)).resize((self.mw,self.mh), Image.LANCZOS)
        buf = io.BytesIO(); crop.save(buf, "JPEG", quality=86)
        data = base64.b64encode(buf.getvalue()).decode()
        self.svg = [f'<rect width="{self.w}" height="{self.h}" fill="{DARK}"/>',
                    f'<image width="{self.mw}" height="{self.mh}" href="data:image/jpeg;base64,{data}"/>',
                    f'<clipPath id="m"><rect width="{self.mw}" height="{self.mh}"/></clipPath>']
        self.png = Image.new("RGBA", (self.w,self.h), DARK)
        self.png.paste(crop, (0,0))

    def p(self, x, z):
        return ((x-self.x0)*self.k, (self.z1-z)*self.k)

    def _layer(self):
        layer = Image.new("RGBA", self.png.size, (0,0,0,0))
        return layer, ImageDraw.Draw(layer)

    def _merge(self, layer):
        self.png = Image.alpha_composite(self.png, layer)

    def line(self, pts, color, width, dash=None, alpha=1.0, world=True):
        q = [self.p(*a) for a in pts] if world else pts
        d = f' stroke-dasharray="{dash[0]} {dash[1]}"' if dash else ""
        clip = ' clip-path="url(#m)"' if world else ""
        self.svg.append(f'<polyline points="{" ".join(f"{x:.1f},{y:.1f}" for x,y in q)}" fill="none" stroke="{color}" stroke-width="{width}" stroke-opacity="{alpha}" stroke-linecap="round" stroke-linejoin="round"{d}{clip}/>')
        layer, dr = self._layer()
        rgba = Image.new("RGB",(1,1),color).getpixel((0,0)) + (int(alpha*255),)
        for (ax,ay),(bx,by) in zip(q,q[1:]):
            length = ((bx-ax)**2+(by-ay)**2)**.5
            if not dash:
                dr.line((ax,ay,bx,by), fill=rgba, width=max(1,round(width))); continue
            t = 0
            while length and t < length:
                e = min(length, t+dash[0])
                dr.line((ax+(bx-ax)*t/length, ay+(by-ay)*t/length, ax+(bx-ax)*e/length, ay+(by-ay)*e/length), fill=rgba, width=max(1,round(width)))
                t += sum(dash)
        self._merge(layer)

    def rect(self, x0,x1,z0,z1, color, fill_alpha, width):
        (a,b),(c,d) = self.p(x0,z1), self.p(x1,z0)
        self.svg.append(f'<rect x="{a:.1f}" y="{b:.1f}" width="{c-a:.1f}" height="{d-b:.1f}" fill="{color}" fill-opacity="{fill_alpha}" stroke="{color}" stroke-width="{width}"/>')
        layer, dr = self._layer()
        rgb = Image.new("RGB",(1,1),color).getpixel((0,0))
        dr.rectangle((a,b,c,d), fill=rgb+(int(fill_alpha*255),), outline=rgb+(255,), width=round(width))
        self._merge(layer)

    def circle(self, x,y, r, color, stroke=DARK):
        self.svg.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{r}" fill="{color}" stroke="{stroke}" stroke-width="2"/>')
        layer, dr = self._layer()
        dr.ellipse((x-r,y-r,x+r,y+r), fill=color, outline=stroke, width=2); self._merge(layer)

    def text(self, x,y, s, size=14, color=WHITE, anchor="start", bold=False):
        weight = ' font-weight="700"' if bold else ""
        self.svg.append(f'<text x="{x:.1f}" y="{y:.1f}" font-size="{size}" fill="{color}" text-anchor="{anchor}"{weight} stroke="{DARK}" stroke-width="3.5" stroke-linejoin="round" paint-order="stroke">{escape(s)}</text>')
        font = ImageFont.truetype("C:/Windows/Fonts/" + ("malgunbd.ttf" if bold else "malgun.ttf"), size)
        layer, dr = self._layer()
        dr.text((x,y), s, font=font, fill=color, anchor={"start":"ls","middle":"ms","end":"rs"}[anchor], stroke_width=2, stroke_fill=DARK)
        self._merge(layer)

    def mark(self, x,z, color, r=8, label=None, dx=12, dy=5, size=14, anchor="start"):
        a,b = self.p(x,z); self.circle(a,b,r,color)
        if label: self.text(a+dx,b+dy,label,size,WHITE,anchor,True)

    def label(self, x,z, s, size=14, color=WHITE, anchor="middle", bold=False):
        a,b = self.p(x,z); self.text(a,b,s,size,color,anchor,bold)

    def legend(self, title, rows):
        x = self.mw + 20
        self.svg.append(f'<rect x="{self.mw}" width="{self.w-self.mw}" height="{self.h}" fill="{DARK}"/>')
        ImageDraw.Draw(self.png).rectangle((self.mw,0,self.w,self.h), fill=DARK)
        self.text(x, 34, title, 20, WHITE, bold=True)
        y = 70
        for kind, color, s in rows:
            if kind == "line": self.line([(x,y-5),(x+34,y-5)], color, 4, world=False)
            elif kind == "dash": self.line([(x,y-5),(x+34,y-5)], color, 4, dash=(8,6), world=False)
            elif kind == "dot": self.circle(x+17,y-5,7,color)
            elif kind == "cross": self.cross(x+17,y-5,color)
            if kind == "head": self.text(x, y+6, s, 15, YELLOW, bold=True); y += 34; continue
            self.text(x+(46 if kind != "note" else 0), y, s, 13)
            y += 25

    def cross(self, x,y,color):
        self.line([(x-6,y-6),(x+6,y+6)], color, 3, world=False)
        self.line([(x-6,y+6),(x+6,y-6)], color, 3, world=False)

    def north_and_scale(self, meters):
        x,y = 24, self.mh-30
        self.line([(x,y),(x+meters*self.k,y)], WHITE, 4, world=False)
        self.text(x, y-10, f"{meters} m", 14)
        self.text(self.mw-34, 34, "▲ N", 18, anchor="middle", bold=True)

    def save(self, name, title):
        body = "\n".join(self.svg)
        (out/f"{name}.svg").write_text(
            f'<svg xmlns="http://www.w3.org/2000/svg" width="{self.w}" height="{self.h}" viewBox="0 0 {self.w} {self.h}" font-family="Malgun Gothic, Noto Sans KR, sans-serif">\n<title>{escape(title)}</title>\n{body}\n</svg>\n', encoding="utf-8")
        self.png.convert("RGB").save(preview/f"{name}.png")


def roads(c, width):
    for route in plan["routes"]:
        c.line([(a[0],a[1]) for a in route["points"]], "#d9d9d9", width*.7, dash=(7,7), alpha=.85)
    for pts in saved.values():
        c.line(pts, DARK, width+3, alpha=.6); c.line(pts, "#fff1c4", width)


# ---------- 전체 지도 ----------
c = Canvas((0,4096,0,4096), 1600/4096, 430)
roads(c, 3)
for key, x0,x1,z0,z1,name in ZONES:
    color = YELLOW if key == "B" else (ORANGE if key == "A" else "#c9a6ff")
    c.rect(x0,x1,z0,z1, color, .26 if key == "B" else .12, 4 if key == "B" else 2.5)
    c.label(x0+260 if key == "A" else (x0+x1)/2, z0+110 if key == "A" else z1-110, name, 21 if key == "B" else 17, color, bold=True)
c.line(SIGHT, RED, 3, dash=(10,6))
for name,x,z,dx,dy,anchor in [("호수 마을",2320,970,12,20,"start"),("중앙 성채",2300,2116,12,-8,"start"),
        ("강가 마을",1310,2060,-12,5,"end"),("가을 숲 사당",1280,3256,-12,5,"end"),("채석 요새",3336,2130,12,22,"start"),
        ("사막 마을",3632,1512,-10,-10,"end"),("항구도시",2790,270,14,5,"start")]:
    c.mark(x,z, WHITE, 6, name, dx, dy, 15, anchor)
for b in plan["bridges"]:
    c.mark(b["x"],b["z"], "#9aa7b4", 4, b["id"] + (" (계획)" if b["id"] == "B2" else ""), -8, -7, 12, "end")
c.mark(*M1, MAGENTA, 8, "퍼즐 묶음", -12, -4, 14, "end")
for x,z,name,dx,dy,anchor in [(3210,2202,"① 채석장 갱도 접속부",8,-14,"start"),(2844,3418,"② 폭포 측벽 동굴",14,5,"start"),
                              (864,2256,"③ 연못가 막다른 끝",-12,-10,"end")]:
    c.mark(x,z, CYAN, 8, name, dx, dy, 14, anchor)
c.north_and_scale(500)
c.legend("빈 공간 퍼즐 제안 위치", [
    ("head",None,"후보 구역"),("dot",YELLOW,"B 중앙 남부 하천 평원 (1순위)"),("dot",ORANGE,"A 중앙 북부 평원 (2순위)"),
    ("dot","#c9a6ff","C 남서 평야 · D 동남 해안"),
    ("head",None,"표시"),("dot",MAGENTA,"첫 시험 퍼즐 묶음 (B)"),("dot",CYAN,"기존 설계에 남은 슬롯"),
    ("line","#fff1c4","블록아웃 중심선 (CSV)"),("dash","#d9d9d9","지형 계획선"),("dash",RED,"호수 마을→성채 조망선"),
    ("head",None,"주의"),("note",None,"좌표는 시작값이다."),("note",None,"CSV는 이후 보정 전의 선형일 수 있다."),
    ("note",None,"A~D는 256m 격자 조회로 고른 범위다."),("note",None,"①~③은 설계상 대략 위치다.")])
c.save("puzzle-map-overview", "RiverBasin4km 빈 공간 퍼즐 제안 위치")

# ---------- B 구역 상세 ----------
c = Canvas((1500,2750,940,2040), 1.3, 430)
roads(c, 5)
c.rect(1792,2750,1280,1792, YELLOW, .07, 2.5)
c.label(2735,1764,"후보 B 범위 (동쪽 일부 생략)",17,YELLOW,"end",True)
c.line(SIGHT, RED, 22, alpha=.22); c.line(SIGHT, RED, 2.5, dash=(10,6))
c.label(2322,1880,"성채 조망선 (비워 둠)",14,"#ffb3b3","start",True)
for v in VISIBLE:
    c.line([v,M1], "#7dff8a", 2, alpha=.8)
    c.mark(*v, "#7dff8a", 6)
for h in HIDDEN:
    c.cross(*c.p(*h), "#ff6b6b")
c.line(CHANNEL, DARK, 11, alpha=.55); c.line(CHANNEL, ORANGE, 6, dash=(14,8))
c.label(2275,1558,"내리막 탐색선 (Y 43→27)",14,ORANGE,"start",True)
for _,x,z in P1: c.line([(x,z),M1], MAGENTA, 1.5, dash=(4,6), alpha=.8)
c.line([P2,M1], MAGENTA, 1.5, dash=(4,6), alpha=.8)
for _,x,z in P3: c.line([(x,z),M1], MAGENTA, 1.5, dash=(4,6), alpha=.8)
for name,x,z in P1: c.mark(x,z, CYAN, 10, name, -14, 18, 15, "end")
c.mark(*P2, ORANGE, 12, "P2 수위 새김 돌무더기", 14, 28, 16)
for name,x,z in P3:
    left = name == "P3-a"
    c.mark(x,z, "#b6ff4a", 9, name, -13 if left else 13, -6, 15, "end" if left else "start")
c.mark(*M1, MAGENTA, 15, "M1 큰 기둥", 20, -4, 18)
for x,z,name,dx,dy,anchor in [(2320,970,"호수 마을",14,-4,"start"),(1740,1860,"B1 석교",-10,-14,"end"),
        (1622,1620,"B3 현수교",-12,-10,"end"),(2300,2020,"성채 방향 ↑",14,0,"start")]:
    c.label(x + dx/1.3, z - dy/1.3, name, 16, WHITE, anchor, True)
c.label(2760-20,1962,"R3 사막 연결로",13,"#fff1c4","end",True)
c.north_and_scale(200)
c.legend("후보 B · 옛 물길지기의 들", [
    ("head",None,"퍼즐 (순서)"),("dot",CYAN,"P1 세 물돌 ①상류 → ③하류"),("dot",ORANGE,"P2 옛 수위 새김을 가린 돌무더기"),
    ("dot","#b6ff4a","P3 기둥 새김이 맞는 자리 후보"),("dot",MAGENTA,"M1 큰 기둥 · 물에 안 잠길 표식 고르기"),
    ("note",None,"P1·P2·P3는 순서 없이 풀 수 있다."),
    ("head",None,"기둥 12m 가정 · 지형만 검사"),("line","#7dff8a","기둥이 보이는 지점"),("cross","#ff6b6b","지형에 가리는 지점"),
    ("note",None,"건물·수목은 검사에 넣지 않았다."),
    ("head",None,"지형·길"),("dash",ORANGE,"참고: 오르막 0인 20m 격자 탐색선"),("note",None,"(강과 나란해 정답 경로로 쓰지 않음)"),
    ("dash",RED,"호수 마을→성채 조망선"),("line","#fff1c4","블록아웃 중심선 (CSV)"),("dash","#d9d9d9","지형 계획선"),
    ("head",None,"주의"),("note",None,"모든 좌표는 시작값이다."),("note",None,"분홍 점선은 단서 연결이며 길이 아니다.")])
c.save("puzzle-map-zone-b", "후보 B 퍼즐 배치 상세")
print("ok", [(p.name, p.stat().st_size) for p in out.iterdir()])
