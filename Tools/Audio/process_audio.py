# BB-3: builds every processed sound in Assets/_Project/Audio/Processed/ from the free packs, so each clip can be
# rebuilt. Runs inside Blender's Python (numpy and the `aud` module ship with Blender; nothing is installed):
#
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --python Tools/Audio/process_audio.py
#       -- --manifest Tools/Audio/manifest.json --out Assets/_Project/Audio/Processed [--only <text>] [--report <file>]
#
# The manifest lists, per output clip: its kind (which sets the loudness target), its layers (a source file or a
# small synthesiser, a trim, processing steps, where it starts and how loud), steps for the whole mix, and for a
# loop its length and crossfade. See Tools/Audio/README.md.
#
# Loudness: an ITU-R BS.1770-4 style integrated measure written here in numpy (K-weighting, 400 ms blocks with 75 %
# overlap, the -70 LUFS absolute gate and the -10 LU relative gate). Clips shorter than one block are measured
# ungated over their whole length. This is NOT ffmpeg's loudnorm (no EBU R128 dynamics processing, no look-ahead
# limiter of its kind): each clip gets one gain, and where that gain would push a peak past the ceiling a simple
# look-ahead limiter written here takes at most a few dB off the peaks ("maxLimit" in the manifest). A clip that is
# still short of its target after that stays short: the peak rule wins. last-run.json has what each clip reached.

import json
import math
import os
import sys

import aud
import numpy as np

WORK_RATE = 44100


# ---------------------------------------------------------------------------------------------------------------
# Reading and writing
# ---------------------------------------------------------------------------------------------------------------

def load(path, rate):
    """A file as float32 [samples, channels] at `rate`."""
    sound = aud.Sound(path)
    if int(sound.specs[0]) != int(rate):
        sound = sound.resample(rate, 3)
    return np.array(sound.data(), dtype=np.float32)


def write(path, data, rate, bitrate):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    data = np.ascontiguousarray(data, dtype=np.float32)
    aud.Sound.buffer(data, rate).write(path, rate, data.shape[1], aud.FORMAT_FLOAT32, aud.CONTAINER_OGG,
                                      aud.CODEC_VORBIS, bitrate, 16384)


def to_channels(data, channels):
    if data.shape[1] == channels:
        return data
    if channels == 1:
        return data.mean(axis=1, keepdims=True).astype(np.float32)
    return np.repeat(data[:, :1], channels, axis=1)


# ---------------------------------------------------------------------------------------------------------------
# Loudness (BS.1770-4 style) and peaks
# ---------------------------------------------------------------------------------------------------------------

def k_weighting(rate):
    """The two K-weighting biquads for this sample rate (the standard gives them at 48 kHz)."""
    f0, gain_db, q = 1681.974450955533, 3.999843853973347, 0.7071752369554196
    k = math.tan(math.pi * f0 / rate)
    vh = 10 ** (gain_db / 20.0)
    vb = vh ** 0.4996667741545416
    a0 = 1.0 + k / q + k * k
    shelf_b = [(vh + vb * k / q + k * k) / a0, 2.0 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0]
    shelf_a = [1.0, 2.0 * (k * k - 1.0) / a0, (1.0 - k / q + k * k) / a0]
    f0, q = 38.13547087602444, 0.5003270373238773
    k = math.tan(math.pi * f0 / rate)
    a0 = 1.0 + k / q + k * k
    high_b = [1.0, -2.0, 1.0]
    high_a = [1.0, 2.0 * (k * k - 1.0) / a0, (1.0 - k / q + k * k) / a0]
    return (shelf_b, shelf_a), (high_b, high_a)


