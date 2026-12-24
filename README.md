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

For this private repository, your computer's Git HTTPS credential helper must provide GitHub access to Unity's Git process. Do not put a token in the URL or in project files.

## Optional VPM repository (VCC / ALCOM)

For private-repository access, the VPM listing and each package ZIP use GitHub's authenticated REST API endpoints. The VPM index URL is:

```text
https://api.github.com/repos/DJClassicShadow/VRChatQuestAvatarOptimizer/contents/vpm/index.json?ref=main
```

Configure the repository request with these HTTP headers in your local ALCOM authentication setup:

- `Accept: application/vnd.github.raw+json` — returns the index as raw JSON from the GitHub Contents API.
- `Authorization: Bearer <locally configured read-only GitHub credential>` — authenticates access to the private repository. Use read-only repository contents permission; no write permission is needed by ALCOM.

Each package version in the index points to that release's GitHub API release-asset endpoint. Its package-specific `Accept: application/octet-stream` header asks GitHub for the ZIP bytes; ALCOM sends the repository's Authorization header with the package request as well. This allows read-only authenticated access to both the listing and downloads.

ALCOM/vrc-get supports custom headers through its VCC `addRepo` URL format. A credential in such a URL can be exposed in browser history, logs, or local application settings. Do not share or commit credential-bearing URLs. Only configure authentication through a local method you consider safe. No credential is stored in this repository, package index, ZIP, or release workflow, and this project never asks you to provide one. GitHub requires authentication to access private content; there is no anonymous/token-free way for ALCOM to read this private repository.

Do not change the repository to public to make VPM work. Private access depends on ALCOM being configured with a supported local authentication header. If your ALCOM version has no safe local way to set and retain these headers, authenticated VPM access cannot be completed securely in that version; use UPM Git access through your local Git credential helper instead.

## Updating and rollback

- **Unity Package Manager:** change the URL tag to the desired release (for example `#v1.0.1` or `#v1.0.0`) and update the package. Releases also contain a downloadable ZIP for manual/local installation.
- **VCC / ALCOM:** use the package's available version selector to update or select a prior version from the preserved VPM history. Ensure the local GitHub read-only authentication headers are configured as above.
- **Restore texture settings:** rolling back or removing the package does not undo importer changes. If you enabled backups, copy the saved texture `.meta` files back to their original `Assets/...` paths, then let Unity reimport. Backups are made before applying changes; canceling backup-folder selection or a backup failure prevents changes from being applied.

## Releases and versioning

Releases use semantic versions in `package.json` and matching `vMAJOR.MINOR.PATCH` tags. Pushing a matching `v*` tag runs GitHub Actions to validate the version, package the Unity package, attach the archive and VPM index to a GitHub Release, and append the release to the VPM version history on `main`. A workflow-dispatch option is also available for creating a release from `main`. See [CHANGELOG.md](CHANGELOG.md) for changes.
