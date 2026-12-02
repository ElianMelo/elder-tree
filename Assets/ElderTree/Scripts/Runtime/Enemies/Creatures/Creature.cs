using System.Collections;
using System.Collections.Generic;
using ElderTree.Audio;
using ElderTree.Combat;
using ElderTree.FX;
using ElderTree.Player;
using UnityEngine;

namespace ElderTree.Enemies
{
    /// <summary>
    /// A small creature living in a hunt map region (not a boss). Keeps to its home (wanders a little, goes back if
    /// led too far, healing as it goes), takes hits through a hurtbox (flash, a sprung recoil, a shove), can be
    /// stance-broken (a stagger, open to a critical), dies with a topple and a fade, and comes back after a while.
    /// Subclasses give it a mind (<see cref="Think"/>) and a body (<see cref="Pose"/>): the models are rigid parts
    /// whose pivots are their joints (Tools/Blender/build_hunt_props.py).
    /// Runs on each machine on its own (co-op doesn't sync the small fry).
    /// </summary>
    public abstract class Creature : MonoBehaviour, IDamageable, IStaggerable
    {
        public enum Temper { Hostile, Skittish }

        [Header("Creature")]
        public string displayName = "Creature";
        public Temper temper = Temper.Hostile;
        public float maxHealth = 80f;
        public float maxPoise = 30f;
        public float wanderRadius = 4f;
        [Tooltip("Led this far from home, it gives up and goes back.")]
        public float leash = 14f;
        public float respawnDelay = 45f;
        [Tooltip("Hostiles: seconds without sight of their target before they give up and wander home.")]
        public float forgetAfter = 2.2f;
        [Tooltip("Personal space for local avoidance (m). 0: worked out from the model's size.")]
        public float bodyRadius;
        public Sfx hurtSound = Sfx.ImpactFlesh;
        public FXType hurtFx = FXType.HitSpark;
        public Transform model;

        public float Health { get; protected set; }
        public bool IsAlive => !dead;
        public Transform Root => transform;
        public bool IsStaggered => Time.time < staggeredUntil;
        public static readonly List<Creature> All = new();
        /// <summary>Hunting someone right now (the HUD shows its bar).</summary>
        public bool Engaged => !dead && !returning && target != null;
        public float LastHitTime => lastHit;
        /// <summary>Height of the top of its body above its root (for the health bar over its head).</summary>
        public float BarHeight { get; private set; } = 1.2f;

        protected Vector3 home;
        protected float yaw, poise, staggeredUntil = -99f, lastHit = -99f;
        protected bool dead, returning;
        protected float flash, recoil;
        protected Vector3 recoilDir, shove;
        protected PlayerController target;
        protected Vector3 lastAttacker;
        float unseen;

        readonly List<Renderer> renderers = new();
        MaterialPropertyBlock mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        protected readonly Dictionary<string, (Transform t, Quaternion rest, Vector3 pos)> parts = new();
        Collider[] colliders;
        protected Quaternion modelRest = Quaternion.identity;
        protected Vector3 modelRestPos;

