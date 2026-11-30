using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;

// Keeps the project building with or without the Firebase Analytics SDK:
// - turns the FIREBASE_ANALYTICS define on for Android while Firebase.Analytics.dll is in the project, and off when it
//   is not, so GameAnalytics only calls Firebase when the SDK is there (WebGL never gets the define);
// - keeps Firebase's plugins imported under Assets out of the WebGL build, which Firebase does not support.
[InitializeOnLoad]
static class FirebaseSetup
{
    const string Define = "FIREBASE_ANALYTICS";

    static FirebaseSetup() => EditorApplication.delayCall += Apply;

    static void Apply()
    {
        var importers = PluginImporter.GetAllImporters();
        bool present = importers.Any(p => Path.GetFileName(p.assetPath) == "Firebase.Analytics.dll");

        var target = NamedBuildTarget.Android;
        PlayerSettings.GetScriptingDefineSymbols(target, out string[] defines);
        if (present != defines.Contains(Define))
        {
            PlayerSettings.SetScriptingDefineSymbols(target,
                present ? defines.Append(Define).ToArray() : defines.Where(d => d != Define).ToArray());
        }

        if (!present) return;
        foreach (var p in importers)
        {
            // Packages are read-only, so only plugins imported into Assets (the .unitypackage route) can be changed.
            if (!p.assetPath.StartsWith("Assets/") || !Path.GetFileName(p.assetPath).StartsWith("Firebase")) continue;
            bool changed = false;
            if (p.GetCompatibleWithAnyPlatform())
            {
                if (!p.GetExcludeFromAnyPlatform(BuildTarget.WebGL))
                {
                    p.SetExcludeFromAnyPlatform(BuildTarget.WebGL, true);
                    changed = true;
                }
            }
            else if (p.GetCompatibleWithPlatform(BuildTarget.WebGL))
            {
                p.SetCompatibleWithPlatform(BuildTarget.WebGL, false);
                changed = true;
            }
            if (changed) p.SaveAndReimport();
        }
    }
}
