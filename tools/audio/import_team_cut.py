#!/usr/bin/env python3
"""Chapter 1 audio from the team's cut files (sheet "O8 Asset & âm thanh", column "File đã cut"; Ngân's Drive folder).

The .ogg files Ngân cut from the sheet's sources are kept in Art/audio/o8_cut/ (outside Assets). This script turns
them into the mono 16-bit WAVs the game loads, over the clips in Assets/_Game/Audio/Placeholder/Chapter1/ (same
names, so the .meta files and every reference stay), and fixes what does not fit the game as delivered:

  - loops are made seamless (crossfade, or two half-shifted copies when the file is a single gust);
  - the 4 s of near-silence at the start of nhac_cheo.ogg is cut (it would be a 4 s hole on every loop);
  - the bell gets silence after it so the loop rings every 10 s (was 7 s; user 2026-12-12: fewer, more spaced sounds);
  - bright, harsh clicks and scrapes (key notches, match, wood crack and creak, tray) are low-passed: the user found
    the piercing sounds tiring. Levels are set on the AudioSources (Unity normalises every clip on import).

Replaces tools/audio/import_sources.py as the source of the clips it lists; VO_*, SFX_LensTurn and SFX_FlameBurst
are not in the sheet and stay as they are. Needs ffmpeg on PATH. Deterministic.

  python3 -I tools/audio/import_team_cut.py [--src Art/audio/o8_cut] [--out <dir>]
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from import_sources import LOW_RATE, OUT, RATE, dec, fade, loop_xf, silence, write  # noqa: E402

SRC = os.path.join("Art", "audio", "o8_cut")


def trim_lead(a, rate, threshold=0.02, keep=0.005):
    """Drop the quiet head so the sound starts on its attack (one-shots that must answer an action at once)."""
    i = next((k for k, v in enumerate(a) if abs(v) > threshold), 0)
    return a[max(0, i - int(keep * rate)):]


def half_shift_loop(a):
    """A loop from one swell (wind gust): the file plus itself shifted by half its length, so it never goes silent."""
    n = len(a)
    h = n // 2
    return [0.5 * (a[i] + a[(i + h) % n]) for i in range(n)]


def mix(a, b, gain_b=1.0):
    n = max(len(a), len(b))
    return [(a[i] if i < len(a) else 0.0) + gain_b * (b[i] if i < len(b) else 0.0) for i in range(n)]


def main():
    args = sys.argv[1:]
    src = args[args.index("--src") + 1] if "--src" in args else SRC
    out = args[args.index("--out") + 1] if "--out" in args else OUT
    missing = []

    def f(name):
        p = os.path.join(src, name + ".ogg")
        if not os.path.isfile(p):
            missing.append(name)
            return None
        return p

    def soft(cutoff):
        return "lowpass=f=%d,lowpass=f=%d" % (cutoff, cutoff)  # 24 dB/oct: takes the edge off, keeps the body

    # --- Ambience -----------------------------------------------------------------------------------------------
    p = f("song_bien")
    if p:
        write(out, "SFX_WavesLoop", loop_xf(dec(p, LOW_RATE), LOW_RATE, 2.0), LOW_RATE, 0.7)
    p = f("song_bien_ky_uc_25s")
    if p:  # memory video (scene 8): the same sea, far and dull
        write(out, "SFX_NightSea", loop_xf(dec(p, LOW_RATE, af="lowpass=f=1200"), LOW_RATE, 1.0), LOW_RATE, 0.35)
    p, q = f("song_bien_360_48s"), f("gio_360_48s")
    if p and q:  # intro video (scene 1): sea + sunset wind, 48 s, as the sheet lays out the soundtrack
        write(out, "SFX_IntroAmbience", fade(mix(dec(p, LOW_RATE), dec(q, LOW_RATE), 1.6), LOW_RATE, 0.5, 2.0), LOW_RATE, 0.7)
    p = f("gio")
    if p:  # one 6.6 s gust that fades to silence: layered with itself half a cycle later = a steady draught
        write(out, "SFX_WindLoop", half_shift_loop(dec(p)), RATE, 0.7)
    p = f("lua_bac")
    if p:
        write(out, "SFX_WickCrackle", loop_xf(dec(p), RATE, 0.2), RATE, 0.5)

    # --- Radio --------------------------------------------------------------------------------------------------
    p = f("nhieu_radio")
    if p:  # source is 8 kHz: 22.05 kHz keeps all of it
        write(out, "SFX_RadioStaticLoop", loop_xf(dec(p, 22050), 22050, 0.5), 22050, 0.6)
        write(out, "SFX_RadioStatic", fade(dec(p, 22050, 2.0, 2.35), 22050, 0.02, 0.08), 22050, 0.6)
    p = f("nhieu_radio_2s")
    if p:
        write(out, "SFX_RadioStatic_Intro", fade(dec(p, 22050), 22050, 0.05, 0.25), 22050, 0.6)
    p = f("radio_tach")
    if p:
        write(out, "SFX_RadioClick", fade(dec(p), RATE, 0.001, 0.01), RATE, 0.7)

    # --- Rowing -------------------------------------------------------------------------------------------------
    for i in range(1, 5):
        p = f("mai_cheo_%d" % i)
        if p:
            write(out, "SFX_OarSplash_%02d" % i, fade(trim_lead(dec(p), RATE), RATE, 0.003, 0.2))
    p = f("chuong_xa")
    if p:  # 4 s strike with its ring-out + 6 s of silence: the looping source rings every 10 s
        write(out, "SFX_Bell", fade(dec(p), RATE, 0.005, 1.0) + silence(6.0, RATE))

    # --- Lamp room ----------------------------------------------------------------------------------------------
    p = f("khay_go")
    if p:
        write(out, "SFX_TraySlide", fade(dec(p, af=soft(7000)), RATE, 0.005, 0.06))
    p = f("quet_diem_hut")
    if p:
        write(out, "SFX_MatchScrape", fade(dec(p, af=soft(7000)), RATE, 0.005, 0.05))
    p = f("quet_diem_chay")
    if p:  # the file holds two strikes and the flame catching (1.8 s); only the 2nd scrape, before the flame
        write(out, "SFX_MatchScrape_02", fade(dec(p, RATE, 0.95, 1.40, soft(7000)), RATE, 0.005, 0.08))
    p = f("khop_fresnel")
    if p:
        write(out, "SFX_RingClack", fade(dec(p), RATE, 0.001, 0.03))
    for name, src_name in (("SFX_KeyClick", "len_day_cot_1"), ("SFX_KeyClick_02", "len_day_cot_2"),
                           ("SFX_KeyClick_03", "len_day_cot_3")):
        p = f(src_name)
        if p:  # 99 % of the energy above 3 kHz as delivered: the sharpest sound of the game, played 12× per turn
            write(out, name, fade(dec(p, af=soft(4500)), RATE, 0.003, 0.03))
    p = f("cam_tha")
    if p:
        write(out, "SFX_Grab", fade(trim_lead(dec(p), RATE), RATE, 0.003, 0.05), RATE, 0.4)

    # --- Wood ---------------------------------------------------------------------------------------------------
    p = f("man_thuyen")
    if p:
        write(out, "SFX_DockThud", fade(dec(p), RATE, 0.002, 0.03), RATE, 0.6)
    p, q = f("nhay_len_thuyen_1"), f("nhay_len_thuyen_2")
    if p and q:  # intro 0:44.5–0:48: the thud of the jump, then the hull creaks under the weight
        write(out, "SFX_JumpThud", fade(dec(p) + silence(0.12, RATE) + dec(q, af=soft(6000)), RATE, 0.002, 0.05), RATE, 0.7)
    p = f("va_da")
    if p:
        write(out, "SFX_RockHit", fade(dec(p), RATE, 0.002, 0.03))
    for name, src_name in (("SFX_WoodCreak_01", "go_keu_1"), ("SFX_WoodCreak_02", "go_keu_2")):
        p = f(src_name)
        if p:
            write(out, name, fade(dec(p, af=soft(6000)), RATE, 0.002, 0.03))
    p, q = f("go_nut_1"), f("go_nut_2")
    if p and q:  # intro 0:40–0:44: the crack runs across the floor in two snaps
        write(out, "SFX_WoodCrack", fade(dec(p, af=soft(5000)) + silence(0.6, RATE) + dec(q, af=soft(5000)), RATE, 0.002, 0.03))

    # --- Far sounds and music -----------------------------------------------------------------------------------
    p = f("coi_tau")
    if p:
        write(out, "SFX_Horn", fade(dec(p), RATE, 0.1, 0.5))
    p = f("nhac_intro_90s")
    if p:
        write(out, "Music_Intro", fade(dec(p), RATE, 0.05, 6.0), RATE, 0.8)
    p = f("nhac_cheo")
    if p:  # starts with 3.9 s of near-silence: cut, then loop through a 3 s crossfade
        write(out, "Music_Rowing", loop_xf(dec(p, RATE, 3.9), RATE, 3.0), RATE, 0.8)
    p = f("nhac_den_sang")
    if p:
        write(out, "Music_LightOn", fade(dec(p), RATE, 0.0, 0.5), RATE, 0.85)
    p = f("hop_nhac")
    if p:
        write(out, "Music_MusicBox", dec(p, LOW_RATE), LOW_RATE, 0.8)
    p = f("nhac_ket")
    if p:
        write(out, "Music_Ending", fade(dec(p), RATE, 0.3, 2.5), RATE, 0.85)

    if missing:
        print("MISSING in %s (clips left unchanged): %s" % (src, ", ".join(missing)))


if __name__ == "__main__":
    main()
