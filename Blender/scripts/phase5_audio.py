"""Phase 5 - synthesise the game's SFX pack (numpy only, no samples) into
Unity/PhoneShopSimulator/Assets/Resources/Audio.
Run: python Blender/scripts/phase5_audio.py
BGM (bgm_shop.ogg) is converted separately from Intro BGM via ffmpeg (libvorbis q3)."""
import os
import struct
import wave

import numpy as np

SR = 44100
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Unity", "PhoneShopSimulator", "Assets", "Resources", "Audio")
os.makedirs(OUT, exist_ok=True)

rng = np.random.default_rng(20261224)


def t(seconds):
    return np.arange(int(SR * seconds)) / SR


def env_exp(n, tau, attack=0.004):
    x = np.arange(n) / SR
    e = np.exp(-x / tau)
    na = max(1, int(SR * attack))
    e[:na] *= np.linspace(0.0, 1.0, na)
    return e


def add(buf, sig, at=0.0, gain=1.0):
    i = int(SR * at)
    end = min(len(buf), i + len(sig))
    if end > i:
        buf[i:end] += sig[: end - i] * gain


def tone(freq, dur, tau, harmonics=((1, 1.0),), attack=0.004, vib=0.0):
    x = t(dur)
    phase = 2 * np.pi * freq * x
    if vib > 0:
        phase += vib * np.sin(2 * np.pi * 5.5 * x) * (1 - np.exp(-x / 0.08))
    sig = np.zeros_like(x)
    for mult, amp in harmonics:
        sig += amp * np.sin(phase * mult)
    return sig * env_exp(len(x), tau, attack)


def lowpass(sig, cutoff):
    # simple one-pole low-pass (used only on tiny one-shot noises)
    a = np.exp(-2 * np.pi * cutoff / SR)
    out = np.empty_like(sig)
    acc = 0.0
    for i, s in enumerate(sig):
        acc = (1 - a) * s + a * acc
        out[i] = acc
    return out


def fade(sig, ms_in=2.0, ms_out=8.0):
    n_in = max(1, int(SR * ms_in / 1000))
    n_out = max(1, int(SR * ms_out / 1000))
    n_in = min(n_in, len(sig))
    n_out = min(n_out, len(sig))
    sig[:n_in] *= np.linspace(0, 1, n_in)
    sig[-n_out:] *= np.linspace(1, 0, n_out)
    return sig


def normalize(sig, peak=0.86):
    m = np.max(np.abs(sig))
    return sig if m < 1e-9 else sig * (peak / m)


def save_wav(name, sig, peak=0.86, do_fade=True):
    sig = normalize(np.asarray(sig, dtype=np.float64), peak)
    if do_fade:
        sig = fade(sig)
    pcm = np.clip(sig * 32767.0, -32768, 32767).astype("<i2")
    path = os.path.join(OUT, name)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print("%-22s %6.2fs %7d bytes" % (name, len(sig) / SR, os.path.getsize(path)))


def make_click():
    dur = 0.075
    buf = np.zeros(int(SR * dur))
    add(buf, tone(1900, 0.05, 0.012, ((1, 1.0), (2.01, 0.35))), 0.0, 0.9)
    n = int(SR * 0.02)
    noise = rng.standard_normal(n) * np.exp(-np.arange(n) / SR / 0.004)
    add(buf, noise, 0.0, 0.35)
    add(buf, tone(880, 0.05, 0.018, ((1, 1.0),)), 0.006, 0.3)
    return buf


def make_register():
    dur = 0.8
    buf = np.zeros(int(SR * dur))
    # "ka" mechanical clunk + drawer slide
    n = int(SR * 0.09)
    clunk = lowpass(rng.standard_normal(n), 1400) * np.exp(-np.arange(n) / SR / 0.022)
    add(buf, clunk, 0.0, 0.8)
    add(buf, tone(140, 0.12, 0.035, ((1, 1.0), (2, 0.3))), 0.0, 0.55)
    n2 = int(SR * 0.11)
    slide = rng.standard_normal(n2) * np.linspace(0.25, 0.0, n2) * np.hanning(n2)
    add(buf, lowpass(slide, 2600), 0.05, 0.3)
    # "ching" bell pair
    bells = ((2093.0, 0.55), (2637.0, 0.9), (3136.0, 0.3), (4186.0, 0.45), (5274.0, 0.15))
    for i, (f, g) in enumerate(bells):
        add(buf, tone(f, 0.62, 0.24, ((1, 1.0), (2.76, 0.4), (5.4, 0.12))), 0.11 + i * 0.006, g * 0.5)
        add(buf, tone(f * 1.003, 0.62, 0.30, ((1, 1.0), (2.0, 0.2))), 0.17 + i * 0.008, g * 0.35)
    return buf


def make_doorbell():
    dur = 1.0
    buf = np.zeros(int(SR * dur))
    ding = ((1, 1.0), (2.0, 0.45), (2.76, 0.22), (4.0, 0.1))
    dong = ((1, 1.0), (2.0, 0.5), (3.0, 0.18), (4.2, 0.08))
    add(buf, tone(659.25, 0.6, 0.26, ding), 0.0, 0.95)
    add(buf, tone(523.25, 0.68, 0.32, dong), 0.3, 1.0)
    add(buf, tone(1318.5, 0.4, 0.14, ((1, 1.0),)), 0.0, 0.18)
    return buf


