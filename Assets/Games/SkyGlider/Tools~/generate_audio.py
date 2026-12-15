"""
Sky Glider - Original Audio Synthesizer (PIC: Zidnii)
Synthesizes 100% original ambient music (loop) and SFX using NumPy,
and encodes directly to Ogg Vorbis (.ogg) via ffmpeg.
No third-party audio samples are used.
"""

import math
import os
import subprocess
import tempfile
import wave
import numpy as np

SR = 44100
RNG = np.random.default_rng(20261212)
HERE = os.path.dirname(os.path.abspath(__file__))
OUT_MUSIC = os.path.normpath(os.path.join(HERE, "..", "Audio", "Music"))
OUT_SFX = os.path.normpath(os.path.join(HERE, "..", "Audio", "SFX"))
os.makedirs(OUT_MUSIC, exist_ok=True)
os.makedirs(OUT_SFX, exist_ok=True)

FFMPEG_CANDIDATES = [
    "ffmpeg",
    r"C:\Program Files\Shutter Encoder\Library\ffmpeg.exe",
    r"C:\Program Files\Softdeluxe\Free Download Manager\ffmpeg.exe",
]


def find_ffmpeg():
    for cand in FFMPEG_CANDIDATES:
        try:
            res = subprocess.run([cand, "-version"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            if res.returncode == 0:
                return cand
        except OSError:
            continue
    raise RuntimeError("ffmpeg not found on system.")


FFMPEG = find_ffmpeg()


def t_axis(seconds):
    return np.arange(int(round(seconds * SR))) / SR


def lowpass_1pole(x, cutoff_hz):
    rc = 1.0 / (2.0 * math.pi * max(cutoff_hz, 1.0))
    dt = 1.0 / SR
    alpha = dt / (rc + dt)
    out = np.empty_like(x)
    y = 0.0
    for i in range(len(x)):
        y += alpha * (x[i] - y)
        out[i] = y
    return out


def highpass_1pole(x, cutoff_hz):
    return x - lowpass_1pole(x, cutoff_hz)


def normalize(x, peak=0.88):
    m = np.max(np.abs(x))
    if m < 1e-9:
        return x
    return x * (peak / m)


def save_ogg(path, audio):
    audio = np.clip(audio, -1.0, 1.0)
    pcm = (audio * 32767.0).astype(np.int16)
    with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as tmp:
        tmp_wav = tmp.name
    try:
        with wave.open(tmp_wav, "wb") as wf:
            wf.setnchannels(1)
            wf.setsampwidth(2)
            wf.setframerate(SR)
            wf.writeframes(pcm.tobytes())
        subprocess.run(
            [FFMPEG, "-y", "-i", tmp_wav, "-c:a", "libvorbis", "-q:a", "5", path],
            stdout=subprocess.DEVNULL,
            stderr=subprocess.DEVNULL,
            check=True,
        )
        print(f"Saved {os.path.relpath(path, os.path.join(HERE, '..'))} ({len(audio) / SR:.2f}s)")
    finally:
        if os.path.exists(tmp_wav):
            os.remove(tmp_wav)


# ----------------------------------------------------------------------------- SFX
def gen_bounce():
    dur = 0.24
    t = t_axis(dur)
    # Rising pitch sine + soft harmonic pop
    freq = 260.0 + 360.0 * (1.0 - np.exp(-t / 0.06))
    phase = 2.0 * math.pi * np.cumsum(freq) / SR
    tone = 0.75 * np.sin(phase) + 0.25 * np.sin(2.0 * phase)
    env = np.clip(t / 0.005, 0.0, 1.0) * np.exp(-t / 0.075)
    puff = lowpass_1pole(RNG.uniform(-1, 1, len(t)), 1400) * np.exp(-t / 0.025) * 0.25
    return normalize(tone * env + puff, 0.85)


def gen_bounce_super():
    dur = 0.45
    t = t_axis(dur)
    # Bright crystal spring chord + rising sweep
    freq = 420.0 + 620.0 * (1.0 - np.exp(-t / 0.08))
    phase = 2.0 * math.pi * np.cumsum(freq) / SR
    sweep = np.sin(phase) * np.exp(-t / 0.14)
    chime = (
        0.5 * np.sin(2 * math.pi * 880.0 * t)
        + 0.35 * np.sin(2 * math.pi * 1318.5 * t)
        + 0.25 * np.sin(2 * math.pi * 1760.0 * t)
    ) * np.exp(-t / 0.18)
    env_a = np.clip(t / 0.004, 0.0, 1.0)
    return normalize((sweep * 0.65 + chime * 0.55) * env_a, 0.88)


def gen_glide_loop():
    dur = 2.0
    t = t_axis(dur)
    # Seamless pink/filtered breeze using periodic harmonics + crossfaded noise
    n = len(t)
    raw = RNG.uniform(-1.0, 1.0, n)
    # Make noise seamless by crossfading tail into head
    xf = int(0.25 * SR)
    w = np.linspace(0.0, 1.0, xf)
    seamless = raw.copy()
    seamless[:xf] = raw[:xf] * w + raw[-xf:] * (1.0 - w)
    wind = highpass_1pole(lowpass_1pole(seamless, 1100.0), 220.0)
    # Subtle periodic shimmer
    mod = 0.85 + 0.15 * np.sin(2.0 * math.pi * 1.0 * t)
    shimmer = 0.08 * np.sin(2.0 * math.pi * 330.0 * t) * (0.6 + 0.4 * np.sin(2.0 * math.pi * 0.5 * t))
    return normalize(wind * mod + shimmer, 0.48)


def gen_updraft():
    dur = 0.65
    t = t_axis(dur)
    # Upward rushing wind + harmonic lift
    raw = RNG.uniform(-1.0, 1.0, len(t))
    # Variable-feel sweep by blending LP and BP bands across time
    low_w = lowpass_1pole(raw, 600.0)
    high_w = highpass_1pole(lowpass_1pole(raw, 2800.0), 800.0)
    blend = np.clip(t / dur, 0.0, 1.0)
    wind = low_w * (1.0 - blend) + high_w * blend * 1.4
    freq = 300.0 * (3.2 ** (t / dur))
    lift = np.sin(2.0 * math.pi * np.cumsum(freq) / SR) * 0.35
    env = np.clip(t / 0.04, 0.0, 1.0) * np.exp(-np.maximum(0.0, t - 0.18) / 0.18)
    return normalize((wind * 0.7 + lift) * env, 0.85)


def gen_platform_break():
    dur = 0.38
    t = t_axis(dur)
    # Two sharp stone cracks followed by crumbling debris
    raw = RNG.uniform(-1.0, 1.0, len(t))
    crack1 = highpass_1pole(lowpass_1pole(raw, 3600.0), 400.0) * np.exp(-t / 0.03)
    t2 = np.maximum(0.0, t - 0.055)
    crack2 = lowpass_1pole(raw, 1800.0) * (t >= 0.055) * np.exp(-t2 / 0.06) * 0.8
    thud = np.sin(2.0 * math.pi * (150.0 * np.exp(-t / 0.06) + 55.0) * t) * np.exp(-t / 0.07) * 0.7
    rubble = lowpass_1pole(RNG.uniform(-1.0, 1.0, len(t)), 900.0) * np.exp(-t / 0.14) * 0.45
    return normalize(crack1 + crack2 + thud + rubble, 0.88)


def gen_fall_gameover():
    dur = 0.75
    t = t_axis(dur)
    # Gentle descending whistle + warm low resolve
    freq = 520.0 * (0.28 ** (t / dur))
    phase = 2.0 * math.pi * np.cumsum(freq) / SR
    tone = 0.7 * np.sin(phase) + 0.25 * np.sin(0.5 * phase)
    breeze = lowpass_1pole(RNG.uniform(-1.0, 1.0, len(t)), 700.0) * 0.2
    env = np.clip(t / 0.02, 0.0, 1.0) * np.exp(-t / 0.28)
    return normalize((tone + breeze) * env, 0.82)


def gen_ui_click():
    dur = 0.08
    t = t_axis(dur)
    tone = np.sin(2.0 * math.pi * 920.0 * t) * 0.6 + np.sin(2.0 * math.pi * 1380.0 * t) * 0.4
    env = np.clip(t / 0.002, 0.0, 1.0) * np.exp(-t / 0.018)
    return normalize(tone * env, 0.7)


# ----------------------------------------------------------------------------- Ambient Music (seamless loop)
def gen_ambient_music():
    # 16.0 seconds seamless loop (4 bars of 4s at 60 BPM) in Fmaj7 -> G6 -> Em7 -> Am9
    bar_sec = 4.0
    chords = [
        [174.61, 220.00, 261.63, 329.63],  # Fmaj7
        [196.00, 246.94, 293.66, 329.63],  # G6
        [164.81, 196.00, 246.94, 293.66],  # Em7
        [220.00, 261.63, 329.63, 392.00],  # Am7
    ]
    total_sec = bar_sec * len(chords)
    t = t_axis(total_sec)
    n = len(t)
    pad = np.zeros(n)

    # Smooth integer-cycle pad synthesis per bar with crossfades so loop wraps cleanly
    for idx, freqs in enumerate(chords):
        start = int(idx * bar_sec * SR)
        end = int((idx + 1) * bar_sec * SR)
        seg_t = np.arange(end - start) / SR
        # Smooth bell envelope over bar
        win = np.sin(math.pi * seg_t / bar_sec) ** 0.6
        layer = np.zeros_like(seg_t)
        for f in freqs:
            # Snap frequency slightly to integer cycles over total_sec or use smooth window
            layer += 0.25 * np.sin(2.0 * math.pi * f * seg_t)
            layer += 0.08 * np.sin(2.0 * math.pi * (f * 2.0) * seg_t)
        pad[start:end] += layer * win

    # Gentle sky-bell arpeggio every 0.5 seconds
    arp = np.zeros(n)
    arp_notes = [
        523.25, 659.25, 783.99, 659.25, 523.25, 659.25, 880.00, 783.99,
        587.33, 659.25, 783.99, 659.25, 587.33, 783.99, 987.77, 783.99,
        493.88, 587.33, 783.99, 587.33, 493.88, 659.25, 783.99, 659.25,
        523.25, 659.25, 783.99, 880.00, 783.99, 659.25, 523.25, 440.00,
    ]
    step_sec = 0.5
    note_len = int(1.2 * SR)
    nt = np.arange(note_len) / SR
    n_env = np.clip(nt / 0.015, 0.0, 1.0) * np.exp(-nt / 0.35)
    for i, f in enumerate(arp_notes):
        pos = int(i * step_sec * SR)
        sig = (0.7 * np.sin(2.0 * math.pi * f * nt) + 0.2 * np.sin(2.0 * math.pi * (f * 2.0) * nt)) * n_env * 0.22
        end = pos + note_len
        if end <= n:
            arp[pos:end] += sig
        else:
            part1 = n - pos
            arp[pos:] += sig[:part1]
            arp[: note_len - part1] += sig[part1:]

    # Subtle airy bed (seamless)
    raw = RNG.uniform(-1.0, 1.0, n)
    xf = int(0.5 * SR)
    w = np.linspace(0.0, 1.0, xf)
    raw[:xf] = raw[:xf] * w + raw[-xf:] * (1.0 - w)
    breeze = lowpass_1pole(raw, 450.0) * 0.14

    mix = pad * 0.55 + arp * 0.75 + breeze
    return normalize(mix, 0.55)


def main():
    save_ogg(os.path.join(OUT_MUSIC, "sky_glider_ambient.ogg"), gen_ambient_music())
    save_ogg(os.path.join(OUT_SFX, "sfx_bounce.ogg"), gen_bounce())
    save_ogg(os.path.join(OUT_SFX, "sfx_bounce_super.ogg"), gen_bounce_super())
    save_ogg(os.path.join(OUT_SFX, "sfx_glide_loop.ogg"), gen_glide_loop())
    save_ogg(os.path.join(OUT_SFX, "sfx_updraft.ogg"), gen_updraft())
    save_ogg(os.path.join(OUT_SFX, "sfx_platform_break.ogg"), gen_platform_break())
    save_ogg(os.path.join(OUT_SFX, "sfx_fall_gameover.ogg"), gen_fall_gameover())
    save_ogg(os.path.join(OUT_SFX, "sfx_ui_click.ogg"), gen_ui_click())
    print("All Sky Glider audio assets generated successfully.")


if __name__ == "__main__":
    main()
