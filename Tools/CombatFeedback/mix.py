"""저장소 루트에서 uv run --with numpy --with scipy --with imageio-ffmpeg Tools/CombatFeedback/mix.py 로 실행한다.
웹 가공본과 보유 음원은 로컬 편집 입력에만 사용한다. Unity는 완성한 WAV만 읽는다.
"""

from pathlib import Path
import subprocess
import json
import re
from functools import lru_cache

import imageio_ffmpeg
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt


def run(*args):
    return subprocess.run(
        [imageio_ffmpeg.get_ffmpeg_exe(), "-loglevel", "error", *map(str, args)],
        capture_output=True,
        check=True,
    )


dest = Path("Assets/06.Sounds/SFX/Contact")
dest.mkdir(exist_ok=True, parents=True)
sr = 44100
manifest = {}


@lru_cache(None)
def load(k):
    p = (
        Path("ArtSource/Audio/Kenney/ImpactSounds") / ("impact" + k + ".ogg")
        if k[0].isupper()
        else (
            Path("Assets/ExternalAssets/SFX/Deadly Kombat Free version") / (k + ".wav")
            if k.startswith("blade")
            else Path("WebGame/raw/media") / (k + ".wav")
        )
    )
    assert p.exists(), p
    x = np.frombuffer(
        run("-i", p, "-ac", 1, "-ar", sr, "-f", "f32le", "pipe:1").stdout, "<f4"
    ).astype("float64")
    x /= abs(x).max()
    start = max(0, np.where(abs(x) > 0.036)[0][0] - 40)
    return str(p), start, x[start:]