def loudness(data, rate):
    """(LUFS, method). Gated when the clip holds at least one 400 ms block, else ungated over the whole clip."""
    if len(data) == 0:
        return -120.0, "empty"
    (sb, sa), (hb, ha) = k_weighting(rate)
    weighted = np.array(aud.Sound.buffer(np.ascontiguousarray(data, dtype=np.float32), rate).filter(sb, sa).filter(hb, ha).data(), dtype=np.float64)
    n = min(len(weighted), len(data))
    weighted = weighted[:n]
    block = int(round(0.4 * rate))
    hop = block // 4
    if n < block:
        z = float((weighted ** 2).mean(axis=0).sum())
        return (-0.691 + 10.0 * math.log10(z)) if z > 0 else -120.0, "ungated (shorter than 400 ms)"
    squares = (weighted ** 2).sum(axis=1)
    cumulative = np.concatenate(([0.0], np.cumsum(squares)))
    starts = np.arange(0, n - block + 1, hop)
    z = (cumulative[starts + block] - cumulative[starts]) / block
    with np.errstate(divide="ignore"):
        block_loudness = -0.691 + 10.0 * np.log10(np.maximum(z, 1e-12))
    kept = z[block_loudness > -70.0]
    if len(kept) == 0:
        return -120.0, "gated (all below -70)"
    relative = -0.691 + 10.0 * math.log10(kept.mean()) - 10.0
    kept = z[(block_loudness > -70.0) & (block_loudness > relative)]
    if len(kept) == 0:
        return -120.0, "gated"
    return -0.691 + 10.0 * math.log10(kept.mean()), "gated"


def true_peak_db(data):
    """Peak in dBFS, with a 4x oversampled estimate of what lies between the samples."""
    if len(data) == 0:
        return -120.0
    peak = float(np.abs(data).max())
    chunk = 1 << 16
    for channel in range(data.shape[1]):
        column = data[:, channel].astype(np.float64)
        for start in range(0, len(column), chunk):
            part = column[start:start + chunk]
            if float(np.abs(part).max()) < peak * 0.7:
                continue  # can't hold the peak
            padded = np.zeros(chunk)
            padded[:len(part)] = part
            spectrum = np.fft.rfft(padded)
            over = np.fft.irfft(spectrum, chunk * 4) * 4.0
            peak = max(peak, float(np.abs(over[:len(part) * 4]).max()))
    return 20.0 * math.log10(max(peak, 1e-9))


def sliding_max(values, window):
    """The largest value in a window centred on each sample (window is odd)."""
    half = window // 2
    padded = np.concatenate([np.zeros(half), values, np.zeros(half)])
    current, size = padded, 1
    while size * 2 <= window:
        current = np.maximum(current[:-size], current[size:])
        size *= 2
    n = len(values)
    return np.maximum(current[:n], current[window - size:window - size + n])


def limit(data, ceiling_db, lookahead=0.004):
    """A look-ahead peak limiter: the gain dips smoothly around each peak that would pass the ceiling."""
    ceiling = db(ceiling_db)
    level = np.abs(data).max(axis=1).astype(np.float64)
    if len(level) == 0 or level.max() <= ceiling:
        return data
    half = max(1, int(lookahead * WORK_RATE))
    smooth = 2 * half + 1
    envelope = sliding_max(level, 2 * smooth + 1)
    gain = np.minimum(1.0, ceiling / np.maximum(envelope, 1e-9))
    padded = np.concatenate([np.full(half, gain[0]), gain, np.full(half, gain[-1])])
    total = np.concatenate(([0.0], np.cumsum(padded)))
    gain = (total[smooth:] - total[:-smooth]) / smooth
    return (data * gain[:, None]).astype(np.float32)


# ---------------------------------------------------------------------------------------------------------------
# Processing steps: each takes and returns float32 [samples, channels] at WORK_RATE
# ---------------------------------------------------------------------------------------------------------------

def db(value):
    return 10 ** (value / 20.0)


def step_gain(data, amount):
    return data * db(amount)


