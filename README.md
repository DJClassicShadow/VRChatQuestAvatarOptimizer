# VRChat Quest Avatar Optimizer

A Unity Editor package for safely previewing and applying Android-only texture import settings to VRChat Quest avatar textures. The corrected optimizer source is preserved; this repository contains the package source only, not an avatar, purchased assets, or a Unity project.

## Compatibility

- Unity **2022.3.22f1** (Unity 2022.3 LTS)
- VRChat Quest avatars
- Android texture override: **ASTC 6x6**, with a selectable max texture size

## Features and safety

Select the avatar root GameObject and scan it. The window lists unique imported textures referenced by renderer materials, estimates current and proposed Android texture memory, and lets you select individual changes. Applying requires an explicit confirmation. By default, the tool copies each changed texture's `.meta` file to a timestamped backup folder before changing its Android importer settings.

The tool only sets Android max texture size and ASTC 6x6 compression. It does not change Standalone/PC importer settings, scene objects, materials, animation assets, expression menus, PhysBones, clothing assets, or scripts. It never deletes assets.

The 38 MB figure is an estimate for scanned textures only, not a guarantee of total avatar or VRChat upload size. It excludes meshes and other build data; actual platform memory can vary with device and build settings. Textures outside the project's `Assets` folder are not included.

## Install with Unity Package Manager (Git URL)

1. In Unity, open **Window > Package Manager**.
2. Select **+ > Add package from git URL...**.
3. Enter a version-pinned URL, for example:

   ```text
   https://github.com/DJClassicShadow/VRChatQuestAvatarOptimizer.git#v1.0.1
   ```

   The package is at the repository root, so no `?path=` suffix is needed. To follow the current default branch instead of a fixed release, omit the tag; pinning a release is recommended.
4. Open **Tools > VRChat > Quest Avatar Optimizer**.

If the repository becomes private, use your local Git HTTPS credential helper. Do not put a token in the URL or in project files.

## VPM repository (VCC / ALCOM)

Add the public listing:

```text
https://raw.githubusercontent.com/DJClassicShadow/VRChatQuestAvatarOptimizer/main/vpm/index.json
```

No token or custom HTTP headers are needed while this repository is public. In ALCOM, open **VPM Repositories > Add VPM Repository**, paste the URL, and confirm. If you already added the earlier authenticated API URL with the same repository ID, remove that old repository entry before adding this one; installed project packages are not deleted by removing the listing.

Open the avatar project's Manage Packages page. The stable 1.0.0 and 1.0.1 releases remain available. Enable prerelease packages and choose **1.1.0-preview.2** for the new optimizer suite, including the Unity PackageInfo compile fix, focus-scoped Nevermore styling pause and floating safe mode, performance scanner, Quest staging, Android texture optimizer and About page. This is a VPM prerelease package, not a Unity-tested stable release.

The prerelease ZIP is pinned to an immutable GitHub commit, and the index contains its verified SHA-256 checksum. Close Unity before changing the package, then reopen and wait for compilation. If a manually imported starter is in Assets, back up and remove that duplicate before installing the VPM edition.

## Updating and rollback

- **Unity Package Manager:** change the URL tag to the desired release (for example `#v1.0.1` or `#v1.0.0`) and update the package. Releases also contain a downloadable ZIP for manual/local installation.
- **VCC / ALCOM:** use the package's available version selector to update or select a prior version from the preserved VPM history. No authentication is required for the public listing.
- **Restore texture settings:** rolling back or removing the package does not undo importer changes. If you enabled backups, copy the saved texture `.meta` files back to their original `Assets/...` paths, then let Unity reimport. Backups are made before applying changes; canceling backup-folder selection or a backup failure prevents changes from being applied.

## Releases and versioning

Releases use semantic versions in `package.json` and matching `vMAJOR.MINOR.PATCH` tags. Pushing a matching `v*` tag runs GitHub Actions to validate the version, package the Unity package, attach the archive and VPM index to a GitHub Release, and append the release to the VPM version history on `main`. A workflow-dispatch option is also available for creating a release from `main`. See [CHANGELOG.md](CHANGELOG.md) for changes.
