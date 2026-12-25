using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

namespace DJClassicShadow.AvatarOptimization
{
    public sealed partial class QuestAvatarOptimizerWindow
    {
        private const string SuiteVersion = "1.1.0-preview.2";
        private const string RepoUrl = "https://github.com/DJClassicShadow/VRChatQuestAvatarOptimizer";
        private static readonly string[] SuiteTabs = { "Textures", "Performance", "Quest Setup", "About" };
        private static readonly string[] RankNames = { "Excellent", "Good", "Medium", "Poor" };
        private static readonly int[] TriangleTargets = { 7500, 10000, 15000, 20000 };
        private static readonly int[] MaterialTargets = { 1, 2, 2, 4 };
        private static readonly int[] SkinnedTargets = { 1, 1, 2, 2 };
        private static readonly int[] PhysBoneTargets = { 0, 4, 6, 8 };
        private static readonly int[] ColliderTargets = { 0, 4, 8, 16 };
        private static readonly int[] ContactTargets = { 2, 4, 8, 16 };
        private static readonly string[] MobileShaders = { "VRChat/Mobile/Toon Lit", "VRChat/Mobile/Standard Lite" };
        [SerializeField] private int selectedTab;
        [SerializeField] private int mobileTarget = 2;
        [SerializeField] private bool copyMaterialsTextures = true;
        [SerializeField] private bool convertShader;
        [SerializeField] private int shaderChoice;
        private Vector2 suiteScroll;
        private string lastDrawError, stageMessage;
        private ScanMetrics metrics;
        private GameObject metricsRoot;
        private Dictionary<string, string> versions;
        private readonly List<RollbackTexture> lastRollback = new List<RollbackTexture>();

        [MenuItem("Tools/VRChat/Quest Avatar Optimizer About")]
        private static void OpenAbout()
        {
            Open();
            var window = GetWindow<QuestAvatarOptimizerWindow>();
            window.selectedTab = 3;
            window.suiteScroll = Vector2.zero;
        }

        private void DrawSuite()
        {
            GUILayout.Space(8);
            GUILayout.Label("VRChat Quest Avatar Optimizer", new GUIStyle(EditorStyles.boldLabel) { fontSize = 18, wordWrap = true });
            GUILayout.Label("DJClassicShadow Avatar Optimization Suite • " + SuiteVersion, EditorStyles.miniLabel);
            int nextTab = GUILayout.Toolbar(Mathf.Clamp(selectedTab, 0, SuiteTabs.Length - 1), SuiteTabs);
            if (selectedTab != nextTab) { selectedTab = nextTab; suiteScroll = Vector2.zero; versions = null; }
            using (var scroll = new EditorGUILayout.ScrollViewScope(suiteScroll))
            {
                suiteScroll = scroll.scrollPosition;
                if (selectedTab != 3)
                {
                    var next = (GameObject)EditorGUILayout.ObjectField("Avatar root", avatarRoot, typeof(GameObject), true);
                    if (next != avatarRoot) SetAvatar(next);
                    if (GUILayout.Button("Use selected avatar or child")) SetAvatar(ResolveAvatarRoot(Selection.activeGameObject));
                    if (!IsSceneAvatar(avatarRoot)) EditorGUILayout.HelpBox("Select an avatar in the Hierarchy.", MessageType.Info);
                }
                switch (selectedTab)
                {
                    case 0: DrawTextureOptimizer(); break;
                    case 1: DrawPerformance(); break;
                    case 2: DrawQuestSetup(); break;
                    case 3: DrawAbout(); break;
                }
            }
        }

        private void SetAvatar(GameObject value)
        {
            avatarRoot = value;
            InvalidateScan();
            metrics = null; metricsRoot = null;
        }

        private static bool IsSceneAvatar(GameObject obj) => obj && !EditorUtility.IsPersistent(obj) && obj.scene.IsValid() && obj.scene.isLoaded;
        private static GameObject ResolveAvatarRoot(GameObject selected)
        {
            if (!selected) return null;
            for (Transform ancestor = selected.transform; ancestor != null; ancestor = ancestor.parent)
                foreach (var component in ancestor.GetComponents<Component>())
                    if (component && component.GetType().Name == "VRCAvatarDescriptor") return ancestor.gameObject;
            return selected;
        }

