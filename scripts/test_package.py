"""Offline repository and VPM package regression tests; not a Unity compile."""
import hashlib
import json
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path

root = Path(__file__).resolve().parents[1]
manifest = json.loads((root / "package.json").read_text())
name, version = manifest["name"], manifest["version"]
source = (root / "Editor/QuestAvatarOptimizerWindow.cs").read_text()
suite = (root / "Editor/QuestAvatarOptimizerSuite.cs").read_text()
assert "namespace DJClassicShadow.AvatarOptimization" in source and "namespace DJClassicShadow.AvatarOptimization" in suite
assert "namespace VRChat" not in source and "namespace VRChat" not in suite
assert "VRChatQuestAvatarOptimizer.Editor" == json.loads((root / "Editor/VRChatQuestAvatarOptimizer.Editor.asmdef").read_text())["name"]
assert "UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages()" in suite
assert "using UnityEditor.PackageManager;" not in suite
compat = (root / "Editor/NevermoreStyleCompatibility.cs").read_text()
assert "Nevermore.UiToolkitStyling" in compat and "leaseUntil = now + .75" in compat
assert "AssemblyReloadEvents.beforeAssemblyReload += Release" in compat
assert "Pause Nevermore while focused" in compat and "ShowUtility()" in source
assert "Store.Save" not in compat and "Store.Data" not in compat
assert "SuiteVersion = \"" + version + "\"" in suite
assert "GetAssetDependencyHash(plan.AssetPath)" in source and "ScanIsCurrent" in source
assert "generatedTexturesOnly" in source and "AssetDatabase.CopyAsset(path, dest)" in suite
assert "RestoreLastChanges" in source and "entry.After.Same" in suite
assert "https://github.com/DJClassicShadow" in suite and "https://github.com/y2kbeatzz-dot" in suite
old = json.loads((root / "vpm/index.json").read_text())["packages"][name]["versions"]
with tempfile.TemporaryDirectory() as tmp:
    out = Path(tmp)
    cmd = [sys.executable, str(root / "scripts/build_release.py"), "--version", version,
           "--repository", "DJClassicShadow/VRChatQuestAvatarOptimizer", "--output", str(out)]
    subprocess.run(cmd, check=True)
    archive = out / f"VRChatQuestAvatarOptimizer-{version}.zip"
    original_hash = hashlib.sha256(archive.read_bytes()).hexdigest()
    subprocess.run(cmd + ["--asset-id", "123456"], check=True)
    rebuilt_hash = hashlib.sha256(archive.read_bytes()).hexdigest()
    assert original_hash == rebuilt_hash
    with zipfile.ZipFile(archive) as z:
        assert z.testzip() is None
        assert json.loads(z.read("package.json")) == manifest
        for required in ("Editor/QuestAvatarOptimizerWindow.cs", "Editor/QuestAvatarOptimizerSuite.cs",
                         "Editor/QuestAvatarOptimizerSuite.cs.meta", "Editor/NevermoreStyleCompatibility.cs", "Editor/NevermoreStyleCompatibility.cs.meta", "ROADMAP.md", "TESTING.md"):
            assert required in z.namelist(), required
        assert all(not n.startswith("/") and ".." not in Path(n).parts for n in z.namelist())
    versions = json.loads((out / "index.json").read_text())["packages"][name]["versions"]
    for prior_version, entry in old.items():
        assert versions[prior_version] == entry
    new = versions[version]
    assert new["zipSHA256"] == rebuilt_hash
    assert new["description"] == manifest["description"]
    assert new["url"].endswith("/releases/assets/123456")
    assert new["headers"] == {"Accept": "application/octet-stream"}
    assert "Authorization" not in (out / "index.json").read_text()
print("PASS: package contents, repeatable SHA-256, preserved VPM history and source guards (not Unity compilation).")
