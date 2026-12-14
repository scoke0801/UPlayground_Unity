"""설산 성채의 반복 표면을 수식으로 정의하고 높이와 탄젠트 공간 노멀 데이터를 함께 출력한다."""
from pathlib import Path
from struct import pack
from zlib import compress, crc32
import numpy as np

OUT = Path(__file__).resolve().parent / "Relief"
OUT.mkdir(exist_ok=True)
N = 1024
rng = np.random.default_rng(2468)
v, u = (np.indices((N, N), dtype=np.float32) + .5) / N
v = 1 - v
tau = 2 * np.pi


def chunk(key, data):
    return pack(">I", len(data)) + key + data + pack(">I", crc32(key + data))


def write(key, pixels):
    rgb = np.rint(np.clip(pixels, 0, 1) * 255).astype("uint8")
    assert rgb.shape == (N, N, 3)
    header = pack(">2I5B", N, N, 8, 2, 0, 0, 0)
    scan = b"".join(b"\x00" + line.tobytes() for line in rgb)
    (OUT / (key + ".png")).write_bytes(
        b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) +
        chunk(b"IDAT", compress(scan, 7)) + chunk(b"IEND", b""))


def field(nx, ny=None):
    """경계에서도 미분이 연속인 주기 보간."""
    ny = ny or nx
    grid = rng.standard_normal((ny, nx), dtype=np.float32)
    x, y = u * nx, v * ny
    i, j = x.astype(int), y.astype(int)
    a, b = x - i, y - j
    a, b = a*a*(3-2*a), b*b*(3-2*b)
    k, l = (i+1) % nx, (j+1) % ny
    return ((grid[j,i]*(1-a) + grid[j,k]*a)*(1-b) +
            (grid[l,i]*(1-a) + grid[l,k]*a)*b).astype(np.float32)


def bake(name, height, relief):
    lo, hi = np.percentile(height, [.1, 99.9])
    h = np.clip((height-lo)/(hi-lo), 0, 1)
    # 배열 아래는 UV의 -V 방향이다. Unity의 기본 +Y 노멀 규약으로 변환한다.
    x = (np.roll(h,1,1) - np.roll(h,-1,1)) * (N*relief*.5)
    y = (np.roll(h,-1,0) - np.roll(h,1,0)) * (N*relief*.5)
    n = np.stack([x,y,np.ones_like(h)], axis=-1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    assert np.all(np.isfinite(n)) and np.min(n[:,:,2]) > 0
    write(name+"Height", np.repeat(h[:,:,None],3,axis=2))
    write(name+"Normal", n*.5+.5)
    print(name, "tilt(deg)", np.round(np.degrees(np.arccos(n[:,:,2])).mean(), 2))


# 금속은 망치로 두드린 면과 얕게 교차하는 두 줄의 선각을 구분한다.
a = .28*field(23) + .11*field(52) + .035*field(128) + .016*field(8,386)
for direction in (-1,1):
    d = np.abs(((u*4 + direction*v*4 + .055*np.sin(tau*u*8)) % 1)-.5)
    a -= .68*np.exp(-(d/.019)**2) + .26*np.exp(-((d-.044)/.008)**2)
bake("Gold", a, .0038)

# 넓은 석재 가공면과 잔 기공.
stone = field(6) + .55*field(16) + .25*field(50) + .12*field(128) + .048*field(324)
stone -= np.maximum(field(100)-1.7,0)*.64
bake("Stone",stone,.009)

# 얼음 절단면의 균열은 깊이가 다른 두 계열로 교차한다.
ice = field(5) + .24*field(18) + .035*field(74)
for i in (3,7):
    edge = np.abs(field(i) + .066*field(i*4) + .008*field(i*16))
    ice -= 1.45*np.exp(-(edge/.035)**2)
bake("Ice",ice,.006)

# 천의 능직과 짧은 털, 목재의 섬유와 늦은 나이테.
weft = np.sin(tau*(u*112+v*80)) * np.cos(tau*(v*112-u*80))
bake("Velvet",.28*weft+.14*field(295)+.09*field(32),.0017)
wood = u*25 + field(6,2)*.8 + field(16,4)*.19
bake("Wood",.4*np.sin(tau*wood) + .13*field(136,6) + .09*field(270,14),.004)

