# VRChat Quest Avatar Optimizer

A Unity Editor toolkit for Android/Quest avatar preparation, created by **DJClassicShadow & Ksyusha (y2kbeatzz-dot)**. It preserves the original 1.0.x Android texture optimizer and extends it with scene staging, performance review and creator tools. This repository contains source only, not an avatar or third-party Nevermore code.

## Creators

- [DJClassicShadow](https://github.com/DJClassicShadow) — creator of the Quest Avatar Optimizer.
- [Ksyusha / y2kbeatzz-dot](https://github.com/y2kbeatzz-dot) — creator of Nevermore. Joint suite credits appear in About; original projects retain their authorship and licenses.

## Compatibility

- Unity **2022.3.22f1** (2022.3 LTS); verify the installed VRChat Avatars SDK before building.
- Existing menu: **Tools > VRChat > Quest Avatar Optimizer**. About is also available through **Tools > VRChat > Quest Avatar Optimizer About**.
- Native editor UI, no global theme patches, no SDK-check bypass. Nevermore 0.8.3 classifies window types beginning with `VRChat` as its SDK panel. The optimizer now uses a neutral `DJClassicShadow.AvatarOptimization` namespace. Close any stale optimizer tab and reopen from Tools after upgrading. If the window is still blank, use Nevermore's temporary styling pause or Emergency Disable Styling, then review Unity Console errors.
- Third-party tool version detection is informational, not full integration.

## Workflows

### Textures

Select a scene avatar root and scan. The tool lists editable standalone imported textures under Assets, estimates current/proposed Android texture memory, and allows individual selection. Changing the root or max-size setting invalidates the scan; changed asset dependencies require a rescan before applying. Confirm to apply Android-only ASTC 6x6 settings. By default, original .meta files are copied into a unique timestamped backup folder outside Assets and Packages. The last successful run's Android fields can be restored during the current editor-window session; changed values are skipped.

This changes the Android settings of the selected texture files, which may be shared by other avatars. PC importer settings are not changed. Enable **Limit optimization to generated Quest assets** or use Quest Setup to avoid touching original source textures. The 38 MiB value is a texture-memory estimate, not a VRChat upload-size or rank guarantee. NPOT rules, compression and build preprocessing can affect actual results.

### Performance

Inspect triangle counts, material slots, mesh counts, PhysBones/colliders/contacts, animators, missing scripts, shaders and texture estimates. Mobile presets compare a subset of published performance metrics. Inactive children are included. Use the official SDK for actual rank and validation.

### Quest Setup

Create a separate scene instance, with copied renderer materials and independent editable standalone Assets textures by default. Generated files live under Assets/QuestAvatarOptimizerGenerated. The tool automatically limits the texture scanner to generated assets after staging. Optionally convert copied non-mobile-named materials to VRChat Mobile Toon Lit or Standard Lite when installed. Base map/color transfer is best-effort; original Poiyomi materials are not edited. Inspect the new appearance and animation swaps before building. Meshes, avatar descriptor/blueprint association, controllers, menus and embedded/package assets may still be shared. Undo removes the newly created scene object, not its generated assets. Inspect source references and official SDK validation before publishing; this tool never uploads.

See [ROADMAP.md](ROADMAP.md) for planned automation and [TESTING.md](TESTING.md) for integration tests.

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

The 1.1.0 review branch includes a preview package archive in `artifacts/`. It is for backed-up editor testing, not a published VPM release. Official VPM entries are generated only when release ZIP assets exist.

Releases use semantic versions in `package.json` and matching `vMAJOR.MINOR.PATCH` tags. Pushing a matching `v*` tag runs GitHub Actions to validate the version, package the Unity package, attach the archive and VPM index to a GitHub Release, and append the release to the VPM version history on `main`. A workflow-dispatch option is also available for creating a release from `main`. See [CHANGELOG.md](CHANGELOG.md) for changes.