def step_speed(data, factor):
    """Plays faster (and higher) or slower (and lower), like a tape: 0.5 is an octave down at half speed."""
    n = max(1, int(round(len(data) / factor)))
    where = np.linspace(0, len(data) - 1, n)
    base = np.arange(len(data))
    return np.stack([np.interp(where, base, data[:, c]) for c in range(data.shape[1])], axis=1).astype(np.float32)


def step_reverse(data):
    return data[::-1].copy()


def spectrum_filter(data, shape):
    n = len(data)
    size = 1 << int(math.ceil(math.log2(max(n, 2))))
    freqs = np.fft.rfftfreq(size, 1.0 / WORK_RATE)
    gain = shape(freqs)
    out = np.empty_like(data)
    for c in range(data.shape[1]):
        padded = np.zeros(size)
        padded[:n] = data[:, c]
        out[:, c] = np.fft.irfft(np.fft.rfft(padded) * gain, size)[:n]
    return out


def step_lowpass(data, hz, order=2):
    return spectrum_filter(data, lambda f: 1.0 / np.sqrt(1.0 + (f / hz) ** (2 * order)))


def step_highpass(data, hz, order=2):
    return spectrum_filter(data, lambda f: 1.0 / np.sqrt(1.0 + (hz / np.maximum(f, 1e-3)) ** (2 * order)))


def step_fade_in(data, seconds):
    n = min(len(data), int(seconds * WORK_RATE))
    if n > 0:
        data = data.copy()
        data[:n] *= np.linspace(0.0, 1.0, n, dtype=np.float32)[:, None] ** 2
    return data


def step_fade_out(data, seconds):
    n = min(len(data), int(seconds * WORK_RATE))
    if n > 0:
        data = data.copy()
        data[-n:] *= np.linspace(1.0, 0.0, n, dtype=np.float32)[:, None] ** 2
    return data


def step_trim_silence(data, threshold_db=-50.0):
    level = np.abs(data).max(axis=1)
    loud = np.nonzero(level > db(threshold_db))[0]
    if len(loud) == 0:
        return data
    start = max(0, loud[0] - int(0.005 * WORK_RATE))
    end = min(len(data), loud[-1] + int(0.03 * WORK_RATE))
    return data[start:end]


def step_pad(data, seconds):
    return np.concatenate([data, np.zeros((int(seconds * WORK_RATE), data.shape[1]), dtype=np.float32)])


def step_reverb(data, decay=2.0, mix=0.4, seed=1, tone=4000.0, predelay=0.02, tail=None):
    """A plain 'stone room': the sound convolved with decaying noise. `decay` is seconds to fall 60 dB."""
    rng = np.random.default_rng(seed)
    tail = decay if tail is None else tail
    length = int(decay * WORK_RATE)
    t = np.arange(length) / WORK_RATE
    out_len = len(data) + int(tail * WORK_RATE)
    size = 1 << int(math.ceil(math.log2(len(data) + length + int(predelay * WORK_RATE) + 1)))
    wet = np.zeros((out_len, data.shape[1]), dtype=np.float32)
    freqs = np.fft.rfftfreq(size, 1.0 / WORK_RATE)
    darken = 1.0 / np.sqrt(1.0 + (freqs / tone) ** 4)
    for c in range(data.shape[1]):
        impulse = rng.standard_normal(length) * np.exp(-6.908 * t / decay)
        padded_impulse = np.zeros(size)
        start = int(predelay * WORK_RATE)
        padded_impulse[start:start + length] = impulse / math.sqrt(max(1.0, (impulse ** 2).sum()))
        padded = np.zeros(size)
        padded[:len(data)] = data[:, c]
        result = np.fft.irfft(np.fft.rfft(padded) * np.fft.rfft(padded_impulse) * darken, size)
        wet[:, c] = result[:out_len]
    dry = np.zeros_like(wet)
    dry[:len(data)] = data
    return (dry * (1.0 - mix) + wet * mix).astype(np.float32)


