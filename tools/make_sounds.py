#!/usr/bin/env python3
"""Synthesises AVAWolf3D's sound effects and tunes into ../src/AVAWolf3D/Sounds as 16-bit mono WAV.

Nothing is sampled: every effect is built here from square, triangle, sine and noise voices, and the tunes are new
compositions. Run it from anywhere:
    python3 tools/make_sounds.py
"""
import math
import os
import random
import struct
import wave


RATE = 22050
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "src", "AVAWolf3D", "Sounds")
RNG = random.Random(1992)


def write(name, samples, volume=0.7):
    peak = max(1e-9, max(abs(s) for s in samples))
    with wave.open(os.path.join(OUT, name), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(s / peak * volume * 32767)) for s in samples))


def voice(kind, phase):
    p = phase % 1.0
    if kind == "square":
        return 1.0 if p < 0.5 else -1.0
    if kind == "pulse":
        return 1.0 if p < 0.25 else -1.0
    if kind == "tri":
        return 4 * p - 1 if p < 0.5 else 3 - 4 * p
    if kind == "saw":
        return 2 * p - 1
    if kind == "sine":
        return math.sin(2 * math.pi * p)
    return RNG.uniform(-1, 1)


def tone(seconds, f0, f1=None, kind="square", attack=0.004, release=1.0, vibrato=0.0, vib_rate=8.0, gain=1.0):
    """A note gliding from f0 to f1 (exponentially), with a short attack and a shaped decay."""
    n = int(RATE * seconds)
    f1 = f1 or f0
    out, phase, held = [], 0.0, 0.0
    for i in range(n):
        t = i / RATE
        f = f0 * (f1 / f0) ** (i / max(1, n - 1))
        if vibrato:
            f *= 1 + vibrato * math.sin(2 * math.pi * vib_rate * t)
        phase += f / RATE
        if kind == "noise":
            # Noise re-sampled at the voice's rate: a lower 'pitch' sounds rougher.
            if int(phase) != int(phase - f / RATE):
                held = RNG.uniform(-1, 1)
            s = held
        else:
            s = voice(kind, phase)
        env = min(1.0, t / attack) * (1 - i / n) ** release
        out.append(s * env * gain)
    return out


def silence(seconds):
    return [0.0] * int(RATE * seconds)


def cat(*parts):
    out = []
    for p in parts:
        out.extend(p)
    return out


def mix(*parts):
    n = max(len(p) for p in parts)
    out = [0.0] * n
    for p in parts:
        for i, v in enumerate(p):
            out[i] += v
    return out


def echo(samples, delay=0.11, feedback=0.35, repeats=3):
    """The voice in a big hall: quieter copies of itself, later and later."""
    d = int(RATE * delay)
    out = samples + [0.0] * (d * repeats)
    for k in range(1, repeats + 1):
        g = feedback ** k
        for i, v in enumerate(samples):
            out[i + d * k] += v * g
    return out


NOTES = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def hz(note):
    n = NOTES[note[0]]
    rest = note[1:]
    while rest and rest[0] in "#b":
        n += 1 if rest[0] == "#" else -1
        rest = rest[1:]
    return 440.0 * 2 ** ((12 * (int(rest) + 1) + n - 69) / 12)


def line(bpm, notes, kind="pulse", mult=1.0, gain=0.55, release=0.6):
    """A tune as (note, beats), '-' a rest, a list of notes a chord; mult transposes it."""
    beat = 60.0 / bpm
    out = []
    for note, beats in notes:
        d = beats * beat
        if note == "-":
            out.extend(silence(d))
        elif isinstance(note, list):
            out.extend(mix(*[tone(d, hz(n) * mult, kind=kind, release=release, gain=gain / len(note) ** 0.5) for n in note]))
        else:
            out.extend(tone(d, hz(note) * mult, kind=kind, release=release, gain=gain))
    return out


def kick(seconds, gain=1.0):
    return cat(tone(0.07, 150, 45, "sine", attack=0.001, release=1.0, gain=gain), silence(max(0, seconds - 0.07)))


def hat(seconds, gain=0.3):
    return cat(tone(0.03, 9000, kind="noise", attack=0.001, release=2.0, gain=gain), silence(max(0, seconds - 0.03)))


def snare(seconds, gain=0.6):
    return cat(mix(tone(0.12, 3000, kind="noise", attack=0.001, release=1.6, gain=gain),
                   tone(0.08, 220, 160, "tri", attack=0.001, release=1.0, gain=gain * 0.6)), silence(max(0, seconds - 0.12)))



