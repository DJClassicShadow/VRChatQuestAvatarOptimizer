# Changelog

All notable changes to this project are documented here. Versions follow Semantic Versioning.

## [1.1.0-preview.2] - 2026-12-25

- Fix Unity 2022.3 CS0104 by explicitly using UnityEditor.PackageManager.PackageInfo in the About panel dependency lookup.
- Add a source regression check for the fully qualified class reference.
- Add a focus-scoped Nevermore 0.8.3 workspace styling pause via a short expiring adapter timer lease; original theme preferences remain unchanged. Add floating safe mode and status.
- Close stale optimizer tabs after Unity recompiles.

## [1.1.0-preview.1] - 2026-12-24

- Avoid Nevermore's broad VRChat SDK window classifier by moving the editor window into the DJClassicShadow namespace while preserving the package and assembly identifiers. Added a UI recovery diagnostic.
- Integrate performance scanning, mobile target presets, source-safe Quest staging, copied materials and editable standalone textures, and opt-in mobile shader conversion.
- Keep existing Android-only ASTC 6x6 planning, selection and confirmation. Fix outdated root/size/asset scans, inherited max-size settings and non-square size estimates.
- Add a generated-textures-only scan scope, unique metadata backup locations and guarded last-run importer restoration.
- Add About credits, creator profiles, dependency version hints, support links and a documented roadmap.
- Preserve VPM history and authenticated private-repository downloads. Package/build tests run without Unity; editor compilation/runtime validation remains required.

## [1.0.1] - 2026-12-24

- Add authenticated GitHub REST API endpoints for the VPM listing and release ZIP downloads.
- Preserve the corrected optimizer source and all existing behavior.

## [1.0.0] - 2026-12-24

- Initial release of the corrected optimizer source.
- Preserves avatar texture scanning, Android-only ASTC 6x6 optimization, per-texture selection, estimates, confirmation, and `.meta` backup behavior.
- Adds Unity Package Manager Git URL support, VPM repository indexing, and automated release packaging.
