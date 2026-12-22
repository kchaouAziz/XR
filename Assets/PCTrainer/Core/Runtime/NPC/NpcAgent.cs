using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PCTrainer
{
    public enum NpcGesture { None, Talk, Point, Work, Wave, Angry }

    /// <summary>
    /// Shared NPC brain: NavMeshAgent movement + Animator parameters. [AI NAVIGATION] [ANIMATION]
    /// Animator parameters used if present: Speed (float), Talk / Point / Wave (triggers), Working (bool).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class NpcAgent : MonoBehaviour
    {
        public string npcName = "PNJ";

        public NavMeshAgent Agent { get; private set; }
        public Animator Anim { get; private set; }
        public NpcGesture Gesture { get; private set; }
        public bool IsMoving { get; private set; }
        public float Speed => Agent ? Agent.velocity.magnitude : 0f;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int WorkingHash = Animator.StringToHash("Working");
        static readonly int TalkHash = Animator.StringToHash("Talk");
        static readonly int PointHash = Animator.StringToHash("Point");
        static readonly int WaveHash = Animator.StringToHash("Wave");

        readonly HashSet<int> animParams = new HashSet<int>();
        Action onArrive;
        float gestureEnd;
        Vector3? faceTarget;

        void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Anim = GetComponentInChildren<Animator>();
            if (Anim && Anim.runtimeAnimatorController)
            {
                Anim.applyRootMotion = false;
                foreach (var p in Anim.parameters) animParams.Add(p.nameHash);
            }
        }

        /// <summary>Walks to a point of the NavMesh, then calls onArrive.</summary>
        public bool MoveTo(Vector3 destination, Action arrive = null)
        {
            if (!EnsureOnNavMesh()) return false;
            if (NavMesh.SamplePosition(destination, out var hit, 2f, NavMesh.AllAreas)) destination = hit.position;
            Agent.isStopped = false;
            Agent.SetDestination(destination);
            onArrive = arrive;
            IsMoving = true;
            faceTarget = null;
            if (Gesture == NpcGesture.Work) SetWorking(false);
            Gesture = NpcGesture.None;
            return true;
        }

        public bool EnsureOnNavMesh()
        {
            if (Agent.isOnNavMesh) return true;
            if (NavMesh.SamplePosition(transform.position, out var hit, 3f, NavMesh.AllAreas)) return Agent.Warp(hit.position);
            return false;
        }

        public void Stop()
        {
            if (Agent.isOnNavMesh) { Agent.isStopped = true; Agent.ResetPath(); }
            IsMoving = false;
            onArrive = null;
        }

        public void FaceTowards(Vector3 point) => faceTarget = point;

        public void PlayGesture(NpcGesture g, float duration = 2f)
        {
            Gesture = g;
            gestureEnd = Time.time + duration;
            if (!Anim) return;
            switch (g)
            {
                case NpcGesture.Talk: Trigger(TalkHash); break;
                case NpcGesture.Point: Trigger(PointHash); break;
                case NpcGesture.Wave:
                case NpcGesture.Angry: Trigger(WaveHash); break;
                case NpcGesture.Work: SetWorking(true); break;
            }
        }

        void Trigger(int hash) { if (animParams.Contains(hash)) Anim.SetTrigger(hash); }
        void SetWorking(bool v) { if (Anim && animParams.Contains(WorkingHash)) Anim.SetBool(WorkingHash, v); }

        void Update()
        {
            if (IsMoving && Agent.isOnNavMesh && !Agent.pathPending && Agent.remainingDistance <= Agent.stoppingDistance + 0.05f)
            {
                IsMoving = false;
                var cb = onArrive;
                onArrive = null;
                cb?.Invoke();
            }

            if (Gesture != NpcGesture.None && Time.time > gestureEnd)
            {
                if (Gesture == NpcGesture.Work) SetWorking(false);
                Gesture = NpcGesture.None;
            }

            // [TRANSFORMATIONS] turn towards the target when standing still
            if (!IsMoving && faceTarget.HasValue)
            {
                Vector3 d = faceTarget.Value - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 360f * Time.deltaTime);
            }

            if (Anim && animParams.Contains(SpeedHash)) Anim.SetFloat(SpeedHash, Speed, 0.1f, Time.deltaTime);
        }
    }
}