def drums(bpm, bars, fill=False):
    """Four bars of a rock beat: kick on one and three, snare on two and four, eighth-note hats."""
    beat = 60.0 / bpm
    out = []
    for bar in range(bars):
        for b in range(4):
            last = fill and bar == bars - 1 and b >= 2
            if last:
                out += mix(snare(beat * 0.25, 0.4), hat(beat * 0.25)) * 1
                out += snare(beat * 0.25, 0.3) + snare(beat * 0.25, 0.35) + snare(beat * 0.25, 0.45)
                continue
            first = kick(beat * 0.5, 0.7) if b % 2 == 0 else snare(beat * 0.5, 0.5)
            out += mix(first, hat(beat * 0.5))
            out += mix(kick(beat * 0.5, 0.45) if b == 3 else silence(beat * 0.5), hat(beat * 0.5, 0.2))
    return out


def march_drums(bpm, bars):
    """A snare march: rolls on the off-beats, a kick on one and three."""
    beat = 60.0 / bpm
    out = []
    for bar in range(bars):
        for b in range(4):
            q = beat / 4
            out += mix(kick(q, 0.6) if b % 2 == 0 else snare(q, 0.45), hat(q, 0.15))
            out += snare(q, 0.18)
            out += mix(snare(q, 0.3) if b % 2 else silence(q), hat(q, 0.12))
            out += snare(q, 0.2) if b == 3 else silence(q)
    return out


def level_music():
    """Inside the castle: a striding bass in D minor under a tune that keeps its head down, a snare march below."""
    bpm = 116
    bass = [("D2", 0.5), ("A2", 0.5), ("D2", 0.5), ("A2", 0.5), ("F2", 0.5), ("C3", 0.5), ("F2", 0.5), ("C3", 0.5),
            ("G2", 0.5), ("D3", 0.5), ("G2", 0.5), ("D3", 0.5), ("A2", 0.5), ("E3", 0.5), ("A2", 0.5), ("C#3", 0.5)] * 2
    lead = [("D4", 1), ("F4", 0.5), ("E4", 0.5), ("D4", 1), ("A3", 1), ("C4", 1), ("D4", 0.5), ("E4", 0.5), ("F4", 2),
            ("G4", 1), ("F4", 0.5), ("E4", 0.5), ("D4", 1), ("Bb3", 1), ("A3", 1.5), ("C#4", 0.5), ("D4", 2)]
    return mix(line(bpm, bass * 2, "saw", gain=0.38, release=0.5), line(bpm, lead * 2, "pulse", gain=0.3, release=0.7),
               [s * 0.6 for s in march_drums(bpm, 16)])


def boss_music():
    """The Baron's hall: quicker, lower, a bass that climbs a semitone at a time and won't settle."""
    bpm = 138
    bass = [("C2", 0.5), ("C2", 0.5), ("C#2", 0.5), ("C2", 0.5), ("D2", 0.5), ("C2", 0.5), ("Eb2", 0.5), ("D2", 0.5)] * 2 + \
           [("Ab1", 0.5), ("Ab1", 0.5), ("A1", 0.5), ("Ab1", 0.5), ("G1", 0.5), ("G1", 0.5), ("B1", 0.5), ("G1", 0.5)] * 2
    lead = [("C5", 1.5), ("B4", 0.5), ("C5", 1), ("Eb5", 1), ("D5", 1.5), ("C5", 0.5), ("B4", 2),
            ("Ab4", 1.5), ("G4", 0.5), ("Ab4", 1), ("B4", 1), ("C5", 2), ("G4", 2)]
    return mix(line(bpm, bass * 2, "saw", gain=0.42, release=0.4), line(bpm, lead * 2, "square", gain=0.24, release=0.6),
               [s * 0.7 for s in drums(bpm, 16)])


def title_tune():
    """The title: a slow march in D minor that lifts to the major at the end, as a way out does."""
    bpm = 92
    tune = [("D4", 1), ("A4", 1), ("G4", 0.5), ("F4", 0.5), ("E4", 1), ("F4", 1.5), ("G4", 0.5), ("A4", 2),
            ("Bb4", 1), ("A4", 1), ("G4", 0.5), ("F4", 0.5), ("E4", 1), ("C#4", 1.5), ("E4", 0.5), (["D4", "F#4"], 2)]
    chords = [(["D3", "A3"], 4), (["Bb2", "F3"], 2), (["C3", "G3"], 2), (["G2", "D3"], 4), (["A2", "E3"], 2), (["D3", "F#3"], 2)]
    return mix(line(bpm, tune, "pulse", gain=0.5), line(bpm, chords, "saw", gain=0.35, release=0.2), march_drums(bpm, 4))


