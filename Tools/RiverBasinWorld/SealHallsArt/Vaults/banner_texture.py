"""봉인전 깃발의 직조와 두 색의 마름모 자수를 알베도에 그린다."""
from math import cos, pi, sin
from pathlib import Path
from random import Random
from struct import pack
from zlib import compress, crc32


def png_chunk(name, data):
    return pack('>I', len(data)) + name + data + pack('>I', crc32(name + data))


width, height = 512, 1024
random = Random(621)
pixels = bytearray()
for y in range(height):
    pixels.append(0)
    v = (y + .5) / height
    for x in range(width):
        u = (x + .5) / width
        edge = min(u, 1 - u)
        diamond = abs(u - .5) / .294 + abs(v - .455) / .293
        center = abs(u - .5) / .148 + abs(v - .432) / .188
        crossing = (x // 3 + y // 4) % 2
        warp = cos(2 * pi * (x + .5) / 3)
        weft = cos(2 * pi * (y + .5) / 4)
        weave = (warp * 5 + weft * 1.6) if crossing else (warp * 1.8 + weft * 4.1)
        yarn = random.uniform(-2.1, 2.1)
        light = 9 * sin(2 * pi * (2.5 * u + .16 * v)) + 3 * cos(2 * pi * (4 * u - .25 * v))
        if center < 1 or diamond < 1:
            color = (139, 203, 198) if center < 1 else (183, 140, 72)
            thread = cos(2 * pi * (y + .47 * x) / 6)
            border = .88 if (center if center < 1 else diamond) > .962 else 1
            tint = border * (1 + .055 * thread)
        elif .017 < edge < .024 or .972 < v < .979 or .021 < v < .026:
            color = (79, 97, 129)
            tint = .91 + .09 * weft
        else:
            color = (39, 63, 104)
            tint = .72 if edge < .017 or v > .972 or v < .021 else 1
        for channel in color:
            pixels.append(round(max(0, min(255, channel * tint + weave + yarn + light))))

asset_dir = Path(__file__).resolve().parents[4] / 'Assets/WorldBuilder/SealHallsArt'
png = b'\x89PNG\r\n\x1a\n' + png_chunk(b'IHDR', pack('>IIBBBBB', width, height, 8, 2, 0, 0, 0))
png += png_chunk(b'IDAT', compress(pixels, 9)) + png_chunk(b'IEND', b'')
(asset_dir / 'SH_BannerCloth_Color.png').write_bytes(png)
