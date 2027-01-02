import hashlib
import json
import os
import re
import shutil
import sys
import urllib.request
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DOWNLOADS = "https://github.com/vblankde/VaporNative-Ports/releases/download"
CONVERTERS = "https://github.com/vblankde/VaporNative-Converter/releases/download"
FORMAT = 1
UNDATED = (1980, 1, 1, 0, 0, 0)


def shared_files(root, port):
    folder = root / "shared/src"
    chosen = port / "shared.txt"
    if chosen.is_file():
        paths = [folder / line for line in chosen.read_text(encoding="utf-8").split()]
        missing = [path.name for path in paths if not path.is_file()]
        if missing:
            raise SystemExit(f"{chosen} names files that shared/src does not have: {', '.join(missing)}")
    else:
        paths = [path for path in folder.rglob("*") if path.is_file()]
    return {path.relative_to(folder).as_posix(): path for path in paths}


def files(root, port):
    packed = {name: root / name for name in ("LICENSE", "NOTICE.md")}
    packed |= {path.name: path for path in port.glob("*.json")}
    for folder in ("src", "fixes", "code", "companion"):
        packed |= {path.relative_to(port).as_posix(): path for path in (port / folder).rglob("*") if path.is_file()}
    packed |= {f"src/shared/{name}": path for name, path in shared_files(root, port).items()}
    return dict(sorted(packed.items()))


def converter(root, port):
    version = json.loads((port / "port.json").read_text(encoding="utf-8")).get("converter")
    known = json.loads((root / "converters.json").read_text(encoding="utf-8"))
    if version not in known:
        raise SystemExit(f"{port} needs the version of its converter, one of those in converters.json.")
    name = f"Converter-{version}.zip"
    cache = Path(os.environ.get("VAPORNATIVE_CACHE") or Path.home() / ".cache/vapornative") / "converters" / name
    if not cache.is_file():
        cache.parent.mkdir(parents=True, exist_ok=True)
        part = cache.with_suffix(".part")
        urllib.request.urlretrieve(f"{CONVERTERS}/{version}/{name}", part)
        part.replace(cache)
    found = hashlib.sha256(cache.read_bytes()).hexdigest()
    if found != known[version]:
        raise SystemExit(f"{cache} is not the converter in converters.json: {found}")
    return cache


def pack(root, port, target):
    with zipfile.ZipFile(target, "w") as archive:
        for name, path in files(root, port).items():
            archive.writestr(zipfile.ZipInfo(name, UNDATED), path.read_bytes())
        with zipfile.ZipFile(converter(root, port)) as parts:
            for name in parts.namelist():
                archive.writestr(zipfile.ZipInfo(f"converter/{name}", UNDATED), parts.read(name), zipfile.ZIP_DEFLATED)


def check_settings(port):
    path = port / "settings.json"
    settings = json.loads(path.read_text(encoding="utf-8")) if path.is_file() else []
    if len({setting["id"] for setting in settings}) != len(settings):
        raise SystemExit(f"{path} has two settings with the same id.")
    for setting in settings:
        if setting["default"] not in [choice["value"] for choice in setting["choices"]]:
            raise SystemExit(f"{path}: the default of {setting['id']} is not one of its choices.")


def check_version(description):
    port = json.loads(description.read_text(encoding="utf-8"))
    if not port.get("currentGameVersion") or not re.fullmatch(r"[0-9]+", port.get("steamManifest", "")):
        raise SystemExit(f"{description} needs the game's exact version: currentGameVersion and steamManifest.")
    if port.get("unity", {}).get("unityVersion") != port.get("unityVersion"):
        raise SystemExit(f"{description} needs the engine it is built with: unity, for the same version as unityVersion.")


