import argparse
import gzip
import json
from pathlib import Path

SLOTS = {"head": "h", "body": "b", "arms": "a", "waist": "w", "legs": "l"}

def translated(value):
    return bool(value.strip()) and not any(
        "\u3040" <= char <= "\u30ff" or "\u3400" <= char <= "\u9fff" or "\uf900" <= char <= "\ufaff"
        for char in value
    )

def load_translation(path, language):
    with gzip.open(path, "rt", encoding="utf-8") as stream:
        root = json.load(stream)
    sections = root.get(language, {})
    result = {}
    for slot in SLOTS:
        rows = sections.get(f"dat/armors/{slot}", [])
        for row in rows:
            try:
                index = int(row["index"])
            except (KeyError, TypeError, ValueError):
                continue
            target = row.get("target", "")
            if isinstance(target, str) and target.strip():
                result[(slot, index)] = target.strip()
    return result

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--extracted", type=Path, required=True)
    parser.add_argument("--french", type=Path, required=True)
    parser.add_argument("--english", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    french = load_translation(args.french, "fr")
    english = load_translation(args.english, "en")
    result = {}
    for slot, prefix in SLOTS.items():
        path = args.extracted / f"dat-armors-{slot}.json"
        document = json.loads(path.read_text(encoding="utf-8"))
        for row in document.get("strings", []):
            index = row.get("index")
            if not isinstance(index, int) or not 0 <= index <= 0xFFFF:
                continue
            japanese = row.get("source", "")
            if not isinstance(japanese, str):
                japanese = ""
            fr = french.get((slot, index), "")
            en = english.get((slot, index), "")
            fallback = japanese if not translated(fr) and not translated(en) else ""
            if not any((fallback.strip(), fr.strip(), en.strip())):
                continue
            result[f"{prefix}{index:04X}"] = {"j": fallback, "f": fr, "e": en}
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("wb") as raw:
        with gzip.GzipFile(fileobj=raw, mode="wb", compresslevel=9, mtime=0) as zipped:
            zipped.write(json.dumps(result, ensure_ascii=False, separators=(",", ":")).encode("utf-8"))
    print(f"{len(result)} armor indexes; {args.output.stat().st_size:,} bytes")

if __name__ == "__main__":
    main()
