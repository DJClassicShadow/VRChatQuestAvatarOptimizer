#!/usr/bin/env python3
"""Build a clean Unity package archive and update its VPM repository index."""

import argparse
import hashlib
import json
import re
import zipfile
from pathlib import Path


PACKAGE_ID = "com.djclassicshadow.vrchat-quest-avatar-optimizer"
DISPLAY_NAME = "VRChat Quest Avatar Optimizer"
INDEX_URL = (
    "https://api.github.com/repos/DJClassicShadow/VRChatQuestAvatarOptimizer/"
    "contents/vpm/index.json?ref=main"
)
PACKAGE_FILES = ("package.json", "README.md", "CHANGELOG.md", "ROADMAP.md", "TESTING.md")
VERSION_PATTERN = re.compile(r"^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?(?:\+[0-9A-Za-z.-]+)?$")
ASSET_ID_PATTERN = re.compile(r"^\d+$")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--version", required=True)
    parser.add_argument("--repository", required=True, help="owner/repository")
    parser.add_argument("--asset-id", help="GitHub release asset ID for the authenticated download URL")
    parser.add_argument("--output", type=Path, default=Path("dist"))
    args = parser.parse_args()

    if not VERSION_PATTERN.fullmatch(args.version):
        raise SystemExit("Version must be a semantic MAJOR.MINOR.PATCH version.")
    if args.asset_id and not ASSET_ID_PATTERN.fullmatch(args.asset_id):
        raise SystemExit("Release asset ID must contain only digits.")

    root = Path(__file__).resolve().parents[1]
    manifest_path = root / "package.json"
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    if manifest.get("name") != PACKAGE_ID:
        raise SystemExit(f"Unexpected package id: {manifest.get('name')!r}")
    if manifest.get("version") != args.version:
        raise SystemExit(
            f"Tag version {args.version} does not match package.json version {manifest.get('version')}."
        )

    editor_dir = root / "Editor"
    if not editor_dir.is_dir():
        raise SystemExit("Editor source directory is missing.")
    package_paths = [root / name for name in PACKAGE_FILES]
    package_paths.extend(sorted(path for path in editor_dir.rglob("*") if path.is_file()))
    missing = [str(path.relative_to(root)) for path in package_paths if not path.is_file()]
    if missing:
        raise SystemExit("Required package files are missing: " + ", ".join(missing))

    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    archive_name = f"VRChatQuestAvatarOptimizer-{args.version}.zip"
    archive_path = output / archive_name
    with zipfile.ZipFile(archive_path, "w", compression=zipfile.ZIP_DEFLATED) as archive:
        for path in package_paths:
            # Stable bytes across repeated builds from the same source, including the
            # workflow's second pass for the authenticated asset ID.
            member = zipfile.ZipInfo(path.relative_to(root).as_posix(), (1980, 1, 1, 0, 0, 0))
            member.compress_type = zipfile.ZIP_DEFLATED
            member.external_attr = 0o100644 << 16
            archive.writestr(member, path.read_bytes())

    digest = hashlib.sha256(archive_path.read_bytes()).hexdigest()
    index_path = root / "vpm" / "index.json"
    index = json.loads(index_path.read_text(encoding="utf-8")) if index_path.exists() else {}
    index.setdefault("name", DISPLAY_NAME)
    index.setdefault("author", "DJClassicShadow")
    index.setdefault("url", INDEX_URL)
    index.setdefault("id", PACKAGE_ID)
    packages = index.setdefault("packages", {})
    package = packages.setdefault(PACKAGE_ID, {"versions": {}})
    versions = package.setdefault("versions", {})

    package_version = {
        "name": PACKAGE_ID,
        "version": args.version,
        "displayName": DISPLAY_NAME,
        "description": manifest["description"],
        "author": manifest["author"],
        "unity": manifest["unity"],
        "unityRelease": manifest.get("unityRelease", "22f1"),
        "url": (
            f"https://api.github.com/repos/{args.repository}/releases/assets/{args.asset_id}"
            if args.asset_id
            else f"https://github.com/{args.repository}/releases/download/v{args.version}/{archive_name}"
        ),
        "zipSHA256": digest,
        "vpmDependencies": {},
    }
    if args.asset_id:
        package_version["headers"] = {"Accept": "application/octet-stream"}
    versions[args.version] = package_version

    (output / "index.json").write_text(
        json.dumps(index, indent=2, sort_keys=True) + "\n", encoding="utf-8"
    )
    print(f"Created {archive_path} (SHA-256 {digest})")
    print(f"Created {output / 'index.json'}")


if __name__ == "__main__":
    main()