def shout(f0, f1, length, gain=1.0):
    """A guard's alarm: a barked, buzzing call, not a word."""
    return mix(tone(length, f0, f1, "saw", attack=0.01, release=0.9, vibrato=0.04, vib_rate=28, gain=gain),
               tone(length, f0 * 2.01, f1 * 2.01, "square", attack=0.01, release=1.0, gain=gain * 0.3),
               tone(length * 0.4, 1800, kind="noise", attack=0.002, release=2.0, gain=gain * 0.2))


def shot(low, high, length, gain=1.0):
    """A gun: a crack of noise over a falling thump."""
    return mix(tone(length, high, high * 0.3, "noise", attack=0.001, release=1.6, gain=gain),
               tone(length * 0.7, low * 2, low * 0.5, "sine", attack=0.001, release=1.3, gain=gain * 0.8))


def clank(f, length=0.2, gain=1.0):
    """Metal on metal: two inharmonic partials ringing down."""
    return mix(tone(length, f, kind="square", attack=0.001, release=2.0, gain=gain * 0.4),
               tone(length, f * 2.71, kind="tri", attack=0.001, release=2.6, gain=gain * 0.4),
               tone(length * 0.3, 3000, kind="noise", attack=0.001, release=2.0, gain=gain * 0.3))


def main():
    os.makedirs(OUT, exist_ok=True)
    for f in os.listdir(OUT):
        if f.endswith(".wav"):
            os.remove(os.path.join(OUT, f))

    # The weapons.
    write("Knife.wav", tone(0.14, 3000, 900, "noise", attack=0.03, release=1.4), 0.35)
    write("Pistol.wav", shot(120, 4000, 0.22), 0.55)
    write("MachineGun.wav", mix(shot(150, 4600, 0.1), tone(0.05, 700, 500, "square", release=1.5, gain=0.25)), 0.45)
    write("RotaryGun.wav", mix(shot(170, 5200, 0.07), tone(0.06, 1200, 900, "saw", release=1.5, gain=0.25)), 0.42)
    write("Empty.wav", tone(0.04, 1800, kind="square", release=1.5), 0.2)
    # Doors, walls and the lift.
    write("DoorOpen.wav", cat(mix(tone(0.55, 80, 100, "saw", attack=0.05, release=0.6, gain=0.5), tone(0.55, 700, 500, "noise", attack=0.05, release=0.7, gain=0.4)), clank(150, 0.12, 0.5)), 0.4)
    write("DoorClose.wav", cat(mix(tone(0.5, 100, 70, "saw", attack=0.05, release=0.6, gain=0.5), tone(0.5, 600, 400, "noise", attack=0.05, release=0.7, gain=0.4)), clank(110, 0.2, 0.8)), 0.4)
    write("Locked.wav", cat(clank(300, 0.08, 0.8), silence(0.05), clank(280, 0.1, 0.8)), 0.3)
    write("PushWall.wav", mix(tone(1.6, 50, 40, "saw", attack=0.1, release=0.3, gain=0.6), tone(1.6, 300, 200, "noise", attack=0.1, release=0.4, gain=0.6)), 0.5)
    write("Lift.wav", cat(clank(200, 0.15), mix(tone(1.6, 60, 120, "saw", attack=0.2, release=0.4, gain=0.5), tone(1.6, 500, 900, "noise", attack=0.2, release=0.6, gain=0.2))), 0.45)
    # Things picked up.
    write("Pickup.wav", cat(clank(600, 0.06, 0.6), clank(800, 0.08, 0.6)), 0.35)
    write("Treasure.wav", line(240, [("A5", 0.5), ("C#6", 0.5), ("E6", 0.5), ("A6", 1)], "pulse", gain=0.5, release=1.0), 0.3)
    write("Health.wav", line(200, [("D5", 0.5), ("F#5", 0.5), ("A5", 1)], "tri", gain=0.7), 0.35)
    write("Key.wav", line(180, [("A5", 0.5), ("E6", 0.5), ("A6", 0.5), ("C#7", 1.5)], "pulse", gain=0.5), 0.35)
    write("WeaponGet.wav", cat(clank(220, 0.15, 0.8), line(160, [("D5", 0.5), ("A5", 0.5), ("D6", 1.5)], "pulse", gain=0.5)), 0.4)
    write("ExtraLife.wav", line(200, [("D5", 0.5), ("F#5", 0.5), ("A5", 0.5), ("D6", 0.5), ("F#6", 0.5), ("A6", 2)], "pulse", gain=0.5), 0.4)
    write("Select.wav", tone(0.05, 900, 1200, "square", release=1.5), 0.25)
    # The garrison.
    write("SentryAlert.wav", shout(260, 200, 0.35), 0.4)
    write("IronAlert.wav", shout(150, 120, 0.45, 1.2), 0.45)
    write("OfficerAlert.wav", cat(shout(330, 360, 0.15), shout(330, 260, 0.2)), 0.4)
    write("BaronAlert.wav", mix(shout(90, 70, 1.0, 1.2), tone(1.0, 45, 40, "sine", attack=0.05, release=0.5, gain=0.8)), 0.55)
    write("HoundAlert.wav", cat(*[mix(tone(0.12, 520, 380, "saw", attack=0.005, release=1.2), tone(0.1, 1500, kind="noise", release=2, gain=0.3)) + silence(0.07) for _ in range(2)]), 0.4)
    write("EnemyShot.wav", shot(150, 3200, 0.2, 0.8), 0.45)
    write("Bite.wav", cat(tone(0.08, 400, 200, "saw", release=1.5), tone(0.1, 2000, kind="noise", release=2)), 0.4)
    write("EnemyHurt.wav", mix(tone(0.15, 300, 180, "saw", release=1.5, gain=0.6), tone(0.08, 2000, kind="noise", release=2, gain=0.3)), 0.35)
    write("EnemyDie.wav", mix(tone(0.7, 280, 70, "saw", attack=0.01, release=0.9, vibrato=0.05, vib_rate=12, gain=0.6), tone(0.3, 900, 300, "noise", release=1.5, gain=0.3)), 0.45)
    write("HoundDie.wav", cat(tone(0.15, 700, 500, "saw", release=1.0), tone(0.45, 500, 150, "saw", release=0.8, vibrato=0.06, vib_rate=15)), 0.4)
    write("BaronDie.wav", mix(tone(2.2, 160, 30, "saw", attack=0.01, release=0.6, vibrato=0.05, vib_rate=7, gain=0.7), tone(2.2, 80, 25, "square", release=0.6, gain=0.4), tone(1.0, 900, 150, "noise", release=1.0, gain=0.4)), 0.6)
    # You.
    write("PlayerHurt.wav", mix(tone(0.2, 240, 120, "tri", attack=0.002, release=1.2), tone(0.12, 1500, kind="noise", release=1.8, gain=0.4)), 0.45)
    write("PlayerDie.wav", mix(tone(1.4, 300, 50, "tri", attack=0.01, release=0.8), tone(1.4, 120, 40, "saw", release=1.0, gain=0.4)), 0.5)
    write("Tally.wav", cat(*[tone(0.05, 1500 + i * 100, kind="pulse", release=0.8, gain=0.5) for i in range(12)], line(160, [("D5", 0.5), ("F#5", 0.5), ("A5", 0.5), ("D6", 1.5)], "pulse")), 0.35)
    # The music.
    write("GameOverTune.wav", mix(line(80, [("A4", 1), ("G4", 1), ("F4", 1), ("E4", 1), (["D4", "F4"], 3)], "tri", gain=0.6),
                                  line(80, [("D2", 2), ("Bb1", 2), ("A1", 3)], "saw", gain=0.3)), 0.4)
    write("VictoryTune.wav", mix(line(120, [("D5", 0.5), ("D5", 0.5), ("D5", 0.5), ("A5", 1.5), ("G5", 0.5), ("F#5", 0.5), ("E5", 0.5), (["D5", "F#5", "A5"], 3)], "pulse"),
                                 line(120, [("D3", 1), ("A2", 1), ("D3", 1), ("A2", 1), ("D3", 3)], "tri")), 0.45)
    write("LevelTune.wav", level_music(), 0.3)
    write("BossTune.wav", boss_music(), 0.3)
    write("TitleTune.wav", cat(title_tune(), silence(0.5)), 0.32)


if __name__ == "__main__":
    main()
