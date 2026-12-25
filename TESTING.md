# Verification and manual acceptance

Run `python scripts/test_package.py` from the repository root. This checks release metadata, archive paths, reproducible hashes, retained VPM versions, and the namespace compatibility guard. These are not Unity compiler or play-mode tests.

In a backed-up Unity 2022.3.22f1 VRChat avatar project:

1. Install the branch or built package; confirm no new compile errors in Console.
2. Enable Nevermore 0.8.3, close old optimizer tabs, open Tools > VRChat > Quest Avatar Optimizer: all four tabs should render. Verify workspace backgrounds pause while the optimizer is focused and automatically resume when focus leaves; Nevermore preferences should not change. Confirm the menu toggle and floating window. If blank, test temporary/emergency styling disable and capture the first red Console error.
3. Select an avatar child and use the root selection button. Check Performance with inactive meshes, missing scripts, PhysBones, particles and shared material slots. Verify the report against the official SDK's actual build statistics.
4. Create a Quest stage with independent materials/textures. Confirm original material GUIDs/references and original Android + PC settings are unchanged. Verify standalone copied texture GUIDs differ and that shared embedded/package textures are reported. Inspect animated material swaps, expression menus, visemes and blendshapes on the stage.
5. Repeat stage creation with mobile shader conversion enabled. Verify copied materials use the chosen available mobile shader, base map/color/tiling are retained where applicable, and original materials are unchanged. Inspect transparency and unsupported effects manually.
6. Scan generated-textures-only, change root or max size and confirm apply becomes disabled until rescanned. Change a planned texture file after scanning and confirm apply refuses stale data.
7. Apply to selected generated textures only. Confirm texture .meta backups exist outside Assets/Packages, Android overrides are ASTC 6x6, and PC settings are unchanged. Cancel backup selection and confirm no changes occurred. Restore the last run, then deliberately change an Android field and confirm restoration skips it rather than overwriting.
8. Check profile buttons, release/issues links and version display. Confirm the official SDK remains responsible for build/upload checks.
9. For release, review and merge the fix branch, then run the existing release workflow with a tested stable version or create the matching tag. Check the VPM index preserves 1.0.x history and the release ZIP SHA-256 matches downloaded bytes using authenticated read-only access.

The generated avatar copy is not guaranteed to be Quest-uploadable; unsupported components, animation swaps, shared assets, and actual SDK limits require review.