def check_fixes(port):
    path = port / "fixes.json"
    fixes = json.loads(path.read_text(encoding="utf-8")) if path.is_file() else []
    if any(set(fix) != {"assembly", "replace", "with"} for fix in fixes):
        raise SystemExit(f"{path}: every fix needs assembly, replace and with.")
    if bool(fixes) != any((port / "fixes").rglob("*.cs")):
        raise SystemExit(f"{port} needs both fixes.json and the code in fixes, or neither.")


def check_libraries(port):
    path = port / "libraries.json"
    libraries = json.loads(path.read_text(encoding="utf-8")) if path.is_file() else []
    needed = {"url", "archive", "sha256", "library"}
    if any(set(library) - {"usedBy", "startedBy"} != needed for library in libraries):
        raise SystemExit(f"{path}: every library needs url, archive, sha256 and library.")


def check_code(port):
    if (port / "code").is_dir() and not (port / "code.json").is_file():
        raise SystemExit(f"{port} has code that needs a code.json.")


def changes(port):
    sections = re.split(r"^## (.+)$", (port / "CHANGELOG.md").read_text(encoding="utf-8"), flags=re.MULTILINE)[1:]
    return [(version.strip(), text.strip()) for version, text in zip(sections[::2], sections[1::2])]


def tag(port):
    return f"{port.name}-{changes(port)[0][0]}"


def pack_all(root, output):
    shutil.rmtree(output, ignore_errors=True)
    output.mkdir(parents=True)
    ports = []
    for description in sorted(root.glob("games/*/port.json"), key=lambda path: path.parent.name):
        port = description.parent
        check_settings(port)
        check_fixes(port)
        check_libraries(port)
        check_code(port)
        check_version(description)
        name = "".join(word.capitalize() for word in port.name.split("-"))
        version = changes(port)[0][0]
        about = json.loads(description.read_text(encoding="utf-8"))
        target = output / f"{name}-{version}.vapor"
        pack(root, port, target)
        ports.append({
            "id": about["id"],
            "name": about["displayName"],
            "steamAppId": about["steamAppId"],
            "launcher": about["launcher"],
            "version": version,
            "url": f"{DOWNLOADS}/{tag(port)}/{target.name}",
            "sha256": hashlib.sha256(target.read_bytes()).hexdigest(),
        })
    listing = {"format": FORMAT, "ports": ports}
    (output / "ports.json").write_text(json.dumps(listing, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    return ports


def releases(root, ports, published):
    before = {entry.get("port", entry)["id"]: entry for entry in published}
    folders = {json.loads(path.read_text(encoding="utf-8"))["id"]: path.parent for path in root.glob("games/*/port.json")}
    found = []
    for entry in ports:
        old = before.get(entry["id"], {})
        if old.get("version") == entry["version"]:
            if old["sha256"] != entry["sha256"]:
                raise SystemExit(f"{entry['name']} changed but is still {entry['version']}. Add a version to its CHANGELOG.md.")
            continue
        new = []
        for version, text in changes(folders[entry["id"]]):
            if version == old.get("version"):
                break
            new.append((version, text))
        notes = new[0][1] if len(new) == 1 else "\n\n".join(f"## {version}\n\n{text}" for version, text in new)
        found.append({
            "tag": tag(folders[entry["id"]]),
            "title": f"{entry['name']} {entry['version']}",
            "file": entry["url"].rsplit("/", 1)[1],
            "notes": notes + "\n",
        })
    if not found:
        raise SystemExit("No port has a new version.")
    return found


if __name__ == "__main__":
    output = ROOT / "build"
    packed = pack_all(ROOT, output)
    before = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))["ports"] if sys.argv[1:] else []
    new = releases(ROOT, packed, before)
    (output / "notes").mkdir()
    for release in new:
        (output / "notes" / f"{release['tag']}.md").write_text(release["notes"], encoding="utf-8")
    lines = ["\t".join((release["tag"], release["file"], release["title"])) for release in new]
    (output / "releases.tsv").write_text("\n".join(lines) + "\n", encoding="utf-8")