def mix(name, ms, *layers):
    y = np.zeros(round(ms * sr / 1000))
    info = []
    for layer in layers:
        source, gain, *params = layer
        pitch, delay, low = params + [1, 0, 0][len(params):]
        path, st, x = load(source)
        b = round(sr * delay / 1000)
        t = np.arange(len(y) - b) * pitch
        z = np.interp(t, np.arange(len(x)), x, right=0)
        if low:
            z = sosfilt(butter(2, low, fs=sr, output="sos"), z)
        y[b:] += z * gain
        info.append(
            [
                path,
                round(st / sr, 4),
                round((st + min(len(x), len(t) * pitch)) / sr, 4),
                gain,
                pitch,
                delay,
                low,
            ]
        )
    y = sosfilt(butter(2, 40, fs=sr, output="sos", btype="highpass"), y)
    fade = min(len(y) // 3, 2600)
    y[-fade:] *= np.cos(np.linspace(0, np.pi / 2, fade)) ** 2
    y[:14] *= np.linspace(0, 1, 14)
    y = np.tanh(y * 1.25)
    y *= 0.81 / max(0.35, np.max(abs(y)))
    wavfile.write(dest / (name + ".wav"), sr, (y * 32767).astype("<i2"))
    manifest[name] = info


P = "Punch_heavy_001"
W = "Wood_heavy_002"
B = "Soft_heavy_003"
M = "Metal_heavy_000"
mix("Nick", 146, ("daggerhit", 1, 1.08), (P, 0.27, 1.25))
mix("NickB", 149, ("blade_hit_07", 0.77, 1.26), ("daggerhit", 0.42, 1.16, 9))
mix(
    "Cross",
    442,
    ("daggercross", 0.91),
    ("blade_hit_08", 0.76, 0.72, 6),
    (P, 0.92, 0.68, 10),
    (B, 0.85, 0.83, 22),
)
mix("Edge", 244, ("blade_hit_07", 0.84), ("pierce", 0.29, 1.18, 4), (W, 0.42, 1.04))
mix("EdgeB", 230, ("blade_hit_08", 0.83, 1.08), ("daggerhit", 0.43, 1, 7))
mix(
    "Cleave",
    370,
    ("blade_hit_08", 0.96, 0.83),
    (P, 0.77, 0.72, 7),
    ("daggercross", 0.33, 0.8, 12),
)
mix(
    "Quake",
    474,
    ("blade_hit_07", 0.76, 0.66),
    (P, 0.87, 0.56, 4),
    ("axeslam", 0.78, 0.92, 16),
    (W, 0.53, 0.67, 38),
)
mix(
    "Ground",
    451,
    ("axeslam", 0.86, 0.8, 0, 680),
    (W, 0.4, 0.69, 53),
    (B, 0.65, 0.62, 86),
)
mix("Spike", 249, ("pierce", 0.88, 1.18), ("blade_hit_07", 0.48, 1.09, 4))
mix("SpikeB", 255, ("pierce", 0.82, 1.07), ("daggerhit", 0.47, 0.96, 7))
mix("Drive", 374, ("piercebig", 0.85), ("hafthit", 0.61, 0.82, 12), (P, 0.44, 0.8, 6))
mix("Haft", 185, ("hafthit", 0.83), (W, 0.64, 1.14))
mix(
    "Bash",
    297,
    (M, 0.48, 0.52),
    (P, 1, 0.77, 3),
    ("hafthit", 0.81, 0.79, 8),
    (W, 0.42, 0.81, 18),
)
mix(
    "Riposte",
    609,
    ("riposte", 0.78),
    ("blade_hit_07", 0.72, 0.83, 5),
    (P, 0.78, 0.86, 10),
)
mix("Chop", 195, ("axehit", 0.9), ("blade_hit_08", 0.58, 1.14, 3))
mix("ChopB", 195, ("axehit", 0.86, 0.87), ("blade_hit_07", 0.63, 1.07, 9))
mix(
    "Split",
    424,
    ("axecrack", 0.74),
    ("axeslam", 0.82),
    (P, 0.82, 0.6, 4),
    ("blade_hit_08", 0.53, 0.72, 12),
)
mix("Arrow", 175, (W, 0.67, 1.12), ("daggerhit", 0.61, 1.18), ("mark", 0.47, 1.14, 8))
mix("Mark", 422, ("markpop", 0.97), (P, 0.59, 0.81, 4), ("pierce", 0.39, 0.82, 13))
mix("Spark", 181, ("star", 0.37, 1.24), ("starbreak", 0.5, 1.26), (B, 0.59, 1.3))
mix(
    "Burst",
    537,
    ("starbang", 0.97),
    ("starbreak", 0.67, 0.8, 17),
    ("axeslam", 0.5, 1, 6),
)
mix("Slash", 152, ("daggerswing", 0.86))
mix("Sweep", 308, ("axeswing", 0.82, 1.17), ("daggerswing", 0.21, 0.77, 38))
mix("Spin", 235, ("axespin", 1))
mix("Thrust", 198, ("thrust", 1))
mix("Draw", 302, ("sheathe", 1))
mix("Flash", 305, ("iaido", 0.82))
mix("Nock", 134, ("nock", 1))
mix("Loose", 325, ("loose", 1))
mix("Bolt", 187, ("bolt", 1))
mix("Pour", 303, ("starpour", 1))
mix("Load", 243, ("cell", 0.64, 0.78), ("sheathe", 0.45, 0.69))
mix("Ready", 378, ("cellfull", 0.75), ("daggercross", 0.33, 0.68))


def write_manifest():
    """추출 구간은 피치 변경 전 원본 시간(초), 지연은 밀리초, 저역 통과 차단 주파수는 Hz다."""
    entries = Path("Assets/10.Datas/Sound/SoundEntry/Effect/Contact")
    keys = {}
    for entry in sorted(entries.glob("*.asset")):
        data = entry.read_text(encoding="utf-8-sig")
        key = re.search(r"  key: (\S+)", data)[1]
        for guid in re.findall(r"(?:clip|alternateClip): .*?guid: (\w+)", data):
            keys.setdefault(guid, []).append(key)
    report = {}
    for name, sources in manifest.items():
        path = dest / (name + ".wav")
        guid = re.search(r"guid: (\w+)", Path(str(path) + ".meta").read_text())[1]
        report[path.as_posix()] = {"keys": keys[guid], "layers": sources}
    (Path(__file__).parent / "sources.json").write_text(
        json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )


write_manifest()
print(f"효과음 {len(manifest)}개 저장")
