"""Render the original M01 audio bank as deterministic mono PCM assets."""
from array import array
from math import exp, sin, tau, tanh
from pathlib import Path
from random import Random
import sys
import wave

RATE = 32000
OUTPUT = Path(__file__).resolve().parents[1] / "Assets" / "_Project" / "Art" / "Audio"


def render(name, seconds, peak, sample):
    frames = [sample(index / RATE, index) for index in range(round(seconds * RATE))]
    scale = peak / max(max(abs(value) for value in frames), 1e-9)
    pcm = array("h", (round(value * scale * 32767) for value in frames))
    if sys.byteorder != "little":
        pcm.byteswap()
    with wave.open(str(OUTPUT / (name + ".wav")), "wb") as clip:
        clip.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        clip.writeframes(pcm.tobytes())


def foley(name, seconds, peak, seed, body_hz, body, noise, decay, brightness, ticks=()):
    random = Random(seed)
    previous, low = 0.0, 0.0

    def sample(time, _):
        nonlocal previous, low
        raw = random.uniform(-1, 1)
        low += brightness * (raw - low)
        high = raw - previous
        previous = raw
        envelope = min(time * 750, 1.0) * exp(-time * decay)
        value = (body * sin(tau * body_hz * time * (1 - time * 0.9)) + noise * low) * envelope
        for start, amount in ticks:
            local = time - start
            if local >= 0:
                value += amount * exp(-local * 95) * (0.6 * high + sin(tau * body_hz * 4.1 * local))
        return value * min((seconds - time) * 110, 1.0)

    render(name, seconds, peak, sample)


def gun(name, seed, body_hz, length, attack, peak):
    random = Random(seed)
    slow = 0.0

    def sample(time, _):
        nonlocal slow
        raw = random.uniform(-1, 1)
        slow += 0.12 * (raw - slow)
        muzzle = min(time * 1700, 1.0) * exp(-time * attack)
        bass = sin(tau * body_hz * time * (1 - 0.6 * time)) * exp(-time * 27) * 0.36
        reflections = 0.0
        for delay, gain in ((0.026, 0.31), (0.062, 0.14), (0.109, 0.06)):
            if time > delay:
                reflections += gain * exp(-(time - delay) * 55) * slow
        return tanh((raw * 0.7 + slow * 0.4) * muzzle * 2 + bass + reflections) * min((length - time) * 95, 1.0)

    render(name, length, peak, sample)


def ambience(name, length, seed, fundamental, peak, tonal_amount):
    random = Random(seed)
    harmonics = [(round(random.uniform(1, 130) * length) / length,
                  random.uniform(0, tau), random.uniform(0.02, 0.40)) for _ in range(16)]

    def sample(time, _):
        modulation = 0.72 + 0.16 * sin(tau * time / length * 3) + 0.09 * sin(tau * time / length * 7)
        bed = sum(gain * sin(tau * frequency * time + phase) for frequency, phase, gain in harmonics)
        tone = sin(tau * fundamental * time) * 0.68 + sin(tau * fundamental * 2 * time) * 0.18
        return modulation * (bed * 0.6 + tone * tonal_amount)

    render(name, length, peak, sample)


def cue(name, notes, length, peak):
    def sample(time, _):
        output = 0.0
        for start, hz, strength in notes:
            t = time - start
            if t >= 0:
                output += (sin(tau * hz * t) + 0.23 * sin(tau * hz * 2.005 * t)) * min(t * 130, 1) * exp(-t * 7) * strength
        return output * min((length - time) * 35, 1.0)
    render(name, length, peak, sample)


if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    for variation in range(3):
        foley(f"StepConcrete{variation + 1}", 0.23, 0.50, 71 + variation, 92 + 11 * variation, .65, .7, 23, .16,
              ((.015, .56), (.05, .22)))
        foley(f"StepGrass{variation + 1}", 0.24, 0.43, 83 + variation, 60 + 13 * variation, .32, .9, 18, .54,
              ((.031, .21), (.078, .19), (.124, .10)))
        foley(f"StepMetal{variation + 1}", 0.31, 0.51, 94 + variation, 147 + 27 * variation, .6, .77, 21, .34,
              ((.005, .65), (.034, .38), (.114, .12)))
    foley("DoorQuiet", .38, .58, 150, 111, .42, .5, 14, .13, ((.06, .3), (.23, .24)))
    foley("DoorFast", .42, .72, 151, 83, .68, .8, 12, .22, ((.016, .55), (.115, .65), (.25, .14)))
    gun("Breach", 200, 58, 0.52, 24, 0.88)
    gun("GunSuppressed", 212, 134, .23, 64, .53)
    gun("GunSMG", 213, 92, .31, 46, .80)
    gun("GunCarbine", 214, 72, .42, 31, .89)
    foley("Impact", .23, .55, 215, 177, .35, .8, 30, .54, ((.018, .36), (.052, .12)))
    foley("Body", .35, .53, 216, 67, .9, .46, 18, .14, ((.045, .31),))
    ambience("HarborWind", 8, 448, 51, .48, .18)
    ambience("Generator", 8, 443, 49, .41, 2)
    ambience("WarehouseHum", 8, 444, 76, .33, .85)
    ambience("InfiltrationDrone", 12, 449, 55, .42, 1.0)
    cue("Alert1", [(0, 294, 1), (.18, 311, .45)], .69, .59)
    cue("Alert2", [(0, 220, 1), (.14, 294, .8), (.3, 349, .65)], .89, .72)
    cue("Alert3", [(0, 176, 1), (.12, 185, .85), (.24, 220, .9), (.38, 247, .8)], 1.04, .83)
    cue("MenuClick", [(0, 633, .8), (.035, 822, .34)], .15, .38)
