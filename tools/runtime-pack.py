"""Stage only the signed-off v1 runtime frames. No workshop exports or source media."""
import hashlib
import json
from pathlib import Path
import re
import sys

DIGEST = "0f42fac83e5a6aaa1bc59936a61896524b2f8d1aab71528a8bd130513c8d856d"
ROOT = Path(__file__).resolve().parents[1]


def verify(root, output=None):
    manifest = root / "manifest.json"
    if root.is_symlink() or manifest.is_symlink():
        raise ValueError("linked runtime directory or manifest")
    data = json.loads(manifest.read_bytes())
    groups = json.loads((ROOT / "fixtures/frames.json").read_bytes())["poses"]
    required = {key for _, _, *names in groups for key in names} - {"medal"}
    clips = data["clips"]
    if data["version"] != 1 or set(clips) != required:
        raise ValueError("unexpected R1 action table")
    names = {frame["file"] for c in clips.values() for frame in c["frames"]}
    if len(names) != 1002 or sum(len(c["frames"]) for c in clips.values()) != 1317:
        raise ValueError("unexpected R1 frame count")
    if any(not re.fullmatch(r"[a-z_]+/[0-9]{4}\.png", name) for name in names):
        raise ValueError("invalid R1 path")
    if output:
        output.mkdir(parents=True, exist_ok=False)
    digest = hashlib.sha256()
    for name in sorted(names | {"manifest.json"}):
        path = root / name
        if path.is_symlink() or path.parent.is_symlink() or not path.is_file():
            raise ValueError("missing or linked asset " + name)
        b = path.read_bytes()
        digest.update((hashlib.sha256(b).hexdigest() + "  " + name + "\n").encode())
        if output:
            dest = output / name
            dest.parent.mkdir(exist_ok=True)
            dest.write_bytes(b)
    if digest.hexdigest() != DIGEST:
        raise ValueError("R1 asset digest mismatch")
    print("PASS R1: 23 actions, 1317 timed frames, 1002 PNGs", DIGEST)


if __name__ == "__main__":
    if len(sys.argv) not in (2, 3):
        raise SystemExit("runtime-pack.py SOURCE [NEW_DESTINATION]")
    verify(*map(Path, sys.argv[1:]))
