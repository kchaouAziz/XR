using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PCTrainer.Building
{
    /// <summary>"PC Trainer" menu: builds every installed scene (each scene package brings its own ISceneBuilder).</summary>
    public static class BuildMenu
    {
        public static List<ISceneBuilder> Builders() =>
            TypeCache.GetTypesDerivedFrom<ISceneBuilder>()
                .Where(t => !t.IsAbstract && !t.IsInterface && t.GetConstructor(Type.EmptyTypes) != null)
                .Select(t => (ISceneBuilder)Activator.CreateInstance(t))
                .OrderBy(b => b.Index)
                .ToList();

        [MenuItem("PC Trainer/Construire toutes les scènes", priority = 0)]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Run(Builders());
        }

        public static void Run(IList<ISceneBuilder> builders)
        {
            try
            {
                for (int i = 0; i < builders.Count; i++)
                {
                    var b = builders[i];
                    EditorUtility.DisplayProgressBar("PC Trainer", "Construction : " + b.SceneName, i / (float)builders.Count);
                    try { b.Build(); }
                    catch (Exception e) { Debug.LogError($"[PC Trainer] Erreur pendant la construction de {b.SceneName} : {e}"); }
                }
            }
            finally { EditorUtility.ClearProgressBar(); }

            string menu = PCTBuild.ScenePath(SceneCatalog.MainMenu);
            if (File.Exists(menu)) EditorSceneManager.OpenScene(menu);
            Debug.Log("[PC Trainer] Terminé. Ouvrez 00_MainMenu et appuyez sur Play.");
        }

        /// <summary>After an import, offers to build the scenes that don't exist yet.</summary>
        [InitializeOnLoadMethod]
        static void OfferMissing()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                var missing = Builders().Where(b => !File.Exists(PCTBuild.ScenePath(b.SceneName))).ToList();
                if (missing.Count == 0) return;
                string key = "PCT_Offer_" + string.Join(",", missing.Select(m => m.SceneName));
                if (SessionState.GetBool(key, false)) return;
                SessionState.SetBool(key, true);
                string list = string.Join("\n", missing.Select(m => "• " + m.SceneName));
                if (!EditorUtility.DisplayDialog("PC Trainer", "Scènes à construire :\n" + list + "\n\nLes construire maintenant ?", "Construire", "Plus tard")) return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                Run(missing);
            };
        }
    }
}
