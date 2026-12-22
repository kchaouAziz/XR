using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PCTrainer.Building
{
    /// <summary>
    /// [ANIMATION] Generates Humanoid animation clips by code (no Mixamo needed).
    /// The T-pose model is posed bone by bone (directions expressed in the character's own up / forward / right axes),
    /// each frame is converted to Humanoid muscles with HumanPoseHandler and written as muscle curves.
    /// Humanoid clips are retargeted automatically to every Humanoid character.
    /// Clips: Idle, Walking, Talking, Pointing, Typing, Waving.
    /// </summary>
    public static class NpcAnimationBaker
    {
        public const string OutFolder = NpcTools.NpcRoot + "/Animations/Generated";
        const float Fps = 30f;

        delegate void PoseFn(Rig r, float t, float length);

        struct ClipDef
        {
            public string name;
            public float length;
            public bool loop;
            public PoseFn pose;
        }

        static readonly ClipDef[] Clips =
        {
            new ClipDef { name = "Idle", length = 3f, loop = true, pose = Idle },
            new ClipDef { name = "Walking", length = 1.0f, loop = true, pose = Walk },
            new ClipDef { name = "Talking", length = 2.4f, loop = true, pose = Talk },
            new ClipDef { name = "Pointing", length = 2.0f, loop = false, pose = Point },
            new ClipDef { name = "Typing", length = 1.2f, loop = true, pose = Work },
            new ClipDef { name = "Waving", length = 2.4f, loop = false, pose = Wave },
        };

        [MenuItem("PC Trainer/PNJ/Générer les animations par code", priority = 43)]
        static void BakeFromMenu()
        {
            var models = NpcTools.FindModels();
            if (models.Count == 0)
            {
                EditorUtility.DisplayDialog("PC Trainer", "Aucun personnage Humanoid dans " + NpcTools.NpcRoot + "/Models.", "OK");
                return;
            }
            if (Bake(models[0])) EditorUtility.DisplayDialog("PC Trainer", "Animations générées dans\n" + OutFolder, "OK");
        }

        public static bool Bake(GameObject modelAsset)
        {
            var inst = (GameObject)Object.Instantiate(modelAsset);
            inst.hideFlags = HideFlags.HideAndDontSave;
            inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            try
            {
                var anim = inst.GetComponentInChildren<Animator>();
                if (anim == null || anim.avatar == null || !anim.avatar.isHuman)
                {
                    Debug.LogError($"[PC Trainer] {modelAsset.name} n'a pas d'avatar Humanoid valide : impossible de générer les animations.");
                    return false;
                }
                var rig = new Rig(anim);
                PCTBuild.EnsureFolder(OutFolder);
                foreach (var def in Clips) Write(def, rig);
                rig.Reset();
                AssetDatabase.SaveAssets();
                Debug.Log($"[PC Trainer] {Clips.Length} animations générées à partir de {modelAsset.name}.");
                return true;
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        static void Write(ClipDef def, Rig rig)
        {
            var handler = new HumanPoseHandler(rig.anim.avatar, rig.anim.transform);
            var pose = new HumanPose();
            int frames = Mathf.CeilToInt(def.length * Fps) + 1;
            int mCount = HumanTrait.MuscleCount;
            var muscleKeys = new List<Keyframe>[mCount];
            for (int m = 0; m < mCount; m++) muscleKeys[m] = new List<Keyframe>(frames);
            var rootKeys = new List<Keyframe>[7];
            for (int k = 0; k < 7; k++) rootKeys[k] = new List<Keyframe>(frames);

            for (int f = 0; f < frames; f++)
            {
                float t = Mathf.Min(f / Fps, def.length);
                rig.Reset();
                def.pose(rig, t, def.length);
                handler.GetHumanPose(ref pose);
                for (int m = 0; m < mCount; m++) muscleKeys[m].Add(new Keyframe(t, pose.muscles[m]));
                Vector3 p = pose.bodyPosition;
                Quaternion q = pose.bodyRotation;
                rootKeys[0].Add(new Keyframe(t, p.x));
                rootKeys[1].Add(new Keyframe(t, p.y));
                rootKeys[2].Add(new Keyframe(t, p.z));
                rootKeys[3].Add(new Keyframe(t, q.x));
                rootKeys[4].Add(new Keyframe(t, q.y));
                rootKeys[5].Add(new Keyframe(t, q.z));
                rootKeys[6].Add(new Keyframe(t, q.w));
            }
            handler.Dispose();

            string path = $"{OutFolder}/{def.name}.anim";
            AssetDatabase.DeleteAsset(path);
            var clip = new AnimationClip { name = def.name, frameRate = Fps };
            for (int m = 0; m < mCount; m++)
            {
                string prop = CurveName(HumanTrait.MuscleName[m]);
                if (prop == null) continue;
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), prop), Smooth(muscleKeys[m]));
            }
            string[] rootNames = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
            for (int k = 0; k < 7; k++)
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), rootNames[k]), Smooth(rootKeys[k]));

            var s = AnimationUtility.GetAnimationClipSettings(clip);
            s.loopTime = def.loop;
            s.loopBlendOrientation = true;
            s.loopBlendPositionY = true;
            s.loopBlendPositionXZ = true;
            s.keepOriginalOrientation = true;
            s.keepOriginalPositionY = true;
            s.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, s);
            AssetDatabase.CreateAsset(clip, path);
        }

        static AnimationCurve Smooth(List<Keyframe> keys)
        {
            var c = new AnimationCurve(keys.ToArray());
            for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
            return c;
        }

        /// <summary>Muscle name → clip property name. Fingers, eyes and jaw are left to their neutral value.</summary>
        static string CurveName(string muscle)
        {
            foreach (var skip in new[] { "Thumb", "Index", "Middle", "Ring", "Little", "Eye", "Jaw" })
                if (muscle.Contains(skip)) return null;
            return muscle;
        }

        // ================================================================== rig helper
        class Rig
        {
            public readonly Animator anim;
            public Transform hips, spine, chest, neck, head;
            public Transform lUpperArm, lLowerArm, lHand, rUpperArm, rLowerArm, rHand;
            public Transform lUpperLeg, lLowerLeg, lFoot, rUpperLeg, rLowerLeg, rFoot;
            public Vector3 U, F, R;
            readonly Dictionary<Transform, Quaternion> restRot = new Dictionary<Transform, Quaternion>();
            readonly Vector3 restHipsPos;

            public Rig(Animator a)
            {
                anim = a;
                Transform B(HumanBodyBones b) => a.GetBoneTransform(b);
                hips = B(HumanBodyBones.Hips);
                spine = B(HumanBodyBones.Spine);
                chest = B(HumanBodyBones.Chest);
                neck = B(HumanBodyBones.Neck);
                head = B(HumanBodyBones.Head);
                lUpperArm = B(HumanBodyBones.LeftUpperArm); lLowerArm = B(HumanBodyBones.LeftLowerArm); lHand = B(HumanBodyBones.LeftHand);
                rUpperArm = B(HumanBodyBones.RightUpperArm); rLowerArm = B(HumanBodyBones.RightLowerArm); rHand = B(HumanBodyBones.RightHand);
                lUpperLeg = B(HumanBodyBones.LeftUpperLeg); lLowerLeg = B(HumanBodyBones.LeftLowerLeg); lFoot = B(HumanBodyBones.LeftFoot);
                rUpperLeg = B(HumanBodyBones.RightUpperLeg); rLowerLeg = B(HumanBodyBones.RightLowerLeg); rFoot = B(HumanBodyBones.RightFoot);

                foreach (var t in a.GetComponentsInChildren<Transform>(true)) restRot[t] = t.localRotation;
                restHipsPos = hips.localPosition;

                U = Vector3.up;
                Vector3 right = rUpperArm.position - lUpperArm.position;
                right.y = 0f;
                R = right.sqrMagnitude > 1e-6f ? right.normalized : Vector3.right;
                F = Vector3.Cross(R, U).normalized;
            }

            public void Reset()
            {
                foreach (var kv in restRot) if (kv.Key) kv.Key.localRotation = kv.Value;
                hips.localPosition = restHipsPos;
            }

            /// <summary>Direction from components: up, forward, side (side > 0 = outwards for that body side).</summary>
            public Vector3 V(float up, float fwd, float side, int s) => (U * up + F * fwd + R * (side * s)).normalized;

            /// <summary>Rotates "bone" so that the segment bone → child points along dir.</summary>
            public void Aim(Transform bone, Transform child, Vector3 dir)
            {
                if (!bone || !child) return;
                Vector3 d = child.position - bone.position;
                if (d.sqrMagnitude < 1e-8f) return;
                bone.rotation = Quaternion.FromToRotation(d, dir) * bone.rotation;
            }

            /// <summary>Leans a bone forward (degrees, negative = backwards).</summary>
            public void Lean(Transform bone, float deg)
            {
                if (!bone) return;
                float a = deg * Mathf.Deg2Rad;
                bone.rotation = Quaternion.FromToRotation(U, U * Mathf.Cos(a) + F * Mathf.Sin(a)) * bone.rotation;
            }

            /// <summary>Turns a bone around the vertical axis (degrees, positive = towards the character's right).</summary>
            public void Turn(Transform bone, float deg)
            {
                if (!bone) return;
                float a = deg * Mathf.Deg2Rad;
                bone.rotation = Quaternion.FromToRotation(F, F * Mathf.Cos(a) + R * Mathf.Sin(a)) * bone.rotation;
            }

            public void Arm(int s, Vector3 upper, Vector3 lower)
            {
                if (s < 0) { Aim(lUpperArm, lLowerArm, upper); Aim(lLowerArm, lHand, lower); }
                else { Aim(rUpperArm, rLowerArm, upper); Aim(rLowerArm, rHand, lower); }
            }

            public void Leg(int s, Vector3 upper, Vector3 lower)
            {
                if (s < 0) { Aim(lUpperLeg, lLowerLeg, upper); Aim(lLowerLeg, lFoot, lower); }
                else { Aim(rUpperLeg, rLowerLeg, upper); Aim(rLowerLeg, rFoot, lower); }
            }
        }

        // ================================================================== poses
        const float TwoPi = Mathf.PI * 2f;

        static Vector3 IdleUpperArm(Rig r, int s, float breath) => r.V(-1f, 0.06f, 0.2f + breath * 0.02f, s);
        static Vector3 IdleLowerArm(Rig r, int s) => r.V(-1f, 0.28f, 0.06f, s);

        static void StandingLegs(Rig r)
        {
            r.Leg(-1, r.V(-1f, 0.02f, 0.06f, -1), r.V(-1f, -0.02f, 0.04f, -1));
            r.Leg(1, r.V(-1f, 0.02f, 0.06f, 1), r.V(-1f, -0.02f, 0.04f, 1));
        }

        static void Idle(Rig r, float t, float len)
        {
            float b = Mathf.Sin(TwoPi * t / len);
            r.Lean(r.spine, 2f + b * 0.8f);
            r.Lean(r.chest, b * 0.6f);
            r.Turn(r.head, Mathf.Sin(TwoPi * t / len) * 6f);
            StandingLegs(r);
            r.Arm(-1, IdleUpperArm(r, -1, b), IdleLowerArm(r, -1));
            r.Arm(1, IdleUpperArm(r, 1, -b), IdleLowerArm(r, 1));
        }

        static void Walk(Rig r, float t, float len)
        {
            float ph = TwoPi * t / len;
            float sn = Mathf.Sin(ph), cs = Mathf.Cos(ph);
            r.hips.position += r.U * (0.025f * Mathf.Cos(2f * ph));
            r.Turn(r.hips, sn * 4f);
            r.Lean(r.spine, 4f);
            r.Turn(r.chest, -sn * 6f);

            Vector3 thighL = r.V(-1f, 0.5f * sn, 0.05f, -1);
            Vector3 thighR = r.V(-1f, -0.5f * sn, 0.05f, 1);
            Vector3 shinL = (thighL - r.F * (0.15f + 0.75f * Mathf.Max(0f, cs))).normalized;
            Vector3 shinR = (thighR - r.F * (0.15f + 0.75f * Mathf.Max(0f, -cs))).normalized;
            r.Leg(-1, thighL, shinL);
            r.Leg(1, thighR, shinR);

            Vector3 armL = r.V(-1f, -0.38f * sn, 0.15f, -1);
            Vector3 armR = r.V(-1f, 0.38f * sn, 0.15f, 1);
            r.Arm(-1, armL, (armL + r.F * 0.4f).normalized);
            r.Arm(1, armR, (armR + r.F * 0.4f).normalized);
        }

        static void Talk(Rig r, float t, float len)
        {
            float w = TwoPi * t / len;
            r.Lean(r.spine, 3f);
            r.Lean(r.head, 5f * Mathf.Sin(2f * w));
            r.Turn(r.head, 4f * Mathf.Sin(w));
            StandingLegs(r);
            r.Arm(1, r.V(-0.75f, 0.45f + 0.15f * Mathf.Sin(2f * w), 0.35f, 1), r.V(0.1f + 0.3f * Mathf.Sin(2f * w), 1f, 0.15f, 1));
            r.Arm(-1, r.V(-0.85f, 0.3f + 0.1f * Mathf.Sin(w + 1f), 0.3f, -1), r.V(-0.15f + 0.15f * Mathf.Sin(w + 1f), 1f, 0.05f, -1));
        }

        static float Envelope(float t, float len, float attack, float release)
        {
            float k = Mathf.Min(Mathf.Clamp01(t / attack), Mathf.Clamp01((len - t) / release));
            return Mathf.SmoothStep(0f, 1f, k);
        }

        static void Point(Rig r, float t, float len)
        {
            float k = Envelope(t, len, 0.4f, 0.5f);
            r.Lean(r.spine, 2f);
            r.Turn(r.head, 12f * k);
            StandingLegs(r);
            r.Arm(-1, IdleUpperArm(r, -1, 0f), IdleLowerArm(r, -1));
            r.Arm(1, Vector3.Slerp(IdleUpperArm(r, 1, 0f), r.V(0.15f, 1f, 0.3f, 1), k), Vector3.Slerp(IdleLowerArm(r, 1), r.V(0.15f, 1f, 0.2f, 1), k));
        }

        static void Work(Rig r, float t, float len)
        {
            float w = TwoPi * t / len;
            r.Lean(r.spine, 10f);
            r.Lean(r.chest, 4f);
            r.Lean(r.head, 12f + 2f * Mathf.Sin(w));
            StandingLegs(r);
            r.Arm(-1, r.V(-0.75f, 0.6f, 0.12f, -1), r.V(-0.35f + 0.1f * Mathf.Sin(4f * w), 1f, -0.25f, -1));
            r.Arm(1, r.V(-0.75f, 0.6f, 0.12f, 1), r.V(-0.35f + 0.1f * Mathf.Sin(4f * w + 1.7f), 1f, -0.25f, 1));
        }

        static void Wave(Rig r, float t, float len)
        {
            float k = Envelope(t, len, 0.35f, 0.45f);
            r.Lean(r.spine, 1f);
            r.Lean(r.head, -4f * k);
            StandingLegs(r);
            r.Arm(-1, IdleUpperArm(r, -1, 0f), IdleLowerArm(r, -1));
            Vector3 upper = Vector3.Slerp(IdleUpperArm(r, 1, 0f), r.V(0.6f, 0.2f, 0.75f, 1), k);
            Vector3 lower = Vector3.Slerp(IdleLowerArm(r, 1), r.V(1f, 0.15f, 0.45f * Mathf.Sin(TwoPi * 2.5f * t), 1), k);
            r.Arm(1, upper, lower);
        }
    }
}
