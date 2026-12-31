"""차지와 원거리 명중음 편집. 원본 경로와 출처는 charge_hits.md에 기록한다."""
from functools import lru_cache
from pathlib import Path
import subprocess

import imageio_ffmpeg
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt, resample_poly, fftconvolve

RATE = 44100
ROOT = Path("ArtSource/Audio")


@lru_cache(None)
def sample(source):
    if isinstance(source, Path):
        path = source
    elif isinstance(source, int):
        path = ROOT / "Freesound" / f"{source}.mp3"
    else:
        path = ROOT / "Kenney/ImpactSounds" / f"impact{source}.ogg"
    raw = subprocess.check_output([
        imageio_ffmpeg.get_ffmpeg_exe(), "-loglevel", "error", "-i", str(path),
        "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"
    ])
    return path, np.frombuffer(raw, "<f4").astype(float)


def add_room(dry, amount):
    """개별 음이 울리지 않게 흩어진 반사음을 더한다. 같은 입력은 항상 같은 결과가 나온다."""
    t = np.arange(round(.38 * RATE)) / RATE
    noise = np.random.default_rng(416).normal(size=len(t))
    reflection = sosfilt(butter(2, (130, 2610), fs=RATE, btype="bandpass", output="sos"), noise)
    reflection *= np.exp(-t * 12) * np.clip((t - .014) / .015, 0, 1)
    wet = fftconvolve(dry, reflection)
    wet *= amount * np.linalg.norm(dry) / np.linalg.norm(wet)
    wet[:len(dry)] += dry
    return wet