def make_success():
    dur = 0.62
    buf = np.zeros(int(SR * dur))
    notes = (523.25, 659.25, 783.99, 1046.5)
    for i, f in enumerate(notes):
        add(buf, tone(f, 0.42, 0.2, ((1, 1.0), (2, 0.35), (3, 0.12))), i * 0.085, 0.75)
    add(buf, tone(2093.0, 0.3, 0.12, ((1, 1.0),)), 0.26, 0.22)
    return buf


def make_error():
    dur = 0.34
    buf = np.zeros(int(SR * dur))
    for i, f in enumerate((196.0, 155.6)):
        x = t(0.13)
        saw = sum(np.sin(2 * np.pi * f * k * x) / k for k in range(1, 7))
        env = np.minimum(1.0, x / 0.008) * np.exp(-x / 0.075)
        add(buf, np.tanh(saw * env * 1.4), 0.0 + i * 0.155, 0.8)
    n = int(SR * 0.03)
    add(buf, lowpass(rng.standard_normal(n), 3000) * np.exp(-np.arange(n) / SR / 0.006), 0.0, 0.3)
    return buf


def make_upgrade():
    dur = 1.05
    buf = np.zeros(int(SR * dur))
    # bass swell
    x = t(0.9)
    swell = np.sin(2 * np.pi * 130.8 * x) * np.minimum(1, x / 0.15) * np.exp(-x / 0.5)
    add(buf, swell, 0.0, 0.45)
    # rising sparkle arpeggio
    notes = (523.25, 659.25, 783.99, 1046.5, 1318.5, 1568.0, 2093.0)
    for i, f in enumerate(notes):
        add(buf, tone(f, 0.65, 0.22, ((1, 1.0), (2, 0.3), (3, 0.1))), 0.05 + i * 0.075, 0.45 + i * 0.03)
    # high shimmer tail
    add(buf, tone(1568.0, 0.5, 0.2, ((1, 1.0),)), 0.6, 0.25)
    add(buf, tone(2093.0, 0.5, 0.24, ((1, 1.0),)), 0.66, 0.22)
    for k in range(8):
        add(buf, tone(rng.uniform(2600, 5200), 0.12, 0.04, ((1, 1.0),)), 0.55 + k * 0.055, 0.13)
    return buf


def make_day():
    dur = 1.25
    buf = np.zeros(int(SR * dur))
    chimes = ((783.99, 0.0, 0.95), (987.77, 0.16, 0.85), (1174.66, 0.32, 0.9), (1567.98, 0.5, 0.85))
    for f, at, g in chimes:
        add(buf, tone(f, 0.85, 0.34, ((1, 1.0), (2.0, 0.28), (3.0, 0.1))), at, g * 0.7)
    # soft airy pad underneath (dawn feel)
    x = t(1.1)
    pad = (np.sin(2 * np.pi * 392.0 * x) + 0.6 * np.sin(2 * np.pi * 493.88 * x)) * np.minimum(1, x / 0.3) * np.exp(-x / 0.6)
    add(buf, pad, 0.05, 0.16)
    return buf


def make_rain_loop():
    dur = 6.0
    n = int(SR * dur)
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    # periodic band-shaped noise: pink-ish mid/hiss with gentle roll-off above 7 kHz
    shape = np.ones_like(freqs)
    shape[1:] = 1.0 / np.sqrt(freqs[1:] / 200.0)
    shape *= 1.0 / (1.0 + (freqs / 6500.0) ** 2.2)
    shape[freqs < 180.0] *= (freqs[freqs < 180.0] / 180.0) ** 1.6
    spec = (rng.standard_normal(len(freqs)) + 1j * rng.standard_normal(len(freqs))) * shape
    spec[0] = 0
    rain = np.fft.irfft(spec, n)
    # low rumble layer (independent periodic noise)
    shape2 = np.zeros_like(freqs)
    m = (freqs > 50) & (freqs < 420)
    shape2[m] = 1.0 / (1.0 + ((freqs[m] - 140.0) / 90.0) ** 2)
    spec2 = (rng.standard_normal(len(freqs)) + 1j * rng.standard_normal(len(freqs))) * shape2
    spec2[0] = 0
    rumble = np.fft.irfft(spec2, n)
    # slow periodic intensity swell (2 cycles per loop => seamless)
    x = np.arange(n) / n
    swell = 1.0 + 0.12 * np.sin(2 * np.pi * 2 * x + 0.6) + 0.06 * np.sin(2 * np.pi * 5 * x + 1.9)
    rain = rain / np.max(np.abs(rain))
    rumble = rumble / np.max(np.abs(rumble))
    mix = (rain * 0.8 + rumble * 0.35) * swell
    return normalize(mix, 0.72)  # no fade: must loop seamlessly


if __name__ == "__main__":
    save_wav("sfx_click.wav", make_click())
    save_wav("sfx_register.wav", make_register())
    save_wav("sfx_doorbell.wav", make_doorbell())
    save_wav("sfx_success.wav", make_success())
    save_wav("sfx_error.wav", make_error())
    save_wav("sfx_upgrade.wav", make_upgrade())
    save_wav("sfx_day.wav", make_day())
    save_wav("sfx_rain_loop.wav", make_rain_loop(), do_fade=False)
    print("PHASE5_AUDIO_SFX_OK")
