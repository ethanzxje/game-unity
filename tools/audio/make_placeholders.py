#!/usr/bin/env python3
"""Placeholder audio for Chapter 1 (decision log 2026-12-12): tones and noise only, no TTS, no paid generation.

Writes 22.05 kHz mono 16-bit WAVs to Assets/_Game/Audio/Placeholder/Chapter1/. Deterministic (fixed seed), so a rerun
gives the same bytes. Every file is listed `greybox` in docs/game/13-assets-list.md and is replaced by the real sound.
Run from the repo root: python3 -I tools/audio/make_placeholders.py [--force]
Clips already replaced by real sources (REAL below) are kept unless --force is given.
"""
import math
import os
import random
import struct
import sys
import wave

RATE = 22050
OUT = os.path.join("Assets", "_Game", "Audio", "Placeholder", "Chapter1")
rng = random.Random(1207)


# Clips that now come from the real sources (tools/audio/import_sources.py, docs/game/05-audio.md): never overwritten
# here unless --force is given (e.g. to get the tone placeholders back).
REAL = {
    "SFX_RadioClick", "SFX_RadioStatic", "SFX_RadioStatic_Intro", "SFX_Bell", "SFX_DockThud", "SFX_TraySlide",
    "SFX_MatchScrape", "SFX_WickCrackle", "SFX_RingClack", "SFX_KeyClick", "Music_Intro", "Music_LightOn",
    "Music_MusicBox", "Music_Ending", "SFX_WavesLoop", "SFX_NightSea", "SFX_Horn", "SFX_WoodCrack", "SFX_JumpThud",
}
FORCE = "--force" in sys.argv


def write(name, samples):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name + ".wav")
    if name in REAL and os.path.exists(path) and not FORCE:
        print("kept ", path, "(real source; --force to overwrite)")
        return
    peak = max(1e-6, max(abs(s) for s in samples))
    scale = 0.8 / peak if peak > 0.8 else 1.0
    frames = b"".join(struct.pack("<h", int(max(-1.0, min(1.0, s * scale)) * 32767)) for s in samples)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(frames)
    print("wrote", path, "%.2f s" % (len(samples) / RATE))


def n(seconds):
    return int(seconds * RATE)


def env(i, total, attack=0.01, release=0.05):
    t = i / RATE
    length = total / RATE
    a = min(1.0, t / attack) if attack > 0 else 1.0
    r = min(1.0, (length - t) / release) if release > 0 else 1.0
    return max(0.0, min(a, r))


def tone(seconds, freqs, decay=0.0, amp=0.5, attack=0.01, release=0.05):
    total = n(seconds)
    out = []
    for i in range(total):
        t = i / RATE
        v = sum(math.sin(2 * math.pi * f * t) for f in freqs) / len(freqs)
        d = math.exp(-decay * t) if decay > 0 else 1.0
        out.append(v * d * amp * env(i, total, attack, release))
    return out


def noise(seconds, amp=0.5, smooth=0.0, decay=0.0, attack=0.005, release=0.05):
    total = n(seconds)
    out = []
    last = 0.0
    for i in range(total):
        x = rng.uniform(-1, 1)
        last = last * smooth + x * (1 - smooth)
        d = math.exp(-decay * i / RATE) if decay > 0 else 1.0
        out.append(last * amp * d * env(i, total, attack, release))
    return out


def silence(seconds):
    return [0.0] * n(seconds)


def mix(*tracks):
    length = max(len(t) for t in tracks)
    return [sum(t[i] for t in tracks if i < len(t)) for i in range(length)]


def voice(seconds, pitch):
    """Speech-like murmur: a low buzz with syllable-rate amplitude, so timing and 3D placement can be heard."""
    total = n(seconds)
    out = []
    for i in range(total):
        t = i / RATE
        f = pitch * (1 + 0.08 * math.sin(2 * math.pi * 0.7 * t))
        buzz = sum(math.sin(2 * math.pi * f * k * t) / k for k in (1, 2, 3, 4))
        syll = max(0.0, math.sin(2 * math.pi * 3.2 * t)) ** 0.7
        out.append(buzz * syll * 0.35 * env(i, total, 0.05, 0.2))
    return out


