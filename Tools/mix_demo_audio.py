"""Rehace la pista de audio de un vídeo del modo demo.

Uso: python -I mix_demo_audio.py <registro.audio.tsv> <Assets/Audio> <salida.wav>

El registro (DemoRecorder) tiene una línea por evento:
    frame  tipo  clip  volumen  bucle
tipo = sfx | music | musicvol | musicstop, y al final «end <frames>».
Se mezclan los mismos WAV que usa el juego (Assets/Audio/SFX y Assets/Audio/Music)
con los volúmenes del AudioManager, alineados al frame exacto del vídeo (30 fps).
"""
import sys
import wave
from pathlib import Path

import numpy as np

RATE = 44100


def load_wav(path: Path) -> np.ndarray:
    with wave.open(str(path), "rb") as w:
        ch, width, rate, n = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes()
        raw = w.readframes(n)
    if width == 2:
        data = np.frombuffer(raw, dtype="<i2").astype(np.float64) / 32768.0
    elif width == 1:
        data = (np.frombuffer(raw, dtype=np.uint8).astype(np.float64) - 128.0) / 128.0
    elif width == 4:
        data = np.frombuffer(raw, dtype="<i4").astype(np.float64) / 2147483648.0
    else:
        raise ValueError(f"{path}: {width * 8} bits no soportado")
    data = data.reshape(-1, ch)
    if ch == 1:
        data = np.repeat(data, 2, axis=1)
    elif ch > 2:
        data = data[:, :2]
    if rate != RATE:
        t_old = np.arange(len(data)) / rate
        t_new = np.arange(int(len(data) * RATE / rate)) / RATE
        data = np.stack([np.interp(t_new, t_old, data[:, c]) for c in range(2)], axis=1)
    return data


def main() -> None:
    log_path, audio_dir, out_path = Path(sys.argv[1]), Path(sys.argv[2]), Path(sys.argv[3])
    fps = 30
    events, end_frame = [], None
    for line in log_path.read_text(encoding="utf-8").splitlines():
        if not line.strip():
            continue
        parts = line.split("\t")
        if line.startswith("#"):
            if parts[0].strip() == "# fps":
                fps = int(parts[1])
            continue
        if parts[0] == "end":
            end_frame = int(parts[1])
            continue
        frame, kind, name, vol, loop = parts
        events.append((int(frame), kind, name, float(vol), loop == "1"))
    if end_frame is None:
        end_frame = max((e[0] for e in events), default=0) + fps
    total = int(round(end_frame / fps * RATE))
    mix = np.zeros((total, 2))

    cache: dict[str, np.ndarray] = {}

    def clip(name: str) -> np.ndarray:
        if name not in cache:
            for sub in ("SFX", "Music"):
                p = audio_dir / sub / f"{name}.wav"
                if p.exists():
                    cache[name] = load_wav(p)
                    break
            else:
                print(f"aviso: no encuentro {name}.wav", file=sys.stderr)
                cache[name] = np.zeros((1, 2))
        return cache[name]

    def at(frame: int) -> int:
        return min(total, int(round(frame / fps * RATE)))

    # Música: tramos [inicio, fin) con clip, desfase dentro del clip, volumen y bucle.
    current = None  # (clip, start_sample, phase, volume, loop)

    def close_music(end: int) -> None:
        nonlocal current
        if current is None:
            return
        data, start, phase, vol, loop = current
        length = end - start
        if length > 0 and len(data) > 1:
            idx = phase + np.arange(length)
            if loop:
                idx %= len(data)
                mix[start:end] += data[idx] * vol
            else:
                valid = idx < len(data)
                mix[start:end][valid] += data[idx[valid]] * vol
        current = None

    for frame, kind, name, vol, loop in sorted(events, key=lambda e: e[0]):
        s = at(frame)
        if kind == "sfx":
            data = clip(name)
            n = min(len(data), total - s)
            if n > 0:
                mix[s:s + n] += data[:n] * vol
        elif kind == "music":
            close_music(s)
            current = (clip(name), s, 0, vol, loop)
        elif kind == "musicvol" and current is not None:
            data, start, phase, _, lp = current
            close_music(s)
            current = (data, s, phase + (s - start), vol, lp)
        elif kind == "musicstop":
            close_music(s)
    close_music(total)

    # Limitador suave: deja intacto lo normal y redondea los picos de muchos disparos a la vez.
    knee = 0.7
    a = np.abs(mix)
    over = a > knee
    mix[over] = np.sign(mix[over]) * (knee + (1 - knee) * np.tanh((a[over] - knee) / (1 - knee)))
    pcm = (np.clip(mix, -1, 1) * 32767).astype("<i2")

    with wave.open(str(out_path), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm.tobytes())
    print(f"{out_path.name}: {total / RATE:.2f} s, {len(events)} eventos, pico {a.max():.2f}")


if __name__ == "__main__":
    main()