        protected virtual void Awake()
        {
            if (model == null) model = transform.childCount > 0 ? transform.GetChild(0) : transform;
            foreach (var r in GetComponentsInChildren<Renderer>()) renderers.Add(r);
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                // Blender's duplicate names come in as "Head.001": the part is still "Head"
                string key = t.name;
                int dot = key.LastIndexOf('.');
                if (dot > 0 && int.TryParse(key.Substring(dot + 1), out _)) key = key.Substring(0, dot);
                if (!parts.ContainsKey(key)) parts[key] = (t, t.localRotation, t.localPosition);
            }
            colliders = GetComponentsInChildren<Collider>();
            modelRest = model.localRotation;
            modelRestPos = model.localPosition;
            mpb = new MaterialPropertyBlock();
        }

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        protected virtual void Start()
        {
            home = transform.position;
            yaw = transform.eulerAngles.y;
            Health = maxHealth;
            poise = maxPoise;
            SnapToGround(1f);
            bool any = false;
            var b = new Bounds();
            foreach (var r in renderers)
            {
                if (r == null) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (any) BarHeight = b.max.y - transform.position.y + 0.25f;
            if (bodyRadius <= 0f) bodyRadius = any ? Mathf.Clamp((b.extents.x + b.extents.z) * 0.5f * 0.8f, 0.2f, 1.2f) : 0.5f;
        }

        // ================================================================== local avoidance
        /// <summary>Flyers drift apart in the air; walkers step apart along the ground (walls and ledges respected).</summary>
        protected virtual bool Flies => false;

        /// <summary>Creatures that overlap ease apart: each pushes off every neighbour inside the sum of their radii (only
        /// those at about the same height, so a moth overhead doesn't shove a sporeling). Soft, so packs still crowd you.</summary>
        void Separate(float dt)
        {
            Vector3 me = transform.position, push = Vector3.zero;
            foreach (var o in All)
            {
                if (o == this || o == null || o.dead) continue;
                Vector3 d = me - o.transform.position;
                if (Mathf.Abs(d.y) > 1.4f) continue;
                d.y = 0f;
                float min = bodyRadius + o.bodyRadius, m = d.magnitude;
                if (m >= min) continue;
                // exactly on top of each other: split along a direction both sides agree on (by instance id)
                if (m < 1e-3f) d = Quaternion.Euler(0f, (GetInstanceID() * 47) % 360, 0f) * Vector3.forward;
                push += d.normalized * (min - m);
            }
            if (push.sqrMagnitude < 1e-6f) return;
            float speed = Mathf.Min(push.magnitude * 5f, 3.5f);
            if (Flies) transform.position += push.normalized * speed * dt;
            else Walk(push, speed, dt, 0.6f);
        }

        // ================================================================== aggro
        /// <summary>Hostiles: keep the current target only while it stays within <paramref name="giveUp"/> and in sight
        /// (out of sight for <see cref="forgetAfter"/> s and it's forgotten). Losing it sends a stray home.</summary>
        protected void TrackTarget(float giveUp, float eye, float dt)
        {
            if (target == null) { unseen = 0f; return; }
            bool lost = target.IsDead || !target.isActiveAndEnabled || FlatDist(target.transform.position) > giveUp;
            if (!lost)
            {
                // right on top of it, it senses you even round a stalk
                unseen = FlatDist(target.transform.position) < 3f || CanSee(target, eye) ? 0f : unseen + dt;
                lost = unseen > forgetAfter;
            }
            if (!lost) return;
            target = null;
            unseen = 0f;
            OnLostTarget();
            if (FlatDist(home) > wanderRadius + 1f) returning = true;
        }

        protected virtual void OnLostTarget() { }

        // ================================================================== helpers
        protected Transform Part(string name) => parts.TryGetValue(name, out var p) ? p.t : null;

        /// <summary>Turn a part from its rest pose (degrees about the creature's own axes: x pitch, y yaw, z roll).</summary>
        protected void Rot(string name, Vector3 euler)
        {
            if (parts.TryGetValue(name, out var p) && p.t != null) p.t.localRotation = Quaternion.Euler(euler) * p.rest;
        }

        /// <summary>Which side of the body a part hangs on (-1 left, +1 right, 0 centre).</summary>
        protected float Side(string name) =>
            parts.TryGetValue(name, out var p) && p.t != null ? Mathf.Sign(transform.InverseTransformPoint(p.t.position).x) : 0f;

        /// <summary>The whole body leans (degrees, creature axes) and lifts.</summary>
        protected void Body(float pitch, float roll, float lift = 0f, float squash = 0f)
        {
            model.localRotation = Quaternion.Euler(pitch, 0f, roll) * modelRest;
            model.localPosition = modelRestPos + Vector3.up * lift;
            if (squash != 0f) model.localScale = new Vector3(1f + squash * 0.5f, 1f - squash, 1f + squash * 0.5f);
            else model.localScale = Vector3.one;
        }

        /// <summary>The recoil lean of the last blow (degrees, add to <see cref="Body"/>).</summary>
        protected Vector2 RecoilLean(float deg = 22f)
        {
            Vector3 lv = transform.InverseTransformDirection(recoilDir);
            return new Vector2(lv.z, -lv.x) * deg * recoil;
        }

        protected void Offset(string name, Vector3 d)
        {
            if (parts.TryGetValue(name, out var p) && p.t != null) p.t.localPosition = p.pos + d;
        }

        protected static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>The nearest living hunter (and how far), within <paramref name="range"/>.</summary>
        protected PlayerController Nearest(float range, out float dist)
        {
            PlayerController best = null;
            dist = range;
            foreach (var pc in PlayerController.All)
            {
                if (pc == null || pc.IsDead || !pc.isActiveAndEnabled) continue;
                float d = Vector3.Distance(pc.transform.position, transform.position);
                if (d < dist) { dist = d; best = pc; }
            }
            return best;
        }

        protected bool CanSee(PlayerController pc, float eye = 0.8f)
        {
            if (pc == null) return false;
            Vector3 a = transform.position + Vector3.up * eye, b = pc.transform.position + Vector3.up * 1.2f;
            return !Physics.Linecast(a, b, Blast.GroundMask, QueryTriggerInteraction.Ignore);
        }

        protected float FlatDist(Vector3 p) => Flat(p - transform.position).magnitude;

        protected void Face(Vector3 dir, float degPerSec, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-5f) return;
            float want = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            yaw = Mathf.MoveTowardsAngle(yaw, want, degPerSec * dt);
        }