def melody(seconds, notes, step, amp=0.35, decay=3.0, octave=1.0):
    total = n(seconds)
    out = [0.0] * total
    k = 0
    t0 = 0.0
    while t0 < seconds:
        f = notes[k % len(notes)] * octave
        start = n(t0)
        for i in range(n(min(step * 3, seconds - t0))):
            if start + i >= total:
                break
            t = i / RATE
            out[start + i] += math.sin(2 * math.pi * f * t) * math.exp(-decay * t) * amp
        k += 1
        t0 += step
    return out


def pad(seconds, chords, amp=0.25):
    total = n(seconds)
    per = seconds / len(chords)
    out = []
    for i in range(total):
        t = i / RATE
        c = chords[min(len(chords) - 1, int(t / per))]
        v = sum(math.sin(2 * math.pi * f * t) for f in c) / len(c)
        out.append(v * amp * env(i, total, 1.5, 2.0))
    return out


A3, C4, D4, E4, G4, A4, C5, D5, E5, G5 = 220.0, 261.6, 293.7, 329.6, 392.0, 440.0, 523.3, 587.3, 659.3, 784.0

# Father's voice placeholders by length (lines are mapped by their planned length in father_lines.csv).
write("VO_Placeholder_Short", voice(2.0, 110))
write("VO_Placeholder_Medium", voice(4.0, 105))
write("VO_Placeholder_Long", voice(7.0, 100))
write("VO_Intro_01", voice(4.0, 108))
write("VO_Intro_02", voice(10.0, 104))
write("VO_Intro_03", voice(6.0, 106))
write("VO_Memory_01", voice(22.0, 98))
# Radio
write("SFX_RadioClick", tone(0.04, [2200], decay=60, amp=0.6, attack=0.001, release=0.01))
write("SFX_RadioStatic", noise(0.35, amp=0.35, smooth=0.2))
write("SFX_RadioStatic_Intro", noise(2.0, amp=0.3, smooth=0.25))
# Sea
bell = tone(2.5, [880, 1320, 2093], decay=1.6, amp=0.6, attack=0.002, release=0.3)
write("SFX_Bell", bell + silence(1.5))
write("SFX_DockThud", mix(tone(0.35, [70, 95], decay=12, amp=0.8, attack=0.002), noise(0.2, amp=0.3, smooth=0.7, decay=20)))
# Lamp room puzzle
write("SFX_TraySlide", noise(0.3, amp=0.3, smooth=0.85))
write("SFX_MatchScrape", noise(0.25, amp=0.5, smooth=0.3, decay=6))
write("SFX_WickCrackle", mix(noise(1.2, amp=0.25, smooth=0.5), *[noise(0.03, amp=0.6) for _ in range(1)]))
write("SFX_RingClack", mix(tone(0.08, [1800, 2600], decay=50, amp=0.6, attack=0.001), noise(0.05, amp=0.3, decay=60)))
write("SFX_LensTurn", noise(0.4, amp=0.25, smooth=0.9))
write("SFX_FlameBurst", noise(0.8, amp=0.5, smooth=0.6, decay=3))
write("SFX_KeyClick", tone(0.03, [3000], decay=120, amp=0.5, attack=0.001, release=0.005))
# Music (placeholders for the CC0 tracks in the assets list)
write("Music_Intro", mix(pad(48.0, [[A3, C4, E4], [G4 / 2, D4, G4], [C4, E4, G4], [A3, D4, E4]], amp=0.18),
                         melody(48.0, [E4, G4, A4, G4, E4, D4], 1.6, amp=0.15)))
write("Music_LightOn", pad(18.0, [[C4, E4, G4], [D4, G4, D5], [C4, E4, C5]], amp=0.3))
write("Music_MusicBox", melody(30.0, [E5, G5, C5, D5, E5, C5, G4, A4], 0.45, amp=0.3, decay=5))
write("Music_Ending", pad(30.0, [[A3, C4, E4], [C4, E4, G4], [D4, G4, D5], [C4, E4, C5]], amp=0.3))
# Ambience and the ending
write("SFX_WavesLoop", noise(6.0, amp=0.25, smooth=0.97, attack=0.5, release=0.5))
write("SFX_NightSea", noise(6.0, amp=0.12, smooth=0.985, attack=0.5, release=0.5))
write("SFX_Horn", tone(1.4, [110, 220, 330], amp=0.6, attack=0.08, release=0.3))
write("SFX_WoodCrack", noise(0.6, amp=0.6, smooth=0.4, decay=5))
write("SFX_JumpThud", tone(0.4, [60, 90], decay=10, amp=0.8, attack=0.002))
