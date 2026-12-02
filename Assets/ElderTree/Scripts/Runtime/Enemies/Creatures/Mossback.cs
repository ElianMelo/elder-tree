using ElderTree.Audio;
using ElderTree.Combat;
using UnityEngine;

namespace ElderTree.Enemies
{
    /// <summary>
    /// A slow, moss-shelled grazer, harmless: it ambles between patches, lowers its head to crop the glowing moss,
    /// lifts it to watch a hunter who comes close, and if struck, crowded or charged at lumbers off for a while. A living
    /// part of the place, not a foe. Model: Mossback.fbx (Head, LegFL, LegFR, LegHL, LegHR, Tail).
    /// </summary>
    public class Mossback : Creature
    {
        [Header("Mossback")]
        public float walkSpeed = 0.75f;
        public float fleeSpeed = 3.8f;
        public float watchRange = 4.5f;
        [Tooltip("A hunter this close spooks it into running (neutral: it never fights back).")]
        public float spookRange = 2.6f;
        [Tooltip("A hunter sprinting within this range spooks it too.")]
        public float spookSprintRange = 7f;

        float grazeT, idleT, walkPhase, moveAmt, fleeT, headDown, look;
        Vector3 wanderTo;

        protected override void Start()
        {
            temper = Temper.Skittish;
            base.Start();
            wanderTo = transform.position;
            grazeT = Random.Range(2f, 6f);
        }

        protected override void OnHurt(in DamageInfo info, bool broke)
        {
            fleeT = 5.5f;
            AudioManager.Play(Sfx.WoodGroan, transform.position, 0.45f, 1.5f);
        }

        protected override void Think(float dt)
        {
            float moved = 0f;
            float speed = walkSpeed;
            if (fleeT > 0f && !returning)
            {
                fleeT -= dt;
                Vector3 away = Flat(transform.position - lastAttacker);
                if (away.sqrMagnitude < 0.01f) away = transform.forward;
                // bend the escape toward home so it doesn't pin itself in a corner
                Vector3 dir = (away.normalized + Flat(home - transform.position).normalized * 0.35f).normalized;
                Face(dir, 160f, dt);
                moved = Walk(Quaternion.Euler(0, yaw, 0) * Vector3.forward, fleeSpeed, dt);
                if (moved <= 0f) yaw += 90f * dt;
                speed = fleeSpeed;
                headDown = Mathf.MoveTowards(headDown, 0f, dt * 3f);
            }
            else if (returning)
            {
                Face(home - transform.position, 120f, dt);
                moved = Walk(home - transform.position, walkSpeed * 1.6f, dt);
                speed = walkSpeed * 1.6f;
            }
            else
            {
                // walked right up to, or charged at: it lumbers off
                var near = Nearest(spookSprintRange, out float nd);
                if (near != null && (nd < spookRange || near.IsSprinting))
                {
                    fleeT = 3.5f;
                    lastAttacker = near.transform.position;
                    AudioManager.Play(Sfx.WoodGroan, transform.position, 0.35f, 1.7f);
                }
                var pc = Nearest(watchRange, out _);
                look = Mathf.MoveTowards(look, pc != null ? 1f : 0f, dt * 2f);
                if (pc != null)
                {
                    // a hunter close by: head up, turn to watch
                    Face(pc.transform.position - transform.position, 40f, dt);
                    headDown = Mathf.MoveTowards(headDown, 0f, dt * 1.5f);
                }
                else if (FlatDist(wanderTo) < 0.4f)
                {
                    grazeT -= dt;
                    headDown = Mathf.MoveTowards(headDown, 1f, dt * 0.8f);
                    if (grazeT <= 0f)
                    {
                        Vector2 r = Random.insideUnitCircle * wanderRadius;
                        wanderTo = home + new Vector3(r.x, 0f, r.y);
                        grazeT = Random.Range(4f, 9f);
                    }
                }
                else
                {
                    headDown = Mathf.MoveTowards(headDown, 0.15f, dt * 1.2f);
                    Face(wanderTo - transform.position, 50f, dt);
                    if (FacingDot(wanderTo) > 0.6f) moved = Walk(wanderTo - transform.position, walkSpeed, dt, 0.7f);
                    if (moved <= 0f && FacingDot(wanderTo) > 0.6f) wanderTo = transform.position;
                }
            }
            moveAmt = Mathf.MoveTowards(moveAmt, Mathf.Clamp01(moved / Mathf.Max(dt, 1e-4f) / walkSpeed), dt * 3f);
            walkPhase += moved * (speed > walkSpeed * 2f ? 2.2f : 3.2f);
        }

        protected override void Pose(float dt)
        {
            float t = Time.time;
            float s = Mathf.Sin(walkPhase), c = Mathf.Cos(walkPhase);
            float m = Mathf.Clamp(moveAmt, 0f, 2.5f);
            float swing = Mathf.Min(30f, 16f * m);
            Vector2 rl = RecoilLean(10f);
            float breathe = Mathf.Sin(t * 1.3f) * 0.015f;
            Body(rl.x + headDown * 3f, rl.y + s * 2f * Mathf.Min(1f, m), Mathf.Abs(c) * 0.04f * Mathf.Min(1f, m) + breathe);
            // diagonal pairs (a walk): front-left with hind-right
            Rot("LegFL", new Vector3(-s * swing, 0f, 0f));
            Rot("LegHR", new Vector3(-s * swing, 0f, 0f));
            Rot("LegFR", new Vector3(s * swing, 0f, 0f));
            Rot("LegHL", new Vector3(s * swing, 0f, 0f));
            // the head: down to graze (a slow chewing nod), up to watch
            float chew = headDown > 0.8f ? Mathf.Sin(t * 4f) * 4f : 0f;
            Rot("Head", new Vector3(headDown * 48f + chew - look * 8f + c * 3f * Mathf.Min(1f, m), 0f, 0f));
            Rot("Tail", new Vector3(Mathf.Sin(t * 1.1f) * 6f, Mathf.Sin(t * 0.7f) * 18f + s * 10f * Mathf.Min(1f, m), 0f));
        }
    }
}