        private static void Heading(string title) { GUILayout.Space(8); GUILayout.Label(title, EditorStyles.boldLabel); }
        private static void Wrap(string value) => GUILayout.Label(value, EditorStyles.wordWrappedLabel);

        private void DrawPerformance()
        {
            mobileTarget = EditorGUILayout.Popup("Mobile performance target", Mathf.Clamp(mobileTarget, 0, RankNames.Length - 1), RankNames);
            using (new EditorGUI.DisabledScope(!IsSceneAvatar(avatarRoot)))
                if (GUILayout.Button("Scan performance", GUILayout.Height(30)))
                {
                    metrics = CollectMetrics(avatarRoot); metricsRoot = avatarRoot;
                }
            EditorGUILayout.HelpBox("Pre-build estimate: includes inactive children. This compares a subset of metrics, not a final VRChat rank.", MessageType.Info);
            if (metrics == null || metricsRoot != avatarRoot) return;
            Heading("Mobile performance targets");
            DrawMetric("Triangles", metrics.Triangles, TriangleTargets[mobileTarget]);
            DrawMetric("Material slots", metrics.MaterialSlots, MaterialTargets[mobileTarget]);
            DrawMetric("Skinned meshes", metrics.SkinnedMeshes, SkinnedTargets[mobileTarget]);
            DrawMetric("PhysBones", metrics.PhysBones, PhysBoneTargets[mobileTarget]);
            DrawMetric("PhysBone colliders", metrics.Colliders, ColliderTargets[mobileTarget]);
            DrawMetric("Contacts", metrics.Contacts, ContactTargets[mobileTarget]);
            Heading("Additional checks");
            EditorGUILayout.LabelField("Basic meshes", metrics.BasicMeshes.ToString());
            EditorGUILayout.LabelField("Materials / textures", metrics.Materials + " / " + metrics.Textures);
            EditorGUILayout.LabelField("Editor texture memory (approx.)", (metrics.TextureBytes / 1048576.0).ToString("F1") + " MiB");
            EditorGUILayout.LabelField("Animators / particle systems", metrics.Animators + " / " + metrics.Particles);
            EditorGUILayout.LabelField("Missing scripts", metrics.MissingScripts.ToString());
            EditorGUILayout.LabelField("Non-mobile-named shaders", metrics.NonMobileShaders.ToString());
            EditorGUILayout.LabelField("Animator clips with object swaps", metrics.ObjectSwapClips.ToString());
            foreach (var shader in metrics.Shaders.OrderBy(x => x)) Wrap("• " + shader);
            Wrap("Shader detection is name-based. Controller and expression references generated by the SDK or other tools may not appear here.");
            if (GUILayout.Button("Copy performance report"))
                EditorGUIUtility.systemCopyBuffer = metrics.Report(avatarRoot.name, RankNames[mobileTarget]);
            if (GUILayout.Button("Official VRChat performance ranks"))
                Application.OpenURL("https://creators.vrchat.com/avatars/avatar-performance-ranking-system/");
        }

