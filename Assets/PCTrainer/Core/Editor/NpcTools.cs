using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PCTrainer.Building
{
    /// <summary>
    /// NPC pipeline. [ANIMATION]
    ///  1. Put the T-pose character in   Assets/PCTrainer/NPC/Models/     -> rig set to Humanoid automatically.
    ///  2. Put the animation FBX files in Assets/PCTrainer/NPC/Animations/ (Idle, Walking, Talking, Pointing, Typing, Waving).
    ///  3. PC Trainer > PNJ > Créer l'Animator Controller.
    ///  4. Select the character model, then PC Trainer > PNJ > Utiliser le modèle sélectionné. Rebuild the scenes.
    /// </summary>
    public class NpcModelPostprocessor : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Replace('\\', '/').Contains("/PCTrainer/NPC/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = assetPath.Contains("/Animations/");
        }

        void OnPreprocessAnimation()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("/PCTrainer/NPC/Animations/")) return;
            var mi = (ModelImporter)assetImporter;
            string n = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            bool loop = !(n.Contains("point") || n.Contains("wave"));
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.loopTime = loop;
                c.lockRootRotation = true;
                c.lockRootHeightY = true;
                c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = true;
                c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = clips;
        }
    }

    public static class NpcTools
    {
        public const string NpcRoot = "Assets/PCTrainer/NPC";
        public const string ControllerPath = NpcRoot + "/NPC_Controller.controller";

        [MenuItem("PC Trainer/PNJ/Créer les dossiers PNJ", priority = 40)]
        public static void CreateFolders()
        {
            PCTBuild.EnsureFolder(NpcRoot + "/Models");
            PCTBuild.EnsureFolder(NpcRoot + "/Animations");
            AssetDatabase.Refresh();
            EditorUtility.RevealInFinder(NpcRoot + "/Models");
        }

        public static readonly string[] ModelSlots = { "NPC_Model", "NPC_Model_2", "NPC_Model_3" };

        /// <summary>Humanoid characters found in NPC/Models (Remy first). Fixes the rig type if needed.</summary>
        public static List<GameObject> FindModels()
        {
            var list = new List<GameObject>();
            var guids = new List<string>();
            if (AssetDatabase.IsValidFolder(NpcRoot + "/Models"))
                guids.AddRange(AssetDatabase.FindAssets("t:Model", new[] { NpcRoot + "/Models" }));
            // Also accept a "Remy" model imported anywhere else in the project
            foreach (var g in AssetDatabase.FindAssets("Remy t:Model"))
                if (!guids.Contains(g) && AssetDatabase.GUIDToAssetPath(g).StartsWith("Assets/")) guids.Add(g);
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is ModelImporter mi && mi.animationType != ModelImporterAnimationType.Human)
                {
                    mi.animationType = ModelImporterAnimationType.Human;
                    mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    mi.SaveAndReimport();
                }
                var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                if (avatar == null || !avatar.isHuman) { Debug.LogWarning($"[PC Trainer] {path} : avatar Humanoid invalide (vérifiez le rig dans l'Inspector)."); continue; }
                list.Add(go);
            }
            return list.OrderBy(g => g.name.ToLowerInvariant().Contains("remy") ? 0 : 1).ThenBy(g => g.name).ToList();
        }

        /// <summary>One click: generated animations + Animator Controller + library slots, then rebuild the scenes.</summary>
        [MenuItem("PC Trainer/PNJ/Configurer automatiquement les PNJ", priority = 39)]
        public static void AutoSetupFromMenu() => AutoSetup(true);

        public static bool AutoSetup(bool askRebuild)
        {
            var models = FindModels();
            if (models.Count == 0)
            {
                EditorUtility.DisplayDialog("PC Trainer", "Aucun personnage Humanoid trouvé dans\n" + NpcRoot + "/Models", "OK");
                return false;
            }
            // Remy is used for every NPC (Karim, Sonia, customers, Rania) when present
            var remy = models.FirstOrDefault(m => m.name.ToLowerInvariant().Contains("remy"));
            if (remy != null) models = new List<GameObject> { remy };

            var lib = PrefabLibrary.Instance;
            for (int i = 0; i < ModelSlots.Length; i++)
                lib.Ensure(ModelSlots[i], "Personnage PNJ (variante " + (i + 1) + ")").prefab = models[i % models.Count];
            EditorUtility.SetDirty(lib);

            bool hasClips = AssetDatabase.FindAssets("t:AnimationClip", new[] { NpcRoot + "/Animations" }).Length > 0;
            if (!hasClips && !NpcAnimationBaker.Bake(models[0])) return false;
            if (!CreateController(false)) return false;
            AssetDatabase.SaveAssets();

            if (askRebuild && EditorUtility.DisplayDialog("PC Trainer",
                    $"{models.Count} PNJ configurés ({string.Join(", ", models.Select(m => m.name))}).\nReconstruire toutes les scènes maintenant ?", "Reconstruire", "Plus tard")
                && UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                BuildMenu.Run(BuildMenu.Builders());
            return true;
        }

        [InitializeOnLoadMethod]
        static void OfferSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                if (File.Exists(ControllerPath) || SessionState.GetBool("PCT_NpcOffer", false)) return;
                if (!AssetDatabase.IsValidFolder(NpcRoot + "/Models") || AssetDatabase.FindAssets("t:Model", new[] { NpcRoot + "/Models" }).Length == 0) return;
                SessionState.SetBool("PCT_NpcOffer", true);
                if (EditorUtility.DisplayDialog("PC Trainer", "Personnages PNJ détectés.\nGénérer leurs animations et les placer dans les scènes ?", "Oui", "Plus tard"))
                    AutoSetup(true);
            };
        }

        [MenuItem("PC Trainer/PNJ/Diagnostic", priority = 45)]
        public static void Diagnostic()
        {
            var sb = new System.Text.StringBuilder();
            var models = FindModels();
            sb.AppendLine($"Personnages Humanoid trouvés : {models.Count}");
            foreach (var m in models)
            {
                string path = AssetDatabase.GetAssetPath(m);
                var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                sb.AppendLine($"  • {path}  (rig : {(mi ? mi.animationType.ToString() : "?")})");
            }
            var lib = PrefabLibrary.Instance;
            foreach (var slot in ModelSlots)
            {
                var e = lib.Ensure(slot);
                sb.AppendLine($"Emplacement {slot} : {(e.prefab ? e.prefab.name : "VIDE")}");
            }
            sb.AppendLine($"Animator Controller : {(File.Exists(ControllerPath) ? "OK" : "ABSENT")}");
            int clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { NpcRoot + "/Animations" }).Length;
            sb.AppendLine($"Animations : {clips}");
            sb.AppendLine("");
            sb.AppendLine("PNJ de la scène ouverte :");
            foreach (var npc in Resources.FindObjectsOfTypeAll<NpcAgent>().Where(n => n.gameObject.scene.IsValid()))
            {
                var anim = npc.GetComponentInChildren<Animator>(true);
                bool placeholder = npc.GetComponentInChildren<NpcProceduralAnimator>(true) != null;
                int renderers = npc.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length;
                sb.AppendLine($"  • {npc.name} : {(placeholder ? "corps provisoire" : "modèle 3D")}, {renderers} SkinnedMesh, " +
                              $"Animator {(anim && anim.runtimeAnimatorController ? "OK" : "sans controller")}");
            }
            Debug.Log("[PC Trainer] Diagnostic PNJ\n" + sb);
            EditorUtility.DisplayDialog("PC Trainer — Diagnostic PNJ", sb.ToString(), "OK");
        }

        [MenuItem("PC Trainer/PNJ/Créer l'Animator Controller", priority = 41)]
        static void CreateControllerFromMenu() => CreateController(true);

        public static bool CreateController(bool interactive)
        {
            PCTBuild.EnsureFolder(NpcRoot + "/Animations");
            var clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { NpcRoot + "/Animations" })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>())
                .Where(c => !c.name.StartsWith("__preview__"))
                .ToList();

            AnimationClip Find(params string[] keys) =>
                clips.FirstOrDefault(c => keys.Any(k => c.name.ToLowerInvariant().Contains(k)));

            var idle = Find("idle", "breath");
            var walk = Find("walk");
            var talk = Find("talk", "speak", "explain");
            var point = Find("point");
            var work = Find("typ", "work", "fix", "repair");
            var wave = Find("wave", "greet", "hello");

            if (idle == null || walk == null)
            {
                if (!interactive) { Debug.LogError("[PC Trainer] Animations Idle / Walking introuvables."); return false; }
                EditorUtility.DisplayDialog("PC Trainer",
                    "Il faut au minimum une animation « Idle » et une « Walking » dans\n" + NpcRoot + "/Animations\n\n" +
                    $"Clips trouvés : {clips.Count}", "OK");
                return false;
            }

            AssetDatabase.DeleteAsset(ControllerPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Talk", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Point", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Wave", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Working", AnimatorControllerParameterType.Bool);

            var sm = ctrl.layers[0].stateMachine;
            var loco = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, 1.6f);
            sm.defaultState = loco;

            void Gesture(string param, AnimationClip clip)
            {
                if (clip == null) return;
                var st = sm.AddState(param, new Vector3(450f, 60f * sm.states.Length, 0f));
                st.motion = clip;
                var tIn = sm.AddAnyStateTransition(st);
                tIn.AddCondition(AnimatorConditionMode.If, 0f, param);
                tIn.duration = 0.2f;
                tIn.canTransitionToSelf = false;
                var tOut = st.AddTransition(loco);
                tOut.hasExitTime = true;
                tOut.exitTime = 0.9f;
                tOut.duration = 0.25f;
            }
            Gesture("Talk", talk);
            Gesture("Point", point);
            Gesture("Wave", wave);

            if (work != null)
            {
                var st = sm.AddState("Work", new Vector3(450f, -80f, 0f));
                st.motion = work;
                var tIn = sm.AddAnyStateTransition(st);
                tIn.AddCondition(AnimatorConditionMode.If, 0f, "Working");
                tIn.duration = 0.25f;
                tIn.canTransitionToSelf = false;
                var tOut = st.AddTransition(loco);
                tOut.AddCondition(AnimatorConditionMode.IfNot, 0f, "Working");
                tOut.duration = 0.25f;
            }

            AssetDatabase.SaveAssets();
            if (!interactive) return true;
            Selection.activeObject = ctrl;
            EditorUtility.DisplayDialog("PC Trainer",
                "Animator Controller créé :\n" + ControllerPath + "\n\n" +
                $"Idle : {idle.name}\nWalk : {walk.name}\nTalk : {(talk ? talk.name : "-")}\nPoint : {(point ? point.name : "-")}\n" +
                $"Work : {(work ? work.name : "-")}\nWave : {(wave ? wave.name : "-")}", "OK");
            return true;
        }

        [MenuItem("PC Trainer/PNJ/Utiliser le modèle sélectionné pour les PNJ", priority = 42)]
        public static void UseSelected()
        {
            var go = Selection.activeObject as GameObject;
            if (go == null || !AssetDatabase.Contains(go))
            {
                EditorUtility.DisplayDialog("PC Trainer", "Sélectionnez d'abord le modèle FBX du personnage dans la fenêtre Project.", "OK");
                return;
            }
            var lib = PrefabLibrary.Instance;
            lib.Ensure("NPC_Model").prefab = go;
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("PC Trainer", $"« {go.name} » sera utilisé pour tous les PNJ.\nReconstruisez les scènes (PC Trainer > Construire toutes les scènes).", "OK");
        }
    }
}
