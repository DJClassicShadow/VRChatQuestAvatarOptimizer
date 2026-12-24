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
   https://github.com/DJClassicShadow/VRChatQuestAvatarOptimizer.git#v1.0.0
   ```

   The package is at the repository root, so no `?path=` suffix is needed. To follow the current default branch instead of a fixed release, omit `#v1.0.0`; pinning a release is recommended.
4. Open **Tools > VRChat > Quest Avatar Optimizer**.

For a private repository, your computer's Git HTTPS credential helper must provide GitHub access to Unity's Git process. Do not put a personal access token in the URL or in project files. Access through a private Git URL depends on your local Git credential setup; the repository is private by default.

## Optional VPM repository (VCC / ALCOM)

Releases publish a VPM repository index that preserves the available version history. Add this repository URL in VRChat Creator Companion under **Settings > Packages > Add Repository**, or add the same URL in ALCOM's repository management:

```text
https://raw.githubusercontent.com/DJClassicShadow/VRChatQuestAvatarOptimizer/main/vpm/index.json
```

The index is updated automatically after each tagged release. Private GitHub repositories and raw files may not be fetchable by VCC or ALCOM without supported GitHub authentication. The repository must remain private unless you explicitly authorize making it public; do not make it public merely to enable package discovery.

## Updating and rollback

- **Unity Package Manager:** change the URL's tag to the desired release, e.g. `#v1.0.1`, or pin back to `#v1.0.0`. In Package Manager, use **Update** after changing the manifest dependency. Releases include a downloadable `.zip` for manual/local installation.
- **VCC / ALCOM:** use the package's available version selector to update or select a prior indexed version. Each release also includes the package archive and its VPM index as downloadable assets.
- **Restore texture settings:** rolling back or removing the package does not undo importer changes. If you enabled backups, copy the saved texture `.meta` files back to their original `Assets/...` paths, then let Unity reimport. Backups are made before applying changes; canceling backup-folder selection or a backup failure prevents changes from being applied.

## Releases and versioning

Releases use semantic versions in `package.json` and matching `vMAJOR.MINOR.PATCH` tags. Pushing a matching `v*` tag runs GitHub Actions to validate the version, package the Unity package, attach the archive and VPM index to a GitHub Release, and update the versioned VPM index on `main`. A workflow-dispatch option is also available for creating a release from `main`. See [CHANGELOG.md](CHANGELOG.md) for changes.