def step_envelope(data, attack=0.01, decay=0.5):
    """Shapes a burst: a quick rise, then an exponential fall (decay = seconds to fall 60 dB)."""
    t = np.arange(len(data)) / WORK_RATE
    shape = np.minimum(1.0, t / max(attack, 1e-4)) * np.exp(-6.908 * np.maximum(0.0, t - attack) / decay)
    return (data * shape[:, None]).astype(np.float32)


def step_tremolo(data, hz=6.0, depth=0.5):
    t = np.arange(len(data)) / WORK_RATE
    return (data * (1.0 - depth * 0.5 * (1.0 + np.sin(2 * np.pi * hz * t)))[:, None]).astype(np.float32)


STEPS = {
    "gain": step_gain, "speed": step_speed, "reverse": step_reverse, "lowpass": step_lowpass,
    "highpass": step_highpass, "fade_in": step_fade_in, "fade_out": step_fade_out,
    "trim_silence": step_trim_silence, "pad": step_pad, "reverb": step_reverb, "envelope": step_envelope,
    "tremolo": step_tremolo,
}


def apply_steps(data, steps):
    for step in steps or []:
        name, args = step[0], step[1:]
        if args and isinstance(args[-1], dict):
            data = STEPS[name](data, *args[:-1], **args[-1])
        else:
            data = STEPS[name](data, *args)
    return data


# ---------------------------------------------------------------------------------------------------------------
# Small synthesisers, for the sounds no free pack had (wind, a hum): our own work, no licence needed
# ---------------------------------------------------------------------------------------------------------------

def synth(spec, channels):
    kind = spec["type"]
    seconds = spec["seconds"]
    n = int(seconds * WORK_RATE)
    rng = np.random.default_rng(spec.get("seed", 1))
    t = np.arange(n) / WORK_RATE
    if kind == "noise":
        # Band-limited noise whose level and colour drift slowly: wind, a draught, breath.
        out = np.zeros((n, channels), dtype=np.float32)
        low, high = spec.get("band", [200.0, 2000.0])
        for c in range(channels):
            raw = rng.standard_normal(n)
            column = raw.reshape(-1, 1).astype(np.float32)
            column = step_highpass(step_lowpass(column, high), low)[:, 0]
            swell = np.zeros(n)
            for i in range(spec.get("swells", 4)):
                rate = spec.get("swell_hz", 0.1) * (0.6 + 0.8 * rng.random())
                swell += np.sin(2 * np.pi * rate * t + rng.random() * 6.283)
            swell = 0.5 + 0.5 * swell / max(1, spec.get("swells", 4))
            depth = spec.get("depth", 0.7)
            out[:, c] = column * ((1.0 - depth) + depth * swell)
        return out
    if kind == "tones":
        # Steady sine partials with a slow beat between them: a hum.
        mono = np.zeros(n)
        for partial in spec["partials"]:
            hz, level = partial[0], partial[1]
            wobble = 1.0 + 0.002 * np.sin(2 * np.pi * 0.07 * t + rng.random() * 6.283)
            mono += db(level) * np.sin(2 * np.pi * hz * t * wobble + rng.random() * 6.283)
        out = np.repeat(mono.reshape(-1, 1), channels, axis=1).astype(np.float32)
        return out
    raise ValueError("unknown synth type " + kind)


# ---------------------------------------------------------------------------------------------------------------
# Building one clip
# ---------------------------------------------------------------------------------------------------------------

def resolve(src, roots):
    root, _, rest = src.partition(":")
    if root not in roots:
        raise ValueError(f"unknown root '{root}' in {src}")
    return os.path.join(roots[root], rest)


