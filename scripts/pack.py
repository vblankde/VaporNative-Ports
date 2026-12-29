import hashlib
import json
import subprocess
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DOWNLOADS = "https://github.com/vblankde/VaporNative-Ports/releases/download"
FORMAT = 1


def files(root, port):
    packed = {"LICENSE": root / "LICENSE"}
    packed |= {path.name: path for path in port.glob("*.json")}
    packed |= {f"src/{path.relative_to(port / 'src').as_posix()}": path for path in (port / "src").rglob("*") if path.is_file()}
    shared = root / "shared/src"
    packed |= {f"src/shared/{path.relative_to(shared).as_posix()}": path for path in shared.rglob("*") if path.is_file()}
    return dict(sorted(packed.items()))


def pack(root, port, target):
    with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED) as archive:
        for name, path in files(root, port).items():
            entry = zipfile.ZipInfo(name, (1980, 1, 1, 0, 0, 0))
            entry.compress_type = zipfile.ZIP_DEFLATED
            archive.writestr(entry, path.read_bytes())


def pack_all(root, output, number):
    output.mkdir(parents=True, exist_ok=True)
    ports = []
    for description in sorted(root.glob("*/*/port.json"), key=lambda path: path.parent.name):
        port = description.parent
        target = output / f"{port.name}.zip"
        pack(root, port, target)
        ports.append({
            "url": f"{DOWNLOADS}/v{number}/{target.name}",
            "bytes": target.stat().st_size,
            "sha256": hashlib.sha256(target.read_bytes()).hexdigest(),
            "port": json.loads(description.read_text(encoding="utf-8")),
        })
    listing = {"format": FORMAT, "number": number, "ports": ports}
    (output / "ports.json").write_text(json.dumps(listing, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def revision():
    return int(subprocess.check_output(["git", "rev-list", "--count", "HEAD"], cwd=ROOT, text=True))


if __name__ == "__main__":
    pack_all(ROOT, ROOT / sys.argv[1], revision())
