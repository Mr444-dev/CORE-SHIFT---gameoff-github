from array import array
from math import exp, pi, sin
from pathlib import Path
import wave


SAMPLE_RATE = 22050
ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "Assets" / "_Game" / "Resources" / "Audio"
TAU = 2.0 * pi


def write_wav(path: Path, samples, channels: int = 1) -> None:
    peak = max((abs(value) for frame in samples for value in (frame if isinstance(frame, tuple) else (frame,))), default=0.0)
    gain = min(1.0, 0.82 / peak) if peak > 0.0 else 1.0
    pcm = array("h")
    for frame in samples:
        values = frame if isinstance(frame, tuple) else (frame,)
        for value in values:
            pcm.append(int(max(-1.0, min(1.0, value * gain)) * 32767))

    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as output:
        output.setnchannels(channels)
        output.setsampwidth(2)
        output.setframerate(SAMPLE_RATE)
        output.writeframes(pcm.tobytes())


def make_music():
    duration = 32.0
    count = int(duration * SAMPLE_RATE)
    chords = (
        (146.83, 174.61, 220.00, 261.63),
        (116.54, 146.83, 174.61, 220.00),
        (174.61, 220.00, 261.63, 349.23),
        (130.81, 164.81, 196.00, 261.63),
    )
    roots = (73.42, 58.27, 87.31, 65.41)
    frames = []

    for index in range(count):
        time = index / SAMPLE_RATE
        bar = int(time / 2.0) % len(chords)
        beat_time = time % 0.5
        chord = chords[bar]

        pad = 0.0
        for note_index, frequency in enumerate(chord):
            phase_offset = note_index * 0.31
            fundamental = sin(TAU * frequency * time + phase_offset)
            octave = sin(TAU * frequency * 2.0 * time + phase_offset * 0.7) * 0.12
            pad += (fundamental + octave) * 0.018
        pad *= 0.82 + 0.18 * sin(TAU * 0.11 * time)

        bass = sin(TAU * roots[bar] * time) * 0.035
        kick = 0.0
        if beat_time < 0.18:
            kick_frequency = 88.0 * exp(-beat_time * 22.0) + 38.0
            kick = sin(TAU * kick_frequency * beat_time) * exp(-beat_time * 24.0) * 0.19

        tick = 0.0
        if beat_time < 0.014:
            tick = sin(TAU * 2300.0 * beat_time) * exp(-beat_time * 250.0) * 0.022

        pluck_time = time % 0.5
        pluck = sin(TAU * chord[3] * time) * exp(-pluck_time * 11.0) * 0.025
        center = pad + bass + kick + tick + pluck
        stereo_width = sin(TAU * 0.035 * time) * pad * 0.08
        frames.append((center - stereo_width, center + stereo_width))

    # Crossfade the final 180 ms into the first 180 ms to avoid a loop click.
    crossfade_count = int(0.18 * SAMPLE_RATE)
    start = count - crossfade_count
    for offset in range(crossfade_count):
        blend = offset / max(1, crossfade_count - 1)
        tail = frames[start + offset]
        head = frames[offset]
        frames[start + offset] = (
            tail[0] * (1.0 - blend) + head[0] * blend,
            tail[1] * (1.0 - blend) + head[1] * blend,
        )

    return frames


def make_clip(duration: float, function):
    count = int(duration * SAMPLE_RATE)
    return [function(index / SAMPLE_RATE) for index in range(count)]


def main() -> None:
    OUTPUT.mkdir(parents=True, exist_ok=True)
    write_wav(OUTPUT / "Music_ArenaLoop.wav", make_music(), channels=2)

    write_wav(
        OUTPUT / "SFX_LightShot.wav",
        make_clip(0.100, lambda t: (
            sin(TAU * (1280.0 - 6200.0 * t) * t) * exp(-t * 31.0) * min(1.0, t * 240.0)
            + (sin(TAU * 3100.0 * t) * exp(-t * 360.0) * 0.11 if t < 0.018 else 0.0)
        ) * 0.52),
    )

    def heavy_shot(t: float) -> float:
        body_frequency = 175.0 * exp(-t * 5.2) + 72.0
        body = sin(TAU * body_frequency * t) * exp(-t * 18.0) * 0.48
        attack = 0.0
        for partial in (0.0, 0.010, 0.020):
            age = t - partial
            if 0.0 <= age < 0.035:
                attack += sin(TAU * (680.0 - age * 3900.0) * age) * exp(-age * 90.0) * 0.09
        return (body + attack) * 0.48

    write_wav(OUTPUT / "SFX_HeavyShot.wav", make_clip(0.160, heavy_shot))

    def transfer(t: float) -> float:
        lock = 0.0
        if t < 0.022:
            lock = sin(TAU * 2400.0 * t) * exp(-t * 230.0) * 0.20
        glide_time = max(0.0, t - 0.020)
        glide = sin(TAU * (430.0 + 5150.0 * glide_time) * glide_time) * exp(-glide_time * 19.0) * 0.33
        click = sin(TAU * 1180.0 * (t - 0.095)) * exp(-max(0.0, t - 0.095) * 230.0) * 0.08 if t >= 0.095 else 0.0
        return (lock + glide + click) * 0.50

    write_wav(OUTPUT / "SFX_Transfer.wav", make_clip(0.120, transfer))

    def impact(t: float) -> float:
        noise = sin(TAU * 3171.0 * t) * sin(TAU * 1933.0 * t * 1.17)
        tap = sin(TAU * (760.0 - 950.0 * t) * t)
        return (noise * exp(-t * 95.0) * 0.20 + tap * exp(-t * 49.0) * 0.32) * 0.50

    write_wav(OUTPUT / "SFX_Impact.wav", make_clip(0.090, impact))

    def low_energy(t: float) -> float:
        first = sin(TAU * (510.0 - 380.0 * t) * t) * exp(-max(0.0, t - 0.04) * 11.0) if t < 0.115 else 0.0
        second_time = t - 0.145
        second = sin(TAU * (390.0 - 300.0 * second_time) * second_time) * exp(-max(0.0, second_time - 0.025) * 10.0) if second_time >= 0.0 else 0.0
        return (first + second) * 0.30

    write_wav(OUTPUT / "SFX_LowEnergy.wav", make_clip(0.260, low_energy))

    end_notes = (587.33, 739.99, 880.00, 1174.66)

    def round_end(t: float) -> float:
        result = 0.0
        for note_index, frequency in enumerate(end_notes):
            note_start = note_index * 0.080
            age = t - note_start
            if 0.0 <= age < 0.27:
                envelope = min(1.0, age * 90.0) * exp(-age * 7.0)
                result += sin(TAU * frequency * age) * envelope * 0.17
        return result * 0.56

    write_wav(OUTPUT / "SFX_RoundEnd.wav", make_clip(0.480, round_end))


if __name__ == "__main__":
    main()
