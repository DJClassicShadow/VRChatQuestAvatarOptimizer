using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace DJClassicShadow.AvatarOptimization
{
    // Interoperate with the known Nevermore 0.8.3 workspace adapter only.
    // Never writes Nevermore preferences, never patches VRChat SDK validation,
    // never replaces a global GUI callback. A short lease expires if this guard stops.
    [InitializeOnLoad]
    internal static class NevermoreStyleCompatibility
    {
        private const string Preference = "DJClassicShadow.QuestAvatarOptimizer.PauseNevermore";
        private const string MenuPath = "Tools/VRChat/Quest Avatar Optimizer - Pause Nevermore while focused";
        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static FieldInfo nextTick;
        private static MethodInfo restore;
        private static bool resolved;
        private static bool leased;
        private static double leaseUntil;
        private static double nextCheck;
        private static string status = "Waiting for optimizer focus.";

        static NevermoreStyleCompatibility()
        {
            EditorApplication.update += Update;
            AssemblyReloadEvents.beforeAssemblyReload += Release;
            EditorApplication.quitting += Release;
        }

        internal static bool Enabled => EditorPrefs.GetBool(Preference, true);
        internal static string Status => status;

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            EditorPrefs.SetBool(Preference, !Enabled);
            if (!Enabled) Release();
            nextCheck = 0;
            Update();
        }

        [MenuItem(MenuPath, true)]
        private static bool Validate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        private static bool FindAdapter()
        {
            if (resolved) return nextTick != null && restore != null;
            resolved = true;
            try
            {
                var assembly = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetName().Name == "Nevermore.Editor");
                if (assembly == null) { status = "Nevermore not detected."; return false; }
                var type = assembly.GetType("Nevermore.UiToolkitStyling", false);
                if (type == null) { status = "Nevermore adapter version not recognized. Use floating safe mode or disable Nevermore styling manually."; return false; }
                nextTick = type.GetField("next", StaticFlags);
                restore = type.GetMethod("Restore", StaticFlags, null, Type.EmptyTypes, null);
                if (nextTick == null || nextTick.FieldType != typeof(double) || nextTick.IsInitOnly ||
                    restore == null || restore.ReturnType != typeof(void))
                {
                    nextTick = null; restore = null;
                    status = "Nevermore adapter version not recognized. Use floating safe mode or disable styling manually.";
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                nextTick = null; restore = null;
                status = "Nevermore compatibility unavailable: " + ex.Message;
                return false;
            }
        }

        private static void Update()
        {
            if (!Enabled || EditorApplication.isCompiling || BuildPipeline.isBuildingPlayer ||
                !(EditorWindow.focusedWindow is QuestAvatarOptimizerWindow))
            {
                Release();
                return;
            }
            double now = EditorApplication.timeSinceStartup;
            if (now < nextCheck) return;
            nextCheck = now + .12;
            if (!FindAdapter()) return;
            try
            {
                double current = (double)nextTick.GetValue(null);
                // Restore the native styles before leasing the adapter's next scan time.
                // Preference changes may reset the timer; reacquire only while focused.
                if (!leased || current != leaseUntil)
                    restore.Invoke(null, null);
                leaseUntil = now + .75;
                nextTick.SetValue(null, leaseUntil);
                leased = true;
                status = "Nevermore workspace backgrounds temporarily paused while the optimizer is focused.";
            }
            catch (Exception ex)
            {
                Release();
                status = "Nevermore compatibility unavailable: " + ex.GetBaseException().Message;
                resolved = true; nextTick = null; restore = null;
            }
        }

        private static void Release()
        {
            if (!leased) return;
            try
            {
                // Only clear the timer if it is still the value owned by our lease.
                if (nextTick != null && (double)nextTick.GetValue(null) == leaseUntil)
                    nextTick.SetValue(null, 0d);
            }
            catch { /* The short lease expires naturally if the adapter changed. */ }
            finally
            {
                leased = false;
                nextCheck = 0;
                status = "Nevermore workspace styling resumed; focus the optimizer to pause again.";
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            }
        }
    }
}