def layer_audio(layer, roots, channels, cache):
    if "synth" in layer:
        data = synth(layer["synth"], channels)
    else:
        path = resolve(layer["src"], roots)
        if path not in cache:
            cache[path] = load(path, WORK_RATE)
        data = to_channels(cache[path], channels)
        if "trim" in layer:
            start, end = layer["trim"]
            data = data[int(start * WORK_RATE):int(end * WORK_RATE)]
    data = apply_steps(data.astype(np.float32), layer.get("steps"))
    # Layers come from packs recorded at very different levels: set each one's own level first, so the gains in
    # the manifest mean what they say. "level" is a loudness (LUFS) for beds, "peak" a peak (dBFS) for one-shots.
    if "level" in layer:
        measured, _ = loudness(data, WORK_RATE)
        if measured > -100.0:
            data = data * db(layer["level"] - measured)
    elif "peak" in layer:
        top = float(np.abs(data).max()) if len(data) else 0.0
        if top > 0.0:
            data = data * (db(layer["peak"]) / top)
    return data * db(layer.get("gain", 0.0))


def place(mix, data, at):
    start = int(at * WORK_RATE)
    if start >= len(mix):
        return mix
    end = min(len(mix), start + len(data))
    mix[start:end] += data[:end - start]
    return mix


