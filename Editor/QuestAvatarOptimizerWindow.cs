using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DJClassicShadow.AvatarOptimization
{
    public sealed partial class QuestAvatarOptimizerWindow : EditorWindow
    {
        private const long AvatarTargetBytes = 38L * 1024L * 1024L;
        private const string AndroidPlatform = "Android";
        private const TextureImporterFormat TargetFormat = TextureImporterFormat.ASTC_6x6;

        private readonly List<TexturePlan> plans = new List<TexturePlan>();
        [SerializeField] private GameObject avatarRoot;
        [SerializeField] private int targetMaxSize = 1024;
        [SerializeField] private bool createBackup = true;
        [SerializeField] private bool generatedTexturesOnly;
        [SerializeField] private string backupFolder;
        private bool hasScan;
        private GameObject scannedRoot;
        private int scannedMaxSize;

        [MenuItem("Tools/VRChat/Quest Avatar Optimizer")]
        private static void Open()
        {
            var window = GetWindow<QuestAvatarOptimizerWindow>("Quest Avatar Optimizer");
            window.minSize = new Vector2(420, 360);
            window.Show();
        }

        [MenuItem("Tools/VRChat/Quest Avatar Optimizer (Floating Safe Mode)")]
        private static void OpenFloating()
        {
            var window = CreateInstance<QuestAvatarOptimizerWindow>();
            window.titleContent = new GUIContent("Quest Avatar Optimizer");
            window.minSize = new Vector2(420, 360);
            window.ShowUtility();
            window.Focus();
        }

        private void OnEnable()
        {
            titleContent = new GUIContent("Quest Avatar Optimizer");
            if (avatarRoot == null)
                avatarRoot = ResolveAvatarRoot(Selection.activeGameObject);
        }

        private void OnGUI()
        {
            // Use native styles and a neutral namespace: Nevermore 0.8.3 classifies namespaces
            // beginning with "VRChat" as SDK panels. Never change global editor styles.
            try
            {
                DrawSuite();
            }
            catch (ExitGUIException) { throw; }
            catch (Exception exception)
            {
                if (lastDrawError != exception.ToString())
                {
                    lastDrawError = exception.ToString();
                    Debug.LogException(exception);
                }
                EditorGUILayout.HelpBox("The optimizer encountered an editor UI error. Check Console. Use the recovery controls below.", MessageType.Error);
                if (GUILayout.Button("Reset scan and UI")) { InvalidateScan(); lastDrawError = null; selectedTab = 0; Repaint(); }
                if (GUILayout.Button("Copy diagnostic")) EditorGUIUtility.systemCopyBuffer = lastDrawError;
            }
        }

        private void DrawTextureOptimizer()
        {
            EditorGUILayout.HelpBox(
                "Only Android importer settings are changed. Referenced textures may be shared by other avatars; create a staged copy under Quest Setup before optimizing if you need independent textures.",
                MessageType.Info);

            bool generatedOnly = EditorGUILayout.ToggleLeft("Limit optimization to generated Quest assets", generatedTexturesOnly);
            if (generatedOnly != generatedTexturesOnly) { generatedTexturesOnly = generatedOnly; InvalidateScan(); }
            int nextSize = EditorGUILayout.IntPopup("Android Max Texture Size", targetMaxSize,
                new[] { "256", "512", "1024", "2048", "4096" },
                new[] { 256, 512, 1024, 2048, 4096 });
            if (nextSize != targetMaxSize) { targetMaxSize = nextSize; InvalidateScan(); }
            EditorGUILayout.LabelField("Android Format", "ASTC 6x6");
            EditorGUILayout.LabelField(new GUIContent("Size target", "Texture memory estimate only, not a build-size or SDK validation result."),
                new GUIContent("38 MiB texture estimate"));

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!IsSceneAvatar(avatarRoot)))
                    if (GUILayout.Button("Scan Avatar")) ScanAvatar();
                using (new EditorGUI.DisabledScope(!ScanIsCurrent || SelectedPlanCount() == 0))
                    if (GUILayout.Button("Apply Selected Changes")) ApplySelectedChanges();
            }

            using (new EditorGUI.DisabledScope(lastRollback.Count == 0))
                if (GUILayout.Button("Restore last Android texture changes")) RestoreLastChanges();

            if (!ScanIsCurrent) return;
            DrawSummary();
            DrawPlans();
        }

        private bool ScanIsCurrent => hasScan && scannedRoot && scannedRoot == avatarRoot && scannedMaxSize == targetMaxSize;
        private void InvalidateScan()
        {
            hasScan = false; scannedRoot = null;
            plans.Clear();
        }

        private void ScanAvatar()
        {
            InvalidateScan();

            if (!IsSceneAvatar(avatarRoot))
            {
                EditorUtility.DisplayDialog("Avatar Required", "Select a scene avatar root GameObject before scanning.", "OK");
                return;
            }

            var textures = new HashSet<Texture2D>();
            var scannedPaths = new HashSet<string>(StringComparer.Ordinal);
            foreach (var renderer in avatarRoot.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null)
                        continue;

                    foreach (var propertyName in material.GetTexturePropertyNames())
                    {
                        if (material.GetTexture(propertyName) is Texture2D texture)
                            textures.Add(texture);
                    }
                }
            }

            foreach (var texture in textures)
            {
                var assetPath = AssetDatabase.GetAssetPath(texture);
                if (string.IsNullOrEmpty(assetPath) || !assetPath.StartsWith("Assets/", StringComparison.Ordinal) || !scannedPaths.Add(assetPath))
                    continue;

                if (generatedTexturesOnly && !assetPath.StartsWith("Assets/QuestAvatarOptimizerGenerated/", StringComparison.Ordinal)) continue;
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null)
                    continue;

                var currentSettings = importer.GetPlatformTextureSettings(AndroidPlatform);
                var currentMaxSize = currentSettings.overridden && currentSettings.maxTextureSize > 0
                    ? currentSettings.maxTextureSize
                    : importer.maxTextureSize;
                int sourceWidth = texture.width, sourceHeight = texture.height;
                try { importer.GetSourceTextureWidthAndHeight(out sourceWidth, out sourceHeight); }
                catch { sourceWidth = texture.width; sourceHeight = texture.height; }
                sourceWidth = Mathf.Max(1, sourceWidth); sourceHeight = Mathf.Max(1, sourceHeight);
                var proposedMaxSize = Math.Min(targetMaxSize, currentMaxSize);
                var currentBytes = EstimateTextureBytes(
                    sourceWidth,
                    sourceHeight,
                    currentMaxSize,
                    CurrentBlockFormat(importer, currentSettings),
                    importer.mipmapEnabled);
                var proposedBytes = EstimateTextureBytes(
                    sourceWidth,
                    sourceHeight,
                    proposedMaxSize,
                    new BlockFormat(6, 6, 16),
                    importer.mipmapEnabled);
                var canReduce = proposedBytes < currentBytes;

                plans.Add(new TexturePlan
                {
                    AssetPath = assetPath,
                    Name = texture.name,
                    Width = sourceWidth,
                    Height = sourceHeight,
                    Guid = AssetDatabase.AssetPathToGUID(assetPath),
                    DependencyHash = AssetDatabase.GetAssetDependencyHash(assetPath),
                    CurrentFormat = currentSettings.overridden ? currentSettings.format.ToString() : "Inherited",
                    CurrentMaxSize = currentMaxSize,
                    ProposedMaxSize = proposedMaxSize,
                    CurrentBytes = currentBytes,
                    ProposedBytes = proposedBytes,
                    Selected = canReduce
                });
            }

            plans.Sort((a, b) => b.CurrentBytes.CompareTo(a.CurrentBytes));
            scannedRoot = avatarRoot; scannedMaxSize = targetMaxSize;
            hasScan = true;
            Repaint();
        }

        private void DrawSummary()
        {
            var current = TotalCurrentBytes();
            var proposed = TotalProposedBytes();
            var saving = Math.Max(0, current - proposed);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Editable imported textures found: {plans.Count}");
            EditorGUILayout.LabelField($"Current Android texture estimate: {FormatBytes(current)}");
            EditorGUILayout.LabelField($"After selected changes: {FormatBytes(proposed)}  (save {FormatBytes(saving)})");
            EditorGUILayout.LabelField(
                proposed <= AvatarTargetBytes
                    ? "The selected texture estimate is at or below 38 MiB."
                    : "The selected texture estimate remains above 38 MiB; this tool cannot guarantee the avatar's total build size.");
            EditorGUILayout.HelpBox(
                "Estimates cover texture memory only and are approximate. Meshes, audio, animation data, and VRChat packaging are not included.",
                MessageType.None);
        }

        private void DrawPlans()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Proposed Android Changes", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Select proposed savings")) foreach (var plan in plans) plan.Selected = plan.ProposedBytes < plan.CurrentBytes;
                if (GUILayout.Button("Clear selection")) foreach (var plan in plans) plan.Selected = false;
            }
            foreach (var plan in plans)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUI.DisabledScope(plan.ProposedBytes >= plan.CurrentBytes))
                        plan.Selected = EditorGUILayout.ToggleLeft(new GUIContent($"{plan.Name} ({plan.Width}x{plan.Height})", plan.AssetPath), plan.Selected);
                    EditorGUILayout.LabelField($"{plan.CurrentFormat}/{plan.CurrentMaxSize} → ASTC 6x6/{plan.ProposedMaxSize}", EditorStyles.miniLabel);
                    EditorGUILayout.LabelField($"{FormatBytes(plan.CurrentBytes)} → {FormatBytes(plan.ProposedBytes)}", EditorStyles.miniLabel);
                }
            }

            EditorGUILayout.Space();
            createBackup = EditorGUILayout.ToggleLeft("Back up texture .meta files before applying", createBackup);
            using (new EditorGUI.DisabledScope(!createBackup))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    backupFolder = EditorGUILayout.TextField("Backup Folder", backupFolder ?? string.Empty);
                    if (GUILayout.Button("Choose", GUILayout.Width(70)))
                    {
                        var selectedFolder = EditorUtility.OpenFolderPanel(
                            "Choose texture settings backup folder",
                            string.IsNullOrEmpty(backupFolder)
                                ? Directory.GetParent(Application.dataPath).FullName
                                : backupFolder,
                            string.Empty);
                        if (!string.IsNullOrEmpty(selectedFolder))
                            backupFolder = selectedFolder;
                    }
                }
            }
        }

        private void ApplySelectedChanges()
        {
            if (!ScanIsCurrent) { InvalidateScan(); return; }
            var selectedPlans = plans.FindAll(plan => plan.Selected && plan.ProposedBytes < plan.CurrentBytes);
            var referencedPaths = new HashSet<string>(StringComparer.Ordinal);
            foreach (var renderer in avatarRoot.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                {
                    if (!material) continue;
                    foreach (var prop in material.GetTexturePropertyNames())
                        if (material.GetTexture(prop) is Texture2D tex)
                            referencedPaths.Add(AssetDatabase.GetAssetPath(tex));
                }
            foreach (var plan in selectedPlans)
            {
                if (!referencedPaths.Contains(plan.AssetPath) || AssetDatabase.GUIDToAssetPath(plan.Guid) != plan.AssetPath ||
                    AssetDatabase.GetAssetDependencyHash(plan.AssetPath) != plan.DependencyHash ||
                    !(AssetImporter.GetAtPath(plan.AssetPath) is TextureImporter))
                {
                    EditorUtility.DisplayDialog("Scan expired", "An asset changed since scanning. Rescan before applying.", "OK");
                    InvalidateScan(); return;
                }
            }
            if (selectedPlans.Count == 0)
                return;

            if (!EditorUtility.DisplayDialog(
                    "Confirm Android Texture Changes",
                    $"Apply Android-only ASTC 6x6 settings to {selectedPlans.Count} texture(s)?\n\n" +
                    $"Estimated texture memory: {FormatBytes(TotalCurrentBytes())} → {FormatBytes(TotalProposedBytes())}.\n" +
                    "PC texture settings will not be changed. Other avatars referencing these same textures can be affected on Android.",
                    "Apply Changes",
                    "Cancel"))
                return;

            string backupPath = null;
            if (createBackup)
            {
                if (string.IsNullOrEmpty(backupFolder))
                {
                    backupFolder = EditorUtility.OpenFolderPanel(
                        "Choose texture settings backup folder",
                        Directory.GetParent(Application.dataPath).FullName,
                        string.Empty);
                }

                if (string.IsNullOrEmpty(backupFolder))
                {
                    EditorUtility.DisplayDialog(
                        "Backup Required",
                        "No backup folder was selected. No texture settings were changed.",
                        "OK");
                    return;
                }

                backupPath = Path.Combine(backupFolder, "QuestAvatarOptimizer-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                if (IsWithinProjectContent(backupPath))
                {
                    EditorUtility.DisplayDialog("Invalid backup folder", "Choose a location outside Assets and Packages to prevent Unity importing the backup metadata.", "OK");
                    return;
                }
                try
                {
                    foreach (var plan in selectedPlans)
                        BackupMetaFile(plan.AssetPath, backupPath);
                }
                catch (Exception exception)
                {
                    EditorUtility.DisplayDialog(
                        "Backup Failed",
                        $"Could not back up texture importer settings. No changes were applied.\n\n{exception.Message}",
                        "OK");
                    return;
                }
            }

            var failures = new List<string>();
            lastRollback.Clear();
            foreach (var plan in selectedPlans)
            {
                try
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(plan.AssetPath);
                    var prior = importer.GetPlatformTextureSettings(AndroidPlatform);
                    var snapshot = AndroidSnapshot.From(prior);
                    var settings = importer.GetPlatformTextureSettings(AndroidPlatform);
                    settings.name = AndroidPlatform;
                    settings.overridden = true;
                    settings.maxTextureSize = plan.ProposedMaxSize;
                    settings.format = TargetFormat;
                    settings.textureCompression = TextureImporterCompression.Compressed;
                    settings.crunchedCompression = false;
                    importer.SetPlatformTextureSettings(settings);
                    importer.SaveAndReimport();
                    var applied = ((TextureImporter)AssetImporter.GetAtPath(plan.AssetPath)).GetPlatformTextureSettings(AndroidPlatform);
                    lastRollback.Add(new RollbackTexture(plan.Guid, snapshot, AndroidSnapshot.From(applied)));
                }
                catch (Exception exception)
                {
                    failures.Add($"{plan.AssetPath}: {exception.Message}");
                }
            }

            AssetDatabase.Refresh();
            ScanAvatar();

            if (failures.Count > 0)
            {
                EditorUtility.DisplayDialog(
                    "Some Textures Could Not Be Updated",
                    string.Join("\n", failures) +
                    (backupPath == null ? string.Empty : $"\n\nBackups are in:\n{backupPath}"),
                    "OK");
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "Optimization Applied",
                    "The selected Android texture settings were updated." +
                    (backupPath == null ? string.Empty : $"\n\nImporter backups are in:\n{backupPath}"),
                    "OK");
            }
        }

        private static void BackupMetaFile(string assetPath, string destinationRoot)
        {
            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName;
            if (string.IsNullOrEmpty(projectRoot))
                throw new IOException("Could not locate the Unity project folder.");

            var sourceMeta = Path.Combine(projectRoot, assetPath + ".meta");
            if (!File.Exists(sourceMeta))
                throw new FileNotFoundException("Texture importer metadata was not found.", sourceMeta);

            var destinationMeta = Path.Combine(destinationRoot, assetPath + ".meta");
            Directory.CreateDirectory(Path.GetDirectoryName(destinationMeta));
            File.Copy(sourceMeta, destinationMeta, false);
        }

        private long TotalCurrentBytes()
        {
            long total = 0;
            foreach (var plan in plans)
                total += plan.CurrentBytes;
            return total;
        }

        private long TotalProposedBytes()
        {
            long total = 0;
            foreach (var plan in plans)
                total += plan.Selected ? plan.ProposedBytes : plan.CurrentBytes;
            return total;
        }

        private int SelectedPlanCount()
        {
            var count = 0;
            foreach (var plan in plans)
            {
                if (plan.Selected)
                    count++;
            }

            return count;
        }

        private static BlockFormat CurrentBlockFormat(
            TextureImporter importer,
            TextureImporterPlatformSettings settings)
        {
            if (settings.overridden)
            {
                var formatName = settings.format.ToString();
                if (TryGetBlockSize(formatName, out var blockWidth, out var blockHeight, out var blockBytes))
                    return new BlockFormat(blockWidth, blockHeight, blockBytes);

                switch (formatName)
                {
                    case "Alpha8":
                    case "R8":
                        return new BlockFormat(1, 1, 1);
                    case "RGB16":
                    case "ARGB16":
                    case "RGBA16":
                    case "R16":
                    case "RG16":
                        return new BlockFormat(1, 1, 2);
                    case "RGB24":
                        return new BlockFormat(1, 1, 3);
                    case "RGBA32":
                    case "ARGB32":
                        return new BlockFormat(1, 1, 4);
                }
            }

            if (importer.textureCompression == TextureImporterCompression.Uncompressed)
                return new BlockFormat(1, 1, 4);

            // Automatic Android compression is device-dependent; use a conservative ETC2 RGBA estimate.
            return new BlockFormat(4, 4, 16);
        }

        private static bool TryGetBlockSize(
            string formatName,
            out int blockWidth,
            out int blockHeight,
            out int blockBytes)
        {
            blockWidth = 0;
            blockHeight = 0;
            blockBytes = 0;

            if (formatName.StartsWith("ASTC_", StringComparison.Ordinal))
            {
                var dimensions = formatName.Substring(5).Split('x');
                if (dimensions.Length == 2 &&
                    int.TryParse(dimensions[0], out blockWidth) &&
                    int.TryParse(dimensions[1], out blockHeight) && blockWidth > 0 && blockHeight > 0)
                {
                    blockBytes = 16;
                    return true;
                }
            }

            if (formatName.Contains("PVRTC_RGB2") || formatName.Contains("PVRTC_RGBA2"))
            {
                blockWidth = 8;
                blockHeight = 4;
                blockBytes = 8;
                return true;
            }

            if (formatName.Contains("PVRTC_RGB4") || formatName.Contains("PVRTC_RGBA4"))
            {
                blockWidth = blockHeight = 4;
                blockBytes = 8;
                return true;
            }

            if (formatName.Contains("ETC2_RGBA8") || formatName.Contains("DXT5") ||
                formatName.Contains("BC7") || formatName.Contains("BC6H"))
            {
                blockWidth = blockHeight = 4;
                blockBytes = 16;
                return true;
            }

            if (formatName.Contains("ETC2_RGBA1") || formatName.Contains("ETC_RGB4") ||
                formatName.Contains("ETC2_RGB") || formatName.Contains("DXT1") ||
                formatName.Contains("BC4") || formatName.Contains("BC5"))
            {
                blockWidth = blockHeight = 4;
                blockBytes = formatName.Contains("BC5") ? 16 : 8;
                return true;
            }

            return false;
        }

        private static long EstimateTextureBytes(
            int width,
            int height,
            int maxSize,
            BlockFormat format,
            bool mipmaps)
        {
            width = Math.Max(1, width); height = Math.Max(1, height); maxSize = Math.Max(1, maxSize);
            double scale = Math.Min(1.0, maxSize / (double)Math.Max(width, height));
            width = Math.Max(1, (int)Math.Ceiling(width * scale));
            height = Math.Max(1, (int)Math.Ceiling(height * scale));
            double total = 0;

            while (true)
            {
                var blocksWide = Math.Max(1, (width + format.Width - 1) / format.Width);
                var blocksHigh = Math.Max(1, (height + format.Height - 1) / format.Height);
                total += blocksWide * (double)blocksHigh * format.Bytes;
                if (!mipmaps || (width == 1 && height == 1))
                    break;

                width = Math.Max(1, width / 2);
                height = Math.Max(1, height / 2);
            }

            return (long)Math.Ceiling(total);
        }

        private static string FormatBytes(long bytes)
        {
            return $"{bytes / (1024f * 1024f):0.00} MiB";
        }

        private sealed class TexturePlan
        {
            public string AssetPath;
            public string Name;
            public int Width;
            public int Height;
            public string Guid;
            public Hash128 DependencyHash;
            public string CurrentFormat;
            public int CurrentMaxSize;
            public int ProposedMaxSize;
            public long CurrentBytes;
            public long ProposedBytes;
            public bool Selected;
        }

        private readonly struct BlockFormat
        {
            public readonly int Width;
            public readonly int Height;
            public readonly int Bytes;

            public BlockFormat(int width, int height, int bytes)
            {
                Width = width;
                Height = height;
                Bytes = bytes;
            }
        }
    }
}
