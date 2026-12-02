using ElderTree.Audio;
using ElderTree.Combat;
using ElderTree.FX;
using UnityEngine;

namespace ElderTree.Enemies
{
    /// <summary>
    /// A great cave moth: drifts in lazy loops high over its home, drawn toward a hunter's light. It circles you, then
    /// rears up (wings swept back, a tell) and dives straight at your chest, and climbs away to circle again. Knock its
    /// stance and it drops to the ground for a moment, wings fluttering, open to a critical. Model: Gloomwing.fbx
    /// (Head, WingFL, WingFR, WingHL, WingHR).
    /// </summary>
    public class Gloomwing : Creature
    {
        [Header("Gloomwing")]
        public float cruiseHeight = 3.4f;
        [Tooltip("It notices a hunter this close (with line of sight).")]
        public float aggroRange = 8f;
        [Tooltip("Past this distance it gives up (as well as after losing sight of you for a while).")]
        public float giveUpRange = 13f;
        public float circleRadius = 4.6f;
        public float flySpeed = 3.2f;
        public float diveSpeed = 12.5f;
        public float diveDamage = 15f;

        enum Act { None, Rear, Dive, Climb }
        Act act;
        float actT, diveCd, height, flap, flapRate = 9f, circleA, heightVel;
        Vector3 diveTo, vel;
        bool struck;
        float sFL = -1f, sFR = 1f, sHL = -1f, sHR = 1f;

        protected override void Start()
        {
            base.Start();
            sFL = Side("WingFL"); sFR = Side("WingFR"); sHL = Side("WingHL"); sHR = Side("WingHR");
            height = cruiseHeight;
            circleA = Random.Range(0f, 360f);
            diveCd = Random.Range(2.5f, 4f);
            transform.position = Floor(transform.position) + Vector3.up * height;
        }

        /// <summary>The floor under a flyer (it cruises well above the walkers' short ground probe).</summary>
        static Vector3 Floor(Vector3 p) =>
            Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var hit, 30f, Blast.GroundMask, QueryTriggerInteraction.Ignore)
                ? hit.point : p - Vector3.up * 3.4f;

        protected override void OnHurt(in DamageInfo info, bool broke)
        {
            if (broke) { act = Act.None; AudioManager.Play(Sfx.WhooshLight, transform.position, 0.5f, 0.7f); }
            else if (act == Act.Rear) { act = Act.Climb; actT = 0f; }
            if (target == null && info.source != null) target = info.source.GetComponentInParent<Player.PlayerController>();
        }

