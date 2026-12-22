using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Procedural animation for the temporary NPC body (walk cycle, talk, point, work, wave).
    /// Replaced by the Animator Controller once a rigged model is assigned. [ANIMATION] [TRANSFORMATIONS]
    /// </summary>
    public class NpcProceduralAnimator : MonoBehaviour
    {
        public NpcAgent npc;
        public Transform body, head, leftArm, rightArm, leftLeg, rightLeg;

        float phase;
        Vector3 bodyBase;

        void Start()
        {
            if (!npc) npc = GetComponentInParent<NpcAgent>();
            if (body) bodyBase = body.localPosition;
        }

        void LateUpdate()
        {
            float t = Time.time;
            float speed = npc ? npc.Speed : 0f;
            float k = Mathf.Clamp01(speed / 1.6f);
            if (k > 0.05f) phase += Time.deltaTime * (4f + speed * 3.5f);
            float swing = Mathf.Sin(phase) * 35f * k;

            Set(leftLeg, swing, 0f);
            Set(rightLeg, -swing, 0f);

            float la = -swing * 0.8f, ra = swing * 0.8f, raz = 0f, laz = 0f;
            var g = npc ? npc.Gesture : NpcGesture.None;
            switch (g)
            {
                case NpcGesture.Talk: ra = -35f + Mathf.Sin(t * 6f) * 18f; la = -10f + Mathf.Sin(t * 5f + 1f) * 8f; break;
                case NpcGesture.Point: ra = -88f; break;
                case NpcGesture.Work: ra = -60f + Mathf.Sin(t * 9f) * 12f; la = -60f + Mathf.Sin(t * 9f + 2f) * 12f; break;
                case NpcGesture.Wave: ra = 0f; raz = 155f + Mathf.Sin(t * 10f) * 20f; break;
                case NpcGesture.Angry: ra = -25f + Mathf.Sin(t * 14f) * 15f; la = -25f + Mathf.Sin(t * 14f + 1.5f) * 15f; break;
            }
            Set(leftArm, la, -laz);
            Set(rightArm, ra, raz);

            if (body) body.localPosition = bodyBase + Vector3.up * (Mathf.Abs(Mathf.Sin(phase)) * 0.03f * k + Mathf.Sin(t * 2f) * 0.004f);
            if (head) head.localRotation = Quaternion.Slerp(head.localRotation,
                Quaternion.Euler(g == NpcGesture.Talk ? Mathf.Sin(t * 7f) * 6f : 0f, g == NpcGesture.Angry ? Mathf.Sin(t * 9f) * 15f : 0f, 0f),
                10f * Time.deltaTime);
        }

        static void Set(Transform limb, float x, float z)
        {
            if (!limb) return;
            limb.localRotation = Quaternion.Slerp(limb.localRotation, Quaternion.Euler(x, 0f, z), 12f * Time.deltaTime);
        }
    }
}
