from array import array
from math import exp, pi, sin
from pathlib import Path
import wave


SAMPLE_RATE = 22050
OUTPUT = Path(__file__).resolve().parents[1] / "Assets" / "_Game" / "Resources" / "Audio"
TAU = 2.0 * pi


def write_wav(name, samples):
    peak = max((abs(value) for value in samples), default=0.0)
    gain = 0.88 / peak if peak > 0 else 1.0
    pcm = array("h", (int(max(-1.0, min(1.0, value * gain)) * 32767) for value in samples))
    with wave.open(str(OUTPUT / name), "wb") as target:
        target.setnchannels(1)
        target.setsampwidth(2)
        target.setframerate(SAMPLE_RATE)
        target.writeframes(pcm.tobytes())


def clip(duration, synth):
    return [synth(index / SAMPLE_RATE) for index in range(int(duration * SAMPLE_RATE))]


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)

    def ui_confirm(t):
        if t > 0.085:
            return 0.0
        sweep = sin(TAU * (980.0 + 5200.0 * t) * t) * exp(-t * 44.0)
        overtone = sin(TAU * 2600.0 * t) * exp(-t * 90.0) * 0.18
        return (sweep + overtone) * 0.42

    def warning(t):
        value = 0.0
        for start, frequency in ((0.0, 620.0), (0.105, 880.0)):
            age = t - start
            if 0.0 <= age < 0.095:
                value += sin(TAU * frequency * age) * exp(-age * 20.0) * 0.35
        return value

    def spawn(t):
        rise = sin(TAU * (140.0 + 1150.0 * t) * t) * exp(-t * 7.5)
        shimmer = sin(TAU * 1680.0 * t) * exp(-t * 13.0) * 0.18
        gate = 0.68 + 0.32 * sin(TAU * 17.0 * t)
        return (rise * 0.42 + shimmer) * gate

    def countershift(t):
        bass = sin(TAU * (118.0 - 42.0 * t) * t) * exp(-t * 12.0) * 0.52
        rising = sin(TAU * (310.0 + 1750.0 * t) * t) * exp(-t * 5.2) * 0.36
        crack = sin(TAU * 2200.0 * t) * exp(-t * 65.0) * 0.2 if t < 0.12 else 0.0
        return bass + rising + crack

    write_wav("SFX_UIConfirm.wav", clip(0.1, ui_confirm))
    write_wav("SFX_Warning.wav", clip(0.22, warning))
    write_wav("SFX_Spawn.wav", clip(0.32, spawn))
    write_wav("SFX_Countershift.wav", clip(0.46, countershift))


if __name__ == "__main__":
    main()