def build(clip, roots, cache):
    channels = clip.get("channels", 1)
    layers = []
    total = 0
    for layer in clip["layers"]:
        data = layer_audio(layer, roots, channels, cache)
        times = []
        if "scatter" in layer:
            # Many copies at random moments (drips in a mine, hammer blows): fixed by the seed, so a rebuild matches.
            s = layer["scatter"]
            rng = np.random.default_rng(s.get("seed", 7))
            for _ in range(s["count"]):
                at = s.get("from", 0.0) + rng.random() * (s["over"] - s.get("from", 0.0))
                speed = s.get("speed", [1.0, 1.0])
                gain = s.get("gain", [0.0, 0.0])
                copy = step_speed(data, speed[0] + rng.random() * (speed[1] - speed[0])) if speed[0] != speed[1] else data
                times.append((at, copy * db(gain[0] + rng.random() * (gain[1] - gain[0]))))
        elif "repeat" in layer:
            # A fixed rhythm: [[time, gain dB], ...], repeated every `every` seconds across the clip.
            r = layer["repeat"]
            length = clip.get("length", 0) + clip.get("loop", 0)
            cycle = 0.0
            while cycle < max(length, r["every"]):
                for at, gain in r["hits"]:
                    times.append((cycle + at, data * db(gain)))
                cycle += r["every"]
        else:
            times.append((layer.get("at", 0.0), data))
        for at, copy in times:
            layers.append((at, copy))
            total = max(total, int(at * WORK_RATE) + len(copy))

    if "length" in clip:
        total = int((clip["length"] + clip.get("loop", 0.0)) * WORK_RATE)
    mix = np.zeros((total, channels), dtype=np.float32)
    for at, copy in layers:
        mix = place(mix, copy, at)
    mix = apply_steps(mix, clip.get("steps"))

    cross = int(clip.get("loop", 0.0) * WORK_RATE)
    if cross > 0:
        # A seamless loop: the stretch past the loop's end is folded onto its start with an equal-power crossfade,
        # so the last sample runs on into the first.
        length = int(clip["length"] * WORK_RATE)
        mix = mix[:length + cross]
        if len(mix) < length + cross:
            mix = np.concatenate([mix, np.zeros((length + cross - len(mix), channels), dtype=np.float32)])
        ramp = np.linspace(0.0, 1.0, cross, dtype=np.float32)[:, None]
        head = mix[:cross] * np.sin(ramp * math.pi / 2) + mix[length:length + cross] * np.cos(ramp * math.pi / 2)
        mix = np.concatenate([head, mix[cross:length]])
    else:
        # A one-shot never starts or stops with a click.
        mix = step_fade_out(step_fade_in(mix, 0.002), min(0.02, len(mix) / WORK_RATE / 4))
    return mix


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    args = dict(zip(argv[::2], argv[1::2]))
    manifest_path = args.get("--manifest", "Tools/Audio/manifest.json")
    out_root = args.get("--out", "Assets/_Project/Audio/Processed")
    only = args.get("--only")
    with open(manifest_path, "r", encoding="utf-8") as handle:
        manifest = json.load(handle)
    roots = dict(manifest["roots"])
    for key in list(roots):
        override = args.get("--root-" + key)
        if override:
            roots[key] = override
    targets = manifest["targets"]
    ceiling = manifest.get("peak", -1.0)
    report = []
    cache = {}
    failed = 0
    for clip in manifest["clips"]:
        if only and only not in clip["out"]:
            continue
        try:
            rate = clip.get("rate", WORK_RATE)
            mix = build(clip, roots, cache)
            if rate != WORK_RATE:
                mix = np.array(aud.Sound.buffer(np.ascontiguousarray(mix), WORK_RATE).resample(rate, 3).data(), dtype=np.float32)
            target = clip.get("lufs", targets[clip["kind"]])
            measured, method = loudness(mix, rate)
            gain = target - measured
            peak = true_peak_db(mix)
            limited = False
            limiter_db = 0.0
            if peak + gain > ceiling - 0.3:
                # A plain gain would push the peak past the ceiling. A look-ahead limiter may take a few dB off the
                # peaks (never more than "maxLimit"); whatever is still missing is left missing: the peak rule wins.
                limited = True
                allowed = clip.get("maxLimit", manifest.get("maxLimit", {}).get(clip["kind"], 6.0))
                for _ in range(4):
                    over = peak + gain - (ceiling - 0.3)
                    if over > allowed:
                        gain -= over - allowed
                    trial = limit(mix * db(gain), ceiling - 0.3)
                    after, _ = loudness(trial, rate)
                    if after >= target - 0.3 or over >= allowed - 0.01:
                        break
                    gain += min(target - after, allowed - over)
                limiter_db = max(0.0, peak + gain - (ceiling - 0.3))
                mix = limit(mix * db(gain), ceiling - 0.3)
            else:
                mix = mix * db(gain)
            path = os.path.join(out_root, clip["out"])
            bitrate = clip.get("bitrate", 96000)
            written = None
            for _ in range(4):
                write(path, mix, rate, bitrate)
                written = load(path, rate)
                over = true_peak_db(written) - ceiling
                if over <= 0.0:
                    break
                mix = mix * db(-over - 0.2)  # the encoder moved a peak past the ceiling: turn down and write again
                limited = True
            final, method = loudness(written, rate)
            entry = {
                "out": clip["out"], "kind": clip["kind"], "seconds": round(len(written) / rate, 2),
                "channels": int(written.shape[1]), "rate": rate, "targetLufs": target, "lufs": round(final, 1),
                "truePeakDb": round(true_peak_db(written), 1), "method": method, "peakLimited": limited, "limiterDb": round(limiter_db, 1),
                "bytes": os.path.getsize(path),
            }
            report.append(entry)
            print("OK  {out:42s} {seconds:6.2f}s  {lufs:6.1f} LUFS (target {targetLufs})  peak {truePeakDb:5.1f}  {bytes:7d} B{flag}".format(
                flag=("  [limiter %.1f dB]" % limiter_db) if limited else "", **entry))
        except Exception as error:  # keep going: one bad source shouldn't stop the rest
            failed += 1
            print("FAIL " + clip["out"] + ": " + repr(error))
    report_path = args.get("--report", os.path.join(os.path.dirname(manifest_path), "last-run.json"))
    if not only:
        with open(report_path, "w", encoding="utf-8") as handle:
            json.dump({"note": "Measured from the written .ogg files by Tools/Audio/process_audio.py (BS.1770-style, not ffmpeg loudnorm).",
                       "clips": report}, handle, indent=1)
    total = sum(e["bytes"] for e in report)
    print(f"{len(report)} clips, {total / 1048576:.2f} MB, {failed} failed")


main()
