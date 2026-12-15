"""Generate the Solgae English dialogue from the checked-in order, using local Kokoro model files."""

import argparse
import json
from pathlib import Path
import subprocess
import tempfile
import wave

from kokoro_onnx import Kokoro
import numpy as np


ROOT = Path(__file__).resolve().parents[2]
ORDER = ROOT / "Assets/_AirBridge/Environment/Mountain/Order.json"
AUDIO = ROOT / "Assets/_AirBridge/Mission/Resources/RescueScenarios/Audio"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("model", type=Path)
    parser.add_argument("voices", type=Path)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--training", action="store_true", help="Bake the pilot lessons instead of the dispatch.")
    parser.add_argument("--sample", action="store_true", help="Generate a short voice comparison instead of the full set.")
    args = parser.parse_args()
    training = AUDIO.parents[1] / "PilotTraining"
    args.output = args.output or (training if args.training else AUDIO)
    args.output.mkdir(parents=True, exist_ok=True)
    order = json.loads(ORDER.read_text(encoding="utf-8"))
    lines = {
        f"{prefix}-{order[key]['id']}": order[key]["opening"]
        for prefix, key in (("dispatch", "dispatch"), ("flight", "route"), ("handover", "handover"))
    }
    lines.update({line["clip"]: line["text"] for line in order.values() if isinstance(line, dict) and "clip" in line})
    if args.training:
        entries = json.loads((training / "Lines.json").read_text(encoding="utf-8"))["lines"]
        lines = {entry["id"] + "-" + device: entry[device] for entry in entries
                 for device in ("pc", "quest") if device in entry}
    if args.sample and not args.training:
        lines = {"dispatch-mountain": lines["dispatch-mountain"], "solgae-radio-request": lines["solgae-radio-request"]}

    generator = Kokoro(str(args.model), str(args.voices))
    with tempfile.TemporaryDirectory() as temporary:
        raw = Path(temporary) / "voice.wav"
        for key, text in lines.items():
            voice = "am_michael" if key == "solgae-radio-request" or (args.training and key != "Radio-pc") else "af_heart"
            speech, rate = generator.create(text.replace("Solgae", "Soul Gay").replace("119", "one one nine"),
                                            voice=voice, speed=1.02, lang="en-us")
            with wave.open(str(raw), "wb") as output:
                output.setparams((1, 2, rate, 0, "NONE", "PCM"))
                output.writeframes((np.clip(speech, -1, 1) * 32767).astype("<i2").tobytes())
            radio = key == "Radio-pc" if args.training else key not in {"solgae-briefing", "solgae-delivered"}
            filters = "highpass=f=150,lowpass=f=5400," if radio else ""
            filters += "loudnorm=I=-18:TP=-2:LRA=7,afade=t=in:d=0.045"
            subprocess.run(["ffmpeg", "-nostdin", "-hide_banner", "-loglevel", "error", "-y", "-i", str(raw),
                            "-af", filters, "-ar", "24000", "-ac", "1", str(args.output / f"{key}.wav")], check=True)
            print(f"{key}: {len(speech) / rate:.2f}s ({voice})", flush=True)


if __name__ == "__main__":
    main()
