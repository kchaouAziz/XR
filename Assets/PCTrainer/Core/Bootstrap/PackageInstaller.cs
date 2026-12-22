using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace PCTrainer.Bootstrap
{
    /// <summary>
    /// Runs as soon as the package is imported (this assembly has no dependency, so it always compiles).
    /// Installs the Input System and AI Navigation packages if they are missing, and makes sure the
    /// new Input System is enabled. The rest of PC Trainer compiles only once both packages are present.
    /// </summary>
    [InitializeOnLoad]
    static class PackageInstaller
    {
        const string InputSystem = "com.unity.inputsystem";
        const string AINavigation = "com.unity.ai.navigation";

        static PackageInstaller()
        {
            EditorApplication.delayCall += Check;
        }

        [MenuItem("PC Trainer/Vérifier les packages requis", priority = 100)]
        static void CheckFromMenu()
        {
            SessionState.SetBool("PCT_PackagesChecked", false);
            Check();
        }

        static void Check()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool("PCT_PackagesChecked", false)) return;
            SessionState.SetBool("PCT_PackagesChecked", true);

            bool hasInput = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/" + InputSystem + "/package.json") != null;
            bool hasNav = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/" + AINavigation + "/package.json") != null;

            if (!hasInput || !hasNav)
            {
                string missing = (!hasInput ? "\n• Input System" : "") + (!hasNav ? "\n• AI Navigation" : "");
                if (EditorUtility.DisplayDialog("PC Trainer",
                        "Packages requis manquants :" + missing + "\n\nLes installer maintenant ?", "Installer", "Annuler"))
                {
                    var toAdd = new System.Collections.Generic.List<string>();
                    if (!hasInput) toAdd.Add(InputSystem);
                    if (!hasNav) toAdd.Add(AINavigation);
                    Client.AddAndRemove(toAdd.ToArray(), null);
                    Debug.Log("[PC Trainer] Installation des packages : " + string.Join(", ", toAdd));
                }
                return;
            }

            CheckActiveInputHandling();
        }

        /// <summary>0 = old Input Manager only, 1 = Input System only, 2 = both.</summary>
        static void CheckActiveInputHandling()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue != 0) return;

            if (EditorUtility.DisplayDialog("PC Trainer",
                    "Le projet utilise seulement l'ancien Input Manager.\nPC Trainer a besoin du nouvel Input System.\n\n" +
                    "Passer en mode « Both » ? (Unity devra redémarrer)", "Oui", "Non"))
            {
                prop.intValue = 2;
                so.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                if (EditorUtility.DisplayDialog("PC Trainer", "Redémarrer Unity maintenant ?", "Redémarrer", "Plus tard"))
                    EditorApplication.OpenProject(System.IO.Directory.GetCurrentDirectory());
            }
        }
    }
}