        protected float FacingDot(Vector3 p)
        {
            Vector3 d = Flat(p - transform.position);
            return d.sqrMagnitude < 1e-4f ? 1f : Vector3.Dot(Quaternion.Euler(0, yaw, 0) * Vector3.forward, d.normalized);
        }

        /// <summary>Walk along the ground: stops at drops and turns off walls. Returns the distance moved.</summary>
        protected float Walk(Vector3 dir, float speed, float dt, float maxDrop = 1.3f)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-5f || speed <= 0f) return 0f;
            dir.Normalize();
            Vector3 p = transform.position;
            Vector3 step = dir * speed * dt;
            // a wall ahead (knee height): slide along it
            if (Physics.SphereCast(p + Vector3.up * 0.5f, 0.25f, dir, out var wall, 0.6f + step.magnitude, Blast.GroundMask, QueryTriggerInteraction.Ignore)
                && wall.normal.y < 0.6f)
            {
                Vector3 n = Flat(wall.normal).normalized;
                step = Vector3.ProjectOnPlane(step, n);
                if (step.sqrMagnitude < 1e-6f) return 0f;
            }
            // the ground ahead: don't walk off a ledge
            Vector3 ahead = p + step.normalized * 0.7f;
            if (!GroundAt(ahead + step, out float gy) || p.y - gy > maxDrop) return 0f;
            transform.position = p + step;
            return step.magnitude;
        }

        protected static bool GroundAt(Vector3 p, out float y)
        {
            if (Physics.Raycast(p + Vector3.up * 1.6f, Vector3.down, out var hit, 4.5f, Blast.GroundMask, QueryTriggerInteraction.Ignore))
            {
                y = hit.point.y;
                return true;
            }
            y = p.y;
            return false;
        }

        protected void SnapToGround(float k)
        {
            if (GroundAt(transform.position, out float y))
                transform.position = new Vector3(transform.position.x, Mathf.Lerp(transform.position.y, y, k), transform.position.z);
        }

        /// <summary>Hurt a hunter (it may be rolled through or guarded: returns whether it landed).</summary>
        protected bool Strike(PlayerController pc, float damage, float poiseDamage, ImpactWeight weight, Vector3 from)
        {
            if (pc == null || pc.IsDead) return false;
            Vector3 dir = Flat(pc.transform.position - from);
            if (dir.sqrMagnitude < 1e-4f) dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            return pc.TakeHit(new DamageInfo
            {
                damage = damage, poiseDamage = poiseDamage, point = pc.transform.position + Vector3.up * 1.2f,
                direction = dir.normalized, weight = weight, source = gameObject
            });
        }

        // ================================================================== damage
        public bool ReceiveHit(in DamageInfo info)
        {
            if (dead) return false;
            lastHit = Time.time;
            lastAttacker = info.source != null ? info.source.transform.position : transform.position - info.Travel;
            Health = Mathf.Max(0f, Health - info.damage);
            bool broke = false;
            if (!info.critical && !IsStaggered)
            {
                poise -= info.poiseDamage;
                if (poise <= 0f) { poise = maxPoise; broke = true; staggeredUntil = Time.time + 2f; }
            }
            if (info.critical) staggeredUntil = -99f;
            flash = 1f;
            float k = info.weight switch { ImpactWeight.Light => 0.6f, ImpactWeight.Heavy => 0.9f, _ => 1.2f };
            if (info.charged) k *= 1.3f;
            recoil = Mathf.Min(1.4f, recoil + k);
            recoilDir = Flat(info.Travel).normalized;
            shove += recoilDir * (info.ranged ? 1.2f : 3.2f) * k;
            FXManager.Spawn(hurtFx, info.point, Quaternion.LookRotation(-info.Travel), 0.9f);
            AudioManager.Play(hurtSound, info.point, 0.75f, Random.Range(1.05f, 1.25f));
            if (broke) AudioManager.Play(Sfx.Stagger, transform.position, 0.5f, 1.3f);
            OnHurt(info, broke);
            if (Health <= 0f) StartCoroutine(Die(info));
            return true;
        }

        protected virtual void OnHurt(in DamageInfo info, bool broke) { }

        IEnumerator Die(DamageInfo info)
        {
            dead = true;
            OnDeath();
            foreach (var c in colliders) if (c) c.enabled = false;
            AudioManager.Play(Sfx.Felled, transform.position, 0.35f, 1.6f);
            // topple away from the blow, then sink and fade
            Vector3 axis = Vector3.Cross(Vector3.up, Flat(info.Travel).sqrMagnitude > 1e-4f ? Flat(info.Travel).normalized : transform.forward);
            Quaternion r0 = model.rotation;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.5f;
                model.rotation = Quaternion.AngleAxis(85f * Ease.OutBounceLike(Mathf.Clamp01(t)), axis) * r0;
                yield return null;
            }
            FXManager.Spawn(FXType.Dust, transform.position, Quaternion.identity, 0.8f);
            yield return new WaitForSeconds(2.5f);
            Vector3 p0 = model.localPosition;
            t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 1.6f;
                model.localPosition = p0 + Vector3.down * t * 0.8f;
                yield return null;
            }
            foreach (var r in renderers) if (r) r.enabled = false;
            yield return new WaitForSeconds(respawnDelay);
            // back at home, whole
            while (AnyHunterNear(home, 14f)) yield return new WaitForSeconds(2f);
            model.localPosition = modelRestPos;
            model.localRotation = modelRest;
            transform.position = home;
            SnapToGround(1f);
            Health = maxHealth;
            poise = maxPoise;
            flash = 0f; recoil = 0f; shove = Vector3.zero;
            foreach (var r in renderers) if (r) r.enabled = true;
            foreach (var c in colliders) if (c) c.enabled = true;
            dead = false;
            OnRespawn();
        }

        static bool AnyHunterNear(Vector3 p, float r)
        {
            foreach (var pc in PlayerController.All)
                if (pc != null && !pc.IsDead && Vector3.Distance(pc.transform.position, p) < r) return true;
            return false;
        }

        protected virtual void OnDeath() { }
        protected virtual void OnRespawn() { }

        // ================================================================== loop
        protected abstract void Think(float dt);
        protected abstract void Pose(float dt);

        protected virtual void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || dead) return;
            if (Time.time - lastHit > 4f) poise = Mathf.MoveTowards(poise, maxPoise, maxPoise * 0.3f * dt);
            // led too far: go home (and mend on the way)
            if (!returning && FlatDist(home) > leash) returning = true;
            if (returning)
            {
                Health = Mathf.MoveTowards(Health, maxHealth, maxHealth * 0.2f * dt);
                if (FlatDist(home) < 1.5f) returning = false;
            }
            if (shove.sqrMagnitude > 1e-4f)
            {
                Walk(shove, shove.magnitude, dt, 2f);
                shove = Vector3.Lerp(shove, Vector3.zero, Ease.Damp(9f, dt));
            }
            if (!IsStaggered) Think(dt);
            Separate(dt);
            flash = Mathf.MoveTowards(flash, 0f, dt * 6f);
            recoil = Mathf.Lerp(recoil, 0f, Ease.Damp(7f, dt));
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Pose(dt);
            ApplyFlash();
        }

        protected virtual void LateUpdate() { if (!dead) SnapToGround(0.35f); }

        bool flashWasOn;

        void ApplyFlash()
        {
            if (!(flash > 0f || flashWasOn)) return;
            flashWasOn = flash > 0f;
            Color e = new Color(1f, 0.85f, 0.7f) * (flash * flash * 1.2f);
            foreach (var r in renderers)
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    // glowing parts (eyes, spores) keep their own light
                    if (mats[i] == null || !mats[i].HasProperty(EmissionId) || mats[i].GetColor(EmissionId).maxColorComponent > 0.01f) continue;
                    r.GetPropertyBlock(mpb, i);
                    mpb.SetColor(EmissionId, e);
                    r.SetPropertyBlock(mpb, i);
                }
            }
        }

        protected virtual void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(Application.isPlaying ? home : transform.position, wanderRadius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(Application.isPlaying ? home : transform.position, leash);
        }
    }
}
