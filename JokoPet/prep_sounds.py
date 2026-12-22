# Dźwięki: wycina najlepsze kawałki, ścisza i zapisuje krótkie WAV-y do sounds/
import subprocess, wave, os, numpy as np
A = os.path.expanduser('~') + '/Documents/audio-studio-mcp/outputs/'; R = 22050
CUT = {'bark1': ('yoko_bark_v2', .06, .62, -13), 'bark2': ('yoko_bark_v4', .06, .60, -13), 'snore': ('yoko_snore_v2', 0, 1.1, -25),
 'crunch1': ('yoko_crunch_v2', .05, .5, -20), 'crunch2': ('yoko_crunch_v4', .85, 1.35, -20), 'crunch3': ('yoko_crunch_v2', .72, 1.2, -20),
 'paws1': ('yoko_paws_v3', 0, .52, -24), 'paws2': ('yoko_paws_v3', .55, 1.07, -24), 'meow1': ('kolega_meow_v4', 0, 1.05, -18), 'meow2': ('kolega_meow_v1', 0, 1.05, -18)}
for n, (f, a, b, peak) in CUT.items():
    x = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', A + f + '.wav', '-ac', '1', '-ar', str(R), '-f', 'f32le', '-'], capture_output=True).stdout, np.float32)[int(a * R):int(b * R)].copy()
    i, o = int(.006 * R), int(.06 * R); x[:i] *= np.linspace(0, 1, i); x[-o:] *= np.linspace(1, 0, o); x *= 10 ** (peak / 20) / np.abs(x).max()
    with wave.open(f'sounds/{n}.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x * 32767).astype('<i2').tobytes())