def build(dest, manifest):
    # 레이어 순서는 음원, 원본 시작 초, 배속(음수는 역재생), 상대 세기, 지연 ms, 재생 길이 ms, 저역·고역 경계 Hz, 선택적 페이드인 ms.
    def render(name, duration, *layers, peak=.81, room=0):
        mix = np.zeros(round(duration * RATE / 1000))
        info = []
        for source, start, speed, gain, delay, length, low, high, *attack in layers:
            path, clip = sample(source)
            offset = round(delay * RATE / 1000)
            size = round(length * RATE / 1000)
            a = round(start * RATE)
            b = min(len(clip), a + round(size * abs(speed)))
            part = clip[a:b] if speed > 0 else clip[a:b][::-1]
            x = resample_poly(part, 100, round(abs(speed) * 100))
            x = x[:min(size, len(mix) - offset)]
            x = sosfilt(butter(2, (low, high), btype="bandpass", fs=RATE, output="sos"), x)
            # 짧은 어택을 보존하고 끝부분이 끊기지 않도록 감쇠한다.
            rise = round(RATE * attack[0] / 1000) if attack else 16
            fade = (round((len(x) - rise) * .72) if attack
                    else min(len(x) // 2, round(RATE * .18)))
            x[:rise] *= np.linspace(0, 1, rise)
            x[-fade:] *= np.cos(np.linspace(0, np.pi / 2, fade)) ** 2
            # 짧은 구간에 에너지가 몰린 충격음과 긴 울림을 함께 다룬다.
            window = round(.03 * RATE)
            power = np.cumsum(np.r_[0, x*x])
            level = np.sqrt(np.max(power[window:] - power[:-window]) / window)
            mix[offset:offset + len(x)] += x * (gain / level)
            info.append([str(path), start, round(b / RATE, 4), gain, speed, delay, high, low, *attack])
        if room:
            mix = add_room(mix, room)
        mix = np.tanh(mix * .36)
        mix *= peak / np.max(abs(mix))
        wavfile.write(dest / f"{name}.wav", RATE, np.rint(mix * 32767).astype("<i2"))
        manifest[name] = info

    # 기존 완료음은 활 표식이 가득 찬 순간에만 쓴다.
    bell = "Bell_heavy_000"
    body = "Punch_heavy_003"
    render("ChargeFull", 664,
           (bell, 0, 1.79, .88, 0, 635, 170, 4900),
           (581594, .450, .84, .68, 0, 664, 670, 7400),
           (500904, .100, .70, .35, 0, 426, 220, 6500),
           (817275, 2.172, 1.46, .60, 8, 438, 50, 1800),
           ("Punch_heavy_000", .021, 1.38, .83, 0, 210, 44, 1300))
    # 활은 시위를 당긴 직후의 떨림, 도는 검집이 걸리는 금속음을 앞세운다.
    render("BowTension", 368,
           (384915, .214, 1.28, .71, 0, 197, 92, 3400),
           (bell, 0, 1.34, .68, 3, 352, 230, 3100),
           (500904, .106, 1.08, .47, 0, 368, 420, 6300))
    render("BladePoise", 329,
           (581594, .454, .71, .64, 0, 329, 580, 6300),
           (bell, 0, 1.52, .49, 4, 296, 200, 3400),
           (body, .015, 1.72, .47, 0, 143, 80, 1400))
    # 대검은 손잡이를 쥘 때부터 저음이 커지며 마지막 단계에서만 강하게 끊는다.
    grip, stone = ROOT / "Charge/Grip.wav", ROOT / "Charge/Stone.wav"
    render("ChargeEmber", 618,
           (grip, .38, 1.04, .35, 0, 518, 130, 4210, 9),
           (stone, 1.406, .90, .26, 0, 403, 160, 3940, 9),
           (stone, .265, 1.05, .50, 27, 591, 57, 470, 235),
           (434869, 1.472, -.66, .44, 86, 529, 120, 1960, 241), peak=.60, room=.12)
    render("ChargeFlare", 669,
           (grip, .981, 1.03, .35, 0, 569, 122, 4250, 19),
           (stone, 1.636, -.92, .33, 5, 461, 270, 5000, 61),
           (stone, .510, .94, .48, 0, 669, 54, 685, 135),
           (434869, 4.625, -.74, .69, 104, 565, 104, 2230, 219), peak=.71, room=.18)
    render("GreatSwordFull", 510,
           (grip, 1.678, .48, .29, 0, 476, 222, 3770, 4),
           (stone, .789, 1.24, .87, 0, 502, 40, 900, 11),
           (stone, 1.329, 1.09, .31, 20, 481, 210, 4830, 19),
           (434869, 3.018, .77, .86, 0, 479, 105, 2320, 12),
           (body, .016, .67, .60, 11, 286, 65, 1040, 4), room=.17)
    # 1·2단에서는 폭발음의 입자와 울림을 거꾸로 당기고 3단에서 짧게 풀어 준다.
    fire, air = ROOT / "Charge/Embers.wav", ROOT / "Charge/Inhale.wav"
    light = ROOT / "Charge/Radiance.wav"
    dust = ROOT / "Charge/Stardust.wav"
    aura = ROOT / "Charge/Aura.wav"
    render("StarPour1", 510,
           (fire, .146, 1.23, .29, 0, 484, 140, 6470, 16),
           (air, .713, 1.06, .59, 0, 510, 166, 5950, 66),
           (fire, 2.348, -.86, .31, 11, 436, 94, 920, 61),
           (aura, .316, -1.10, .255, 0, 346, 288, 2250, 59),
           (dust, .312, -.72, .134, 0, 255, 1590, 8290, 29),
           (434869, 16.123, -.84, .42, 16, 490, 161, 2020, 120), peak=.55, room=.22)
    render("StarPour2", 525,
           (fire, .796, 1.29, .28, 0, 500, 200, 6870, 12),
           (air, .711, 1.08, .61, 0, 525, 165, 6820, 55),
           (fire, 2.329, -.92, .35, 30, 460, 81, 1450, 93),
           (aura, .304, -1.30, .326, 0, 401, 330, 2540, 67),
           (dust, .304, -.86, .159, 0, 305, 1790, 8670, 42),
           (light, .316, -.68, .058, 69, 369, 1930, 7790, 85),
           (434869, 12.062, -.87, .56, 16, 506, 128, 2260, 145), peak=.68, room=.25)
    render("StarFull", 488,
           (fire, 2.527, .74, .71, 0, 488, 66, 1780, 12),
           (air, .772, -.92, .66, 5, 476, 166, 6740, 15),
           (fire, .361, .94, .34, 0, 480, 380, 7830, 6),
           (aura, .374, 1.55, .420, 8, 472, 355, 2680, 22),
           (light, .447, .74, .124, 4, 454, 1830, 7800, 12),
           (dust, .267, .89, .126, 47, 438, 1800, 9170, 76),
           (434869, 13.065, .87, .65, 9, 452, 101, 2800, 11), room=.25)
    # 발사와 별 획득도 같은 재료로 짧게 분리한다.
    render("StarGain", 191,
           (fire, 1.108, .91, .30, 0, 191, 150, 4100, 7),
           (air, 1.014, -.98, .43, 0, 191, 170, 4680, 8),
           (fire, 2.502, -1.36, .48, 4, 187, 180, 1920, 5), peak=.53, room=.16)
    render("Bolt", 261,
           (air, .920, -.98, .62, 0, 261, 210, 6700, 16),
           (fire, 2.544, 1.24, .26, 0, 261, 165, 2450, 9),
           (fire, .498, 1.06, .16, 0, 261, 230, 7420, 14),
           (434869, 1.521, 1.26, .76, 0, 261, 140, 3900, 10), room=.24)
    # 표적의 파열, 화살대의 진동, 짧은 저음. 연사 시 다른 테이크로 교대한다.
    for suffix, snap, start, speed in (("A", 384914, .070, .97), ("B", 384913, .114, .89)):
        render("ArrowHit" + suffix, 279,
               (snap, start, .83, .81, 0, 166, 180, 11200),
               (534949, .670, speed, 1.02, 0, 279, 150, 6500),
               (body, .016, 1.22 * speed, .96, 4, 181, 55, 2400),
               ("Wood_heavy_002", 0, 1.78, .57, 13, 163, 70, 1800))
    glass = "Glass_medium_002"
    render("ArrowSeal", 428,
           (534949, .669, .70, .84, 0, 335, 120, 8200),
           (384913, .114, .85, .67, 0, 142, 560, 9500),
           (817275, 2.173, 1.37, .61, 3, 407, 60, 5800),
           ("Punch_heavy_000", .021, 1.29, .98, 0, 217, 50, 1250),
           (glass, 0, 1.17, .37, 16, 412, 200, 3600))
    # 명중 시 짧게 터지는 불꽃을 쓰고, 폭발일 때만 저역이 길게 번진다.
    for suffix, rate, start in (("A", 1.32, .321), ("B", 1.19, 1.128)):
        render("StarHit" + suffix, 312,
               (fire, 2.57, rate, .81, 0, 310, 69, 5400, 3),
               (fire, start, rate, .32, 0, 289, 315, 7770, 2),
               (body, .016, rate, .86, 4, 204, 52, 2400),
               (air, .896, -1.22, .49, 3, 309, 350, 8230, 7), room=.21)
    render("StarBurst", 654,
           (fire, 2.588, .61, 1.17, 0, 645, 42, 6700, 4),
           (fire, .309, .91, .42, 0, 629, 189, 7490, 3),
           ("Punch_heavy_000", .021, .94, 1.10, 0, 259, 51, 1720),
           (air, .655, -.89, .71, 41, 607, 211, 7490, 24),
           (fire, .941, 1.35, .36, 18, 605, 480, 7680, 19),
           (434869, 4.679, .49, .74, 24, 630, 86, 1660, 14), room=.28)

    # 지팡이 폭발은 별빛이 퍼지는 순간과 뒤에 흩어지는 입자를 구분한다.
    bloom = ROOT / "Charge/Bloom.wav"
    render("MagicBurst", 987,
           (bloom, .112, 1.57, .33, 0, 590, 209, 4910, 5),
           (air, .624, -.61, .235, 0, 852, 340, 7090, 22),
           (light, .455, .71, .138, 0, 565, 1260, 8610, 4),
           (aura, .396, 1.27, .255, 0, 743, 300, 3050, 6),
           (aura, .261, 1.54, .176, 39, 702, 318, 3090, 71),
           (dust, .255, .86, .069, 42, 822, 2220, 9340, 148),
           (dust, .265, .63, .04, 167, 770, 2100, 7590, 114), peak=.79, room=.38)