        private static void DrawMetric(string name, long actual, long target)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(name);
                GUILayout.Label(actual + " / " + target, EditorStyles.miniLabel, GUILayout.Width(100));
                GUILayout.Label(actual <= target ? "Within target" : "Review", EditorStyles.miniLabel, GUILayout.Width(90));
            }
        }

        private sealed class ScanMetrics
        {
            internal long Triangles, TextureBytes;
            internal int MaterialSlots, SkinnedMeshes, BasicMeshes, Materials, Textures, PhysBones, Colliders, Contacts, Animators, Particles, MissingScripts, NonMobileShaders, ObjectSwapClips;
            internal readonly HashSet<string> Shaders = new HashSet<string>();
            internal string Report(string avatar, string target) =>
                $"Avatar: {avatar}\nTarget: {target}\nPre-build estimate, not an SDK rank\nTriangles: {Triangles}\nMaterial slots: {MaterialSlots}\nSkinned meshes: {SkinnedMeshes}\nBasic meshes: {BasicMeshes}\nMaterials: {Materials}\nTextures: {Textures}\nPhysBones: {PhysBones}\nPhysBone colliders: {Colliders}\nContacts: {Contacts}\nAnimators: {Animators}\nParticles: {Particles}\nMissing scripts: {MissingScripts}\nAnimator clips with object swaps: {ObjectSwapClips}\nShaders: {string.Join(", ", Shaders.OrderBy(x => x))}";
        }

        private static void CountMesh(ScanMetrics result, Mesh mesh)
        {
            if (!mesh) return;
            for (int i = 0; i < mesh.subMeshCount; i++)
                if (mesh.GetTopology(i) == MeshTopology.Triangles) result.Triangles += mesh.GetIndexCount(i) / 3L;
        }

        private static ScanMetrics CollectMetrics(GameObject root)
        {
            var result = new ScanMetrics();
            var materials = new HashSet<Material>();
            var textures = new HashSet<Texture>();
            var clips = new HashSet<AnimationClip>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is SkinnedMeshRenderer skinned && skinned.sharedMesh)
                { result.SkinnedMeshes++; CountMesh(result, skinned.sharedMesh); }
                else if (renderer is MeshRenderer)
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (filter && filter.sharedMesh) { result.BasicMeshes++; CountMesh(result, filter.sharedMesh); }
                }
                foreach (var material in renderer.sharedMaterials)
                {
                    result.MaterialSlots++;
                    if (material) materials.Add(material);
                }
            }
            foreach (var material in materials)
            {
                if (material.shader) result.Shaders.Add(material.shader.name);
                foreach (var prop in material.GetTexturePropertyNames())
                {
                    var texture = material.GetTexture(prop);
                    if (texture) textures.Add(texture);
                }
            }
            foreach (var texture in textures) result.TextureBytes += Profiler.GetRuntimeMemorySizeLong(texture);
            result.Materials = materials.Count; result.Textures = textures.Count;
            result.NonMobileShaders = result.Shaders.Count(name => !name.StartsWith("VRChat/Mobile/", StringComparison.Ordinal));
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                result.MissingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
                foreach (var c in transform.GetComponents<Component>())
                {
                    if (!c) continue;
                    switch (c.GetType().Name)
                    {
                        case "VRCPhysBone": result.PhysBones++; break;
                        case "VRCPhysBoneCollider": result.Colliders++; break;
                        case "VRCContactSender": case "VRCContactReceiver": result.Contacts++; break;
                    }
                    if (c is Animator animator)
                    {
                        result.Animators++;
                        if (animator.runtimeAnimatorController)
                            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                                if (clip) clips.Add(clip);
                    }
                    if (c is ParticleSystem) result.Particles++;
                }
            }
            foreach (var clip in clips)
                if (AnimationUtility.GetObjectReferenceCurveBindings(clip).Length > 0) result.ObjectSwapClips++;
            return result;
        }

        private void DrawQuestSetup()
        {
            Heading("Stage a separate Quest avatar");
            Wrap("Creates a scene copy. By default, current renderer materials and editable standalone texture assets are copied into an independent output folder. Meshes, animator controllers, expression assets, embedded/package textures and animation material swaps are not independently cloned. Review these before building.");
            copyMaterialsTextures = EditorGUILayout.ToggleLeft("Copy renderer materials and standalone Assets textures", copyMaterialsTextures);
            using (new EditorGUI.DisabledScope(!copyMaterialsTextures))
            {
                convertShader = EditorGUILayout.ToggleLeft("Convert copied non-mobile materials (opt-in)", convertShader);
                using (new EditorGUI.DisabledScope(!convertShader))
                    shaderChoice = EditorGUILayout.Popup("Mobile shader", Mathf.Clamp(shaderChoice, 0, MobileShaders.Length - 1), MobileShaders);
            }
            if (copyMaterialsTextures && convertShader)
                EditorGUILayout.HelpBox("Shader conversion is best-effort: base map and color transfer only. Poiyomi effects, transparency, emission and advanced properties may change. Original materials remain unchanged.", MessageType.Warning);
            using (new EditorGUI.DisabledScope(!IsSceneAvatar(avatarRoot)))
                if (GUILayout.Button("Create Quest scene copy", GUILayout.Height(30))) StageQuestAvatar();
            if (!string.IsNullOrEmpty(stageMessage)) EditorGUILayout.HelpBox(stageMessage, MessageType.Info);
            Heading("Build platform");
            EditorGUILayout.LabelField("Current target", EditorUserBuildSettings.activeBuildTarget.ToString());
            Wrap("Use the official SDK/Build Settings to choose Android. This tool does not switch platforms or publish avatars. Scan and verify the staged copy first.");
        }

        private void StageQuestAvatar()
        {
            if (!IsSceneAvatar(avatarRoot)) return;
            Shader fallback = null;
            if (copyMaterialsTextures && convertShader)
            {
                fallback = Shader.Find(MobileShaders[Mathf.Clamp(shaderChoice, 0, MobileShaders.Length - 1)]);
                if (!fallback) { EditorUtility.DisplayDialog("Shader unavailable", "Install the official VRChat Avatars SDK and choose a supported mobile shader.", "OK"); return; }
            }
            if (!EditorUtility.DisplayDialog("Create Quest scene copy", "Create a duplicate? Original scene avatar and original asset importer settings remain untouched during staging. Shared rig, animation, menu and non-copyable assets still need review. The blueprint association is not changed: verify the target before uploading. No upload occurs.", "Create", "Cancel")) return;
            GameObject source = avatarRoot, clone = null;
            string folder = null;
            var messages = new List<string>();
            try
            {
                clone = Object.Instantiate(source, source.transform.parent);
                if (clone.scene != source.scene && clone.transform.parent == null)
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(clone, source.scene);
                clone.name = source.name + "_Quest";
                if (copyMaterialsTextures)
                {
                    const string baseFolder = "Assets/QuestAvatarOptimizerGenerated";
                    if (!AssetDatabase.IsValidFolder(baseFolder) && string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets", "QuestAvatarOptimizerGenerated")))
                        throw new IOException("Cannot create output directory.");
                    string localName = "Stage-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                    string guid = AssetDatabase.CreateFolder(baseFolder, localName);
                    folder = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(folder)) throw new IOException("Cannot create unique stage directory.");
                    CopyRendererAssets(clone, folder, fallback, messages);
                }
                Undo.RegisterCreatedObjectUndo(clone, "Stage Quest avatar");
                EditorSceneManager.MarkSceneDirty(clone.scene);
                Selection.activeGameObject = clone;
                SetAvatar(clone);
                generatedTexturesOnly = !string.IsNullOrEmpty(folder);
                stageMessage = "Created " + clone.name + ". " + (folder == null ? "Scene copy only; asset references are shared." : "Generated assets: " + folder + ". The texture scanner now targets generated assets only. Undo removes the scene copy, not generated files.") +
                    (messages.Count == 0 ? "" : "\n" + string.Join("\n", messages.Take(12)) + (messages.Count > 12 ? "\nAdditional shared assets: " + (messages.Count - 12) : ""));
            }
            catch (Exception ex)
            {
                if (clone) Object.DestroyImmediate(clone);
                // Only clean up the unique folder just created for this failed operation.
                if (!string.IsNullOrEmpty(folder) && AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder);
                stageMessage = "Staging failed: " + ex.Message;
                Debug.LogException(ex);
            }
        }

        private static string SafeAssetName(string name)
        {
            var chars = name.Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_').ToArray();
            return chars.Length == 0 ? "asset" : new string(chars);
        }

        private static void CopyRendererAssets(GameObject clone, string folder, Shader fallback, List<string> messages)
        {
            var materials = new Dictionary<Material, Material>();
            var textures = new Dictionary<Texture, Texture>();
            foreach (var renderer in clone.GetComponentsInChildren<Renderer>(true))
            {
                var list = renderer.sharedMaterials;
                for (int i = 0; i < list.Length; i++)
                {
                    var original = list[i];
                    if (!original) continue;
                    if (!materials.TryGetValue(original, out var copy))
                    {
                        copy = new Material(original) { name = original.name + "_Quest" };
                        string matPath = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + SafeAssetName(copy.name) + ".mat");
                        AssetDatabase.CreateAsset(copy, matPath);
                        foreach (var prop in copy.GetTexturePropertyNames())
                        {
                            var originalTex = copy.GetTexture(prop);
                            if (!originalTex) continue;
                            if (!textures.TryGetValue(originalTex, out var newTex))
                            {
                                string path = AssetDatabase.GetAssetPath(originalTex);
                                // Never copy an embedded FBX/sprite subasset or a package asset as a texture file.
                                if (!string.IsNullOrEmpty(path) && path.StartsWith("Assets/", StringComparison.Ordinal) && AssetImporter.GetAtPath(path) is TextureImporter &&
                                    AssetDatabase.IsMainAsset(originalTex) && originalTex is Texture2D)
                                {
                                    string dest = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + SafeAssetName(originalTex.name) + Path.GetExtension(path));
                                    if (!AssetDatabase.CopyAsset(path, dest)) throw new IOException("Texture copy failed: " + path);
                                    newTex = AssetDatabase.LoadAssetAtPath<Texture2D>(dest);
                                    if (!newTex) throw new IOException("Copied texture failed to import: " + dest);
                                }
                                else { newTex = originalTex; messages.Add("Shared/non-copyable texture: " + originalTex.name); }
                                textures.Add(originalTex, newTex);
                            }
                            copy.SetTexture(prop, newTex);
                        }
                        if (fallback && (!copy.shader || !copy.shader.name.StartsWith("VRChat/Mobile/", StringComparison.Ordinal)))
                            ConvertMobileMaterial(copy, fallback);
                        EditorUtility.SetDirty(copy);
                        AssetDatabase.SaveAssetIfDirty(copy);
                        materials.Add(original, copy);
                    }
                    list[i] = copy;
                }
                renderer.sharedMaterials = list;
            }
        }

        private static void ConvertMobileMaterial(Material copy, Shader shader)
        {
            string textureProperty = copy.HasProperty("_MainTex") ? "_MainTex" : copy.HasProperty("_BaseMap") ? "_BaseMap" : null;
            Texture texture = textureProperty != null ? copy.GetTexture(textureProperty) : null;
            Vector2 scale = textureProperty != null ? copy.GetTextureScale(textureProperty) : Vector2.one;
            Vector2 offset = textureProperty != null ? copy.GetTextureOffset(textureProperty) : Vector2.zero;
            Color color = copy.HasProperty("_Color") ? copy.GetColor("_Color") : copy.HasProperty("_BaseColor") ? copy.GetColor("_BaseColor") : Color.white;
            copy.shader = shader;
            if (copy.HasProperty("_MainTex")) { copy.SetTexture("_MainTex", texture); copy.SetTextureScale("_MainTex", scale); copy.SetTextureOffset("_MainTex", offset); }
            if (copy.HasProperty("_Color")) copy.SetColor("_Color", color);
        }

        private void DrawAbout()
        {
            Heading("Created by DJClassicShadow & Ksyusha");
            Wrap("Built for creators, designed for performance.");
            Creator("DJClassicShadow", "Creator • Quest Avatar Optimizer", "https://github.com/DJClassicShadow");
            Creator("Ksyusha (y2kbeatzz-dot)", "Creator • Original Nevermore developer", "https://github.com/y2kbeatzz-dot");
            Heading("Environment");
            EditorGUILayout.LabelField("Package version", SuiteVersion);
            EditorGUILayout.LabelField("Unity", Application.unityVersion);
            EditorGUILayout.LabelField("VRChat Avatars SDK", PackageVersion("com.vrchat.avatars"));
            EditorGUILayout.LabelField("VRChat Base SDK", PackageVersion("com.vrchat.base"));
            EditorGUILayout.LabelField("Nevermore", PackageVersion("com.ksyusha.nevermore"));
            Wrap("Compatibility: " + NevermoreStyleCompatibility.Status);
            Wrap("Use Tools > VRChat > Quest Avatar Optimizer - Pause Nevermore while focused to toggle the temporary background pause. Floating Safe Mode is also available.");
            Heading("Optional tools (detection only)");
            EditorGUILayout.LabelField("Modular Avatar", PackageVersion("nadena.dev.modular-avatar"));
            EditorGUILayout.LabelField("VRCFury", PackageVersion("com.vrcfury.vrcfury"));
            EditorGUILayout.LabelField("AudioLink", PackageVersion("com.llealloo.audiolink"));
            Heading("Support");
            if (GUILayout.Button("Repository")) Application.OpenURL(RepoUrl);
            if (GUILayout.Button("Release notes / Check updates")) Application.OpenURL(RepoUrl + "/releases");
            if (GUILayout.Button("Report a bug / Request a feature")) Application.OpenURL(RepoUrl + "/issues");
            if (GUILayout.Button("View development roadmap")) Application.OpenURL(RepoUrl + "/blob/main/ROADMAP.md");
            Wrap("Original third-party projects retain their individual attribution and licenses. The optimizer does not bypass official SDK checks.");
        }

        private static void Creator(string name, string role, string url)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label(name, EditorStyles.boldLabel); Wrap(role);
                if (GUILayout.Button("GitHub profile")) Application.OpenURL(url);
            }
        }

        private string PackageVersion(string name)
        {
            try
            {
                if (versions == null) versions = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().GroupBy(p => p.name).ToDictionary(g => g.Key, g => g.First().version);
                return versions.TryGetValue(name, out string version) ? version : "Not detected";
            }
            catch { return "Unavailable"; }
        }

        private static bool IsWithinProjectContent(string path)
        {
            string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string assets = Path.GetFullPath(Application.dataPath);
            string packages = Path.Combine(Directory.GetParent(assets).FullName, "Packages");
            return IsWithin(full, assets) || IsWithin(full, packages);
        }
        private static bool IsWithin(string path, string root) => string.Equals(path, root, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

        // Only capture the fields changed by the tool so unrelated platform settings are preserved.
        private sealed class AndroidSnapshot
        {
            internal bool Overridden, Crunch;
            internal int Max;
            internal TextureImporterFormat Format;
            internal TextureImporterCompression Compression;
            internal static AndroidSnapshot From(TextureImporterPlatformSettings s) => new AndroidSnapshot
            {
                Overridden = s.overridden, Crunch = s.crunchedCompression, Max = s.maxTextureSize, Format = s.format, Compression = s.textureCompression
            };
            internal bool Same(TextureImporterPlatformSettings s) => Overridden == s.overridden && Crunch == s.crunchedCompression &&
                Max == s.maxTextureSize && Format == s.format && Compression == s.textureCompression;
            internal void Apply(TextureImporterPlatformSettings s)
            {
                s.overridden = Overridden; s.crunchedCompression = Crunch; s.maxTextureSize = Max;
                s.format = Format; s.textureCompression = Compression;
            }
        }
        private sealed class RollbackTexture
        {
            internal readonly string Guid;
            internal readonly AndroidSnapshot Before, After;
            internal RollbackTexture(string guid, AndroidSnapshot before, AndroidSnapshot after) { Guid = guid; Before = before; After = after; }
        }
        private void RestoreLastChanges()
        {
            if (lastRollback.Count == 0 || !EditorUtility.DisplayDialog("Restore Android importer settings", "Restore only the fields changed by the last successful apply operation. Assets changed since then are skipped. Original .meta backups remain available.", "Restore", "Cancel")) return;
            var skipped = new List<string>();
            for (int i = lastRollback.Count - 1; i >= 0; i--)
            {
                var entry = lastRollback[i]; string path = AssetDatabase.GUIDToAssetPath(entry.Guid);
                try
                {
                    if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) { skipped.Add(entry.Guid); continue; }
                    var current = importer.GetPlatformTextureSettings(AndroidPlatform);
                    if (!entry.After.Same(current)) { skipped.Add(path); continue; }
                    entry.Before.Apply(current); current.name = AndroidPlatform;
                    importer.SetPlatformTextureSettings(current); importer.SaveAndReimport();
                    lastRollback.RemoveAt(i);
                }
                catch (Exception ex) { skipped.Add(path + ": " + ex.Message); }
            }
            InvalidateScan();
            EditorUtility.DisplayDialog("Restore complete", skipped.Count == 0 ? "Android settings restored." : "Skipped or failed (review backups):\n" + string.Join("\n", skipped), "OK");
        }
    }
}