        protected override void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (dead)
            {
                // it falls out of the air
                Vector3 g = Floor(transform.position);
                if (transform.position.y > g.y + 0.05f)
                {
                    heightVel -= 18f * dt;
                    transform.position += Vector3.up * heightVel * dt;
                    if (transform.position.y < g.y) transform.position = g;
                }
                return;
            }
            heightVel = 0f;
            base.Update();
        }

        protected override void LateUpdate() { }     // flies: no ground snap
        protected override bool Flies => true;

        void FlyTo(Vector3 goal, float speed, float dt, float accel = 6f)
        {
            Vector3 want = Vector3.ClampMagnitude(goal - transform.position, speed);
            if ((goal - transform.position).magnitude > 0.5f) want = (goal - transform.position).normalized * speed;
            vel = Vector3.MoveTowards(vel, want, accel * speed * dt);
            Vector3 step = vel * dt;
            // walls and ceilings: slide along them
            if (Physics.SphereCast(transform.position, 0.35f, step.normalized, out var hit, step.magnitude + 0.3f, Blast.GroundMask, QueryTriggerInteraction.Ignore))
            {
                step = Vector3.ProjectOnPlane(step, hit.normal);
                vel = Vector3.ProjectOnPlane(vel, hit.normal);
            }
            transform.position += step;
            Vector3 flat = Flat(vel);
            if (flat.sqrMagnitude > 0.05f) Face(flat, 300f, dt);
        }

        protected override void Think(float dt)
        {
            actT += dt;
            diveCd -= dt;
            Vector3 floor = Floor(transform.position);
            if (returning) target = null;
            if (!returning) TrackTarget(giveUpRange, 0f, dt);
            if (!returning && target == null)
            {
                var pc = Nearest(aggroRange, out _);
                if (pc != null && CanSee(pc, 0f)) { target = pc; diveCd = Mathf.Max(diveCd, 1.5f); }
            }

            switch (act)
            {
                case Act.Rear:
                    // a tell: it rears up and back, wings swept, hanging in the air
                    vel = Vector3.MoveTowards(vel, Vector3.up * 1.2f, 8f * dt);
                    transform.position += vel * dt;
                    if (target) Face(target.transform.position - transform.position, 600f, dt);
                    flapRate = 16f;
                    if (actT > 0.6f)
                    {
                        if (target == null) { act = Act.Climb; actT = 0f; break; }
                        Vector3 chest = target.transform.position + Vector3.up * 1.1f;
                        diveTo = chest + (chest - transform.position).normalized * 1.5f;
                        act = Act.Dive; actT = 0f; struck = false;
                        AudioManager.Play(Sfx.WhooshHeavy, transform.position, 0.55f, 1.6f);
                    }
                    break;
                case Act.Dive:
                    vel = (diveTo - transform.position).normalized * diveSpeed;
                    transform.position = Vector3.MoveTowards(transform.position, diveTo, diveSpeed * dt);
                    Face(Flat(vel), 900f, dt);
                    flapRate = 2f;
                    if (!struck && target != null && Vector3.Distance(target.transform.position + Vector3.up * 1.1f, transform.position) < 1.15f)
                    {
                        struck = true;
                        Strike(target, diveDamage, 20f, ImpactWeight.Heavy, transform.position - vel.normalized);
                    }
                    if (actT > 0.7f || (diveTo - transform.position).sqrMagnitude < 0.04f || transform.position.y < Floor(transform.position).y + 0.4f)
                    {
                        act = Act.Climb; actT = 0f;
                        diveCd = Random.Range(2.8f, 4.6f);
                    }
                    break;
                case Act.Climb:
                    flapRate = 13f;
                    FlyTo(transform.position + Flat(vel).normalized * 2f + Vector3.up * 3f, flySpeed * 1.2f, dt);
                    if (transform.position.y > floor.y + cruiseHeight - 0.3f || actT > 1.4f) act = Act.None;
                    break;
                default:
                {
                    flapRate = Mathf.MoveTowards(flapRate, 8f, dt * 10f);
                    Vector3 center = target != null ? target.transform.position : home;
                    float radius = target != null ? circleRadius : wanderRadius;
                    circleA += dt * (target != null ? 52f : 24f);
                    float hBob = Mathf.Sin(Time.time * 0.8f + home.x) * 0.5f;
                    Vector3 goal = center + Quaternion.Euler(0, circleA, 0) * Vector3.forward * radius;
                    goal.y = Floor(goal).y + cruiseHeight + hBob;
                    if (returning) goal = home + Vector3.up * cruiseHeight;
                    FlyTo(goal, target != null ? flySpeed * 1.3f : flySpeed, dt);
                    if (target != null && diveCd <= 0f && CanSee(target, 0f) &&
                        Vector3.Distance(target.transform.position, transform.position) < circleRadius + 3f)
                    {
                        act = Act.Rear; actT = 0f;
                        AudioManager.Play(Sfx.WhooshLight, transform.position, 0.45f, 0.8f);
                    }
                    break;
                }
            }
        }

        protected override void Pose(float dt)
        {
            float t = Time.time;
            if (IsStaggered)
            {
                // knocked down: it lies on the floor, wings twitching
                Vector3 g = Floor(transform.position);
                transform.position = Vector3.MoveTowards(transform.position, g + Vector3.up * 0.25f, 9f * dt);
                flapRate = 18f;
                flap += dt * flapRate;
                float tw = Mathf.Sin(flap) * 25f;
                Body(0f, 0f);
                Wing("WingFL", sFL, -10f + tw); Wing("WingFR", sFR, -10f + tw);
                Wing("WingHL", sHL, -15f + tw * 0.7f); Wing("WingHR", sHR, -15f + tw * 0.7f);
                act = Act.None;
                return;
            }
            flap += dt * flapRate;
            float f = Mathf.Sin(flap);
            float amp = act == Act.Dive ? 8f : act == Act.Rear ? 50f : 38f;
            float baseUp = act == Act.Dive ? -55f : act == Act.Rear ? 35f : 10f;
            Vector2 rl = RecoilLean(30f);
            Vector3 lv = transform.InverseTransformDirection(vel);
            float pitch = act == Act.Rear ? -45f : act == Act.Dive ? 35f : Mathf.Clamp(lv.z * 3f, -10f, 14f);
            float bob = act == Act.None ? -f * 0.08f : 0f;
            Body(pitch + rl.x, Mathf.Clamp(-lv.x * 6f, -20f, 20f) + rl.y, bob);
            float sweep = act == Act.Rear ? -30f : act == Act.Dive ? -45f : 0f;
            Wing("WingFL", sFL, baseUp + f * amp, sweep);
            Wing("WingFR", sFR, baseUp + f * amp, sweep);
            float f2 = Mathf.Sin(flap - 0.6f);
            Wing("WingHL", sHL, baseUp * 0.8f + f2 * amp * 0.8f, sweep * 0.7f);
            Wing("WingHR", sHR, baseUp * 0.8f + f2 * amp * 0.8f, sweep * 0.7f);
            Rot("Head", new Vector3(Mathf.Sin(t * 1.7f) * 6f, Mathf.Sin(t * 1.1f) * 10f, 0f));
        }

        /// <summary>A wing raised <paramref name="up"/> degrees (about the body's long axis) and swept back.</summary>
        void Wing(string name, float side, float up, float sweep = 0f) =>
            Rot(name, new Vector3(0f, -side * sweep, side * up));
    }
}
