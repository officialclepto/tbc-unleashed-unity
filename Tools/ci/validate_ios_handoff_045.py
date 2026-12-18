"""Check a trusted owner's Build 045 export before Xcode opens it."""
import json, os, stat, subprocess, sys, zipfile
from pathlib import Path, PurePosixPath

BUILD = "045"
REVISION = "045.0"
BUNDLE = "com.christopherhoffmanfilms.unleashed.unitypreview"


def validate_extract(src: Path, dest: Path):
    if dest.exists():
        raise ValueError("Extraction directory must be new")
    with zipfile.ZipFile(src) as z:
        entries = z.infolist()
        names = set()
        total = 0
        for e in entries:
            n = e.filename
            p = PurePosixPath(n)
            if not n or p.is_absolute() or ".." in p.parts or "\\" in n or ":" in n or stat.S_ISLNK(e.external_attr >> 16):
                raise ValueError("Unsafe archive path or symbolic link")
            normalized = str(p).casefold()
            if normalized in names:
                raise ValueError("Duplicate archive path")
            names.add(normalized)
            lower = n.lower()
            if "xcuserdata/" in lower or lower.endswith((".p12", ".mobileprovision", ".provisionprofile", ".pem", ".key", ".ulf", ".env")):
                raise ValueError("Unexpected signing or private credential file")
            total += e.file_size
        if total > 9 * 1024**3:
            raise ValueError("Expanded project exceeds the planned runner storage budget")
        if "unity-iphone.xcodeproj/project.pbxproj" not in names or "tbc-handoff.json" not in names:
            raise ValueError("Not a complete Build 045 Xcode handoff")
        marker = json.loads(z.read("tbc-handoff.json"))
        if marker.get("build") != BUILD or marker.get("platform") != "iOS" or marker.get("bundleId") != BUNDLE:
            raise ValueError("Wrong build, platform or bundle ID")
        if marker.get("revision") != REVISION:
            raise ValueError("Stale export: regenerate Build 045 on Windows")
        if marker.get("unityVersion") != "6000.7.0f1":
            raise ValueError("Unexpected Unity version; review project version before proceeding")
        slots = marker.get("installedSlots")
        if not isinstance(slots, list) or len(slots) > 55:
            raise ValueError("Unexpected asset preflight")
        # Disk budget: leave at least 5 GiB free for compilation.
        if __import__("shutil").disk_usage(dest.parent).free < total + 5 * 1024**3:
            raise ValueError("Runner does not have enough disk space for this export")
        dest.mkdir()
        z.extractall(dest)
        # Python ZIP extraction from Windows does not preserve executable permissions.
        # Restore them only for scripts and actual Mach-O executables, never all project files.
        restored = restore_execute_bits(dest)
        print(f"Restored executable permission on {restored} native helpers/scripts.")
        print(f"Verified Build {REVISION} native export; {len(slots)}/55 model / art slots; {total/1024**2:.1f} MiB expanded.")


def restore_execute_bits(root: Path):
    count = 0
    macho = {b"\xfe\xed\xfa\xce", b"\xce\xfa\xed\xfe",
             b"\xfe\xed\xfa\xcf", b"\xcf\xfa\xed\xfe",
             b"\xca\xfe\xba\xbe", b"\xbe\xba\xfe\xca",
             b"\xca\xfe\xba\xbf", b"\xbf\xba\xfe\xca"}
    for path in root.rglob("*"):
        if not path.is_file() or path.is_symlink():
            continue
        with path.open("rb") as f:
            header = f.read(4)
        executable = header.startswith(b"#!") or path.suffix in (".sh", ".command")
        if not executable and header in macho:
            desc = subprocess.run(["file", "-b", str(path)], check=True,
                                  capture_output=True, text=True).stdout.lower()
            executable = "mach-o" in desc and "executable" in desc
        if executable:
            path.chmod(path.stat().st_mode | stat.S_IXUSR)
            count += 1
    return count


if __name__ == "__main__":
    validate_extract(Path(sys.argv[1]), Path(sys.argv[2]))

