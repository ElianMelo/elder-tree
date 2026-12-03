using ElderTree.Audio;
using ElderTree.Combat;
using ElderTree.FX;
using UnityEngine;

namespace ElderTree.Enemies
{
    /// <summary>
    /// A swamp dragonfly as long as your arm, with a blood-red stare and a proboscis like a nail. It hangs over its reeds
    /// and jinks from spot to spot; a hunter in view, it comes and darts round you in short sideways hops, never still
    /// for long. Then it stops dead in the air facing you (wings a blur, its tail curled under: the tell) and spears
    /// straight at your chest, overshoots and darts back out. Knock its stance and it drops into the mud for a moment.
    /// Model: Bloodfly.fbx (Head, Abdomen, WingFL, WingFR, WingHL, WingHR).
    /// </summary>
    public class Bloodfly : Creature
    {
        [Header("Bloodfly")]
        public float hoverHeight = 1.9f;
        [Tooltip("It notices a hunter this close (with line of sight).")]
        public float aggroRange = 9f;
        [Tooltip("Past this distance it gives up (as well as after losing sight of you for a while).")]
        public float giveUpRange = 14f;
        public float ringRadius = 3.6f;
        public float dartSpeed = 7f;
        public float stabSpeed = 15f;
        public float stabDamage = 14f;

        enum Act { None, Aim, Stab, Back }
        Act act;
        float actT, stabCd, dartT, buzz, heightVel, curl;
        Vector3 vel, dartTo, stabTo;
        bool struck;
        float sFL = -1f, sFR = 1f, sHL = -1f, sHR = 1f;

        protected override void Start()
        {
            base.Start();
            sFL = Side("WingFL"); sFR = Side("WingFR"); sHL = Side("WingHL"); sHR = Side("WingHR");
            stabCd = Random.Range(2.5f, 4f);
            transform.position = Floor(transform.position) + Vector3.up * hoverHeight;
            dartTo = transform.position;
        }

        protected override bool Flies => true;
        protected override void LateUpdate() { }

        static Vector3 Floor(Vector3 p) =>
            Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out var hit, 30f, Blast.GroundMask, QueryTriggerInteraction.Ignore)
                ? hit.point : p - Vector3.up * 2f;

        protected override void OnHurt(in DamageInfo info, bool broke)
        {
            if (broke) act = Act.None;
            else if (act == Act.Aim) { act = Act.Back; actT = 0f; }
            if (target == null && info.source != null) target = info.source.GetComponentInParent<Player.PlayerController>();
            dartT = 0f;
        }

        protected override void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (dead)
            {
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

        void FlyTo(Vector3 goal, float speed, float dt, float accel = 10f)
        {
            Vector3 want = goal - transform.position;
            want = want.magnitude > 0.4f ? want.normalized * speed : want / 0.4f * speed;
            vel = Vector3.MoveTowards(vel, want, accel * speed * dt);
            Vector3 step = vel * dt;
            if (step.sqrMagnitude > 1e-8f &&
                Physics.SphereCast(transform.position, 0.25f, step.normalized, out var hit, step.magnitude + 0.2f, Blast.GroundMask, QueryTriggerInteraction.Ignore))
            {
                step = Vector3.ProjectOnPlane(step, hit.normal);
                vel = Vector3.ProjectOnPlane(vel, hit.normal);
            }
            transform.position += step;
        }

        protected override void Think(float dt)
        {
            actT += dt;
            stabCd -= dt;
            dartT -= dt;
            if (returning) target = null;
            if (!returning) TrackTarget(giveUpRange, 0f, dt);
            if (!returning && target == null)
            {
                var pc = Nearest(aggroRange, out _);
                if (pc != null && CanSee(pc, 0f)) { target = pc; stabCd = Mathf.Max(stabCd, 1.6f); AudioManager.Play(Sfx.WhooshLight, transform.position, 0.35f, 2f); }
            }

            switch (act)
            {
                case Act.Aim:
                    // dead still in the air, facing you, tail curling under
                    vel = Vector3.MoveTowards(vel, Vector3.zero, 30f * dt);
                    transform.position += vel * dt;
                    if (target) Face(target.transform.position - transform.position, 720f, dt);
                    curl = Mathf.Clamp01(actT / 0.55f);
                    if (actT > 0.55f)
                    {
                        if (target == null) { act = Act.Back; actT = 0f; break; }
                        Vector3 chest = target.transform.position + Vector3.up * 1.15f;
                        stabTo = chest + (chest - transform.position).normalized * 2.2f;
                        act = Act.Stab; actT = 0f; struck = false;
                        AudioManager.Play(Sfx.WhooshHeavy, transform.position, 0.45f, 1.9f);
                    }
                    break;
                case Act.Stab:
                    vel = (stabTo - transform.position).normalized * stabSpeed;
                    transform.position = Vector3.MoveTowards(transform.position, stabTo, stabSpeed * dt);
                    Face(Flat(vel), 1200f, dt);
                    if (!struck && target != null && Vector3.Distance(target.transform.position + Vector3.up * 1.15f, transform.position) < 1.0f)
                    {
                        struck = true;
                        Strike(target, stabDamage, 16f, ImpactWeight.Heavy, transform.position - vel.normalized);
                        FXManager.Spawn(FXType.BloodSpray, transform.position, Quaternion.LookRotation(vel), 0.5f);
                    }
                    if (actT > 0.55f || (stabTo - transform.position).sqrMagnitude < 0.04f || transform.position.y < Floor(transform.position).y + 0.35f)
                    {
                        act = Act.Back; actT = 0f;
                        stabCd = Random.Range(2.6f, 4.2f);
                    }
                    break;
                case Act.Back:
                    curl = Mathf.MoveTowards(curl, 0f, dt * 3f);
                    FlyTo(transform.position + Flat(vel).normalized * 1.5f + Vector3.up * 2f, dartSpeed, dt);
                    if (transform.position.y > Floor(transform.position).y + hoverHeight - 0.2f || actT > 0.9f) act = Act.None;
                    break;
                default:
                {
                    curl = Mathf.MoveTowards(curl, 0f, dt * 3f);
                    // a jink to a new spot every so often: round you when hunting, about its reeds when not
                    if (dartT <= 0f || (dartTo - transform.position).sqrMagnitude < 0.05f && dartT < 0.5f)
                    {
                        Vector3 c = target != null ? target.transform.position : home;
                        float r = target != null ? ringRadius : wanderRadius;
                        Vector2 o = Random.insideUnitCircle.normalized * Random.Range(r * 0.6f, r);
                        dartTo = c + new Vector3(o.x, 0f, o.y);
                        dartTo.y = Floor(dartTo).y + hoverHeight + Random.Range(-0.4f, 0.5f);
                        if (returning) dartTo = home + Vector3.up * hoverHeight;
                        dartT = target != null ? Random.Range(0.5f, 1.1f) : Random.Range(1.2f, 3f);
                        if (target != null && Random.value < 0.4f) AudioManager.Play(Sfx.WhooshLight, transform.position, 0.2f, 2.2f);
                    }
                    FlyTo(dartTo, target != null ? dartSpeed : dartSpeed * 0.5f, dt, 14f);
                    if (target != null) Face(target.transform.position - transform.position, 600f, dt);
                    else if (Flat(vel).sqrMagnitude > 0.1f) Face(Flat(vel), 400f, dt);
                    if (target != null && stabCd <= 0f && CanSee(target, 0f) &&
                        Vector3.Distance(target.transform.position, transform.position) < ringRadius + 2.5f)
                    {
                        act = Act.Aim; actT = 0f;
                        AudioManager.Play(Sfx.WhooshLight, transform.position, 0.4f, 1.4f);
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
                // down in the mud, one wing pair stuck, the other buzzing
                Vector3 g = Floor(transform.position);
                transform.position = Vector3.MoveTowards(transform.position, g + Vector3.up * 0.15f, 9f * dt);
                buzz += dt * 40f;
                Body(0f, 25f);
                Wing("WingFL", sFL, -8f + Mathf.Sin(buzz) * 25f); Wing("WingFR", sFR, 30f);
                Wing("WingHL", sHL, -8f + Mathf.Sin(buzz + 1f) * 25f); Wing("WingHR", sHR, 25f);
                Rot("Abdomen", new Vector3(Mathf.Sin(t * 14f) * 12f, 0f, 0f));
                act = Act.None;
                return;
            }
            // dragonfly wings: a fast shallow beat, fore and hind pairs out of phase
            float rate = act == Act.Aim ? 70f : act == Act.Stab ? 20f : 52f;
            buzz += dt * rate;
            float amp = act == Act.Stab ? 6f : act == Act.Aim ? 34f : 26f;
            Vector2 rl = RecoilLean(32f);
            Vector3 lv = transform.InverseTransformDirection(vel);
            float pitch = act == Act.Stab ? 12f : act == Act.Aim ? -10f : Mathf.Clamp(lv.z * 2.5f, -12f, 18f);
            float bob = act == Act.None ? Mathf.Sin(t * 5f + home.x) * 0.04f : 0f;
            Body(pitch + rl.x, Mathf.Clamp(-lv.x * 5f, -28f, 28f) + rl.y, bob);
            float sweep = act == Act.Stab ? 40f : 0f;
            Wing("WingFL", sFL, 6f + Mathf.Sin(buzz) * amp, sweep);
            Wing("WingFR", sFR, 6f + Mathf.Sin(buzz) * amp, sweep);
            Wing("WingHL", sHL, 6f + Mathf.Sin(buzz + 1.8f) * amp, sweep * 0.8f);
            Wing("WingHR", sHR, 6f + Mathf.Sin(buzz + 1.8f) * amp, sweep * 0.8f);
            // the tail curls down under the body before a stab (the abdomen points back: -x tips its end down)
            Rot("Abdomen", new Vector3(-curl * 50f + Mathf.Sin(t * 3f) * 4f, Mathf.Sin(t * 2.2f) * 5f, 0f));
            Rot("Head", new Vector3(act == Act.Aim ? 10f : 0f, Mathf.Sin(t * 4.1f) * 8f * (act == Act.None ? 1f : 0f), 0f));
        }

        /// <summary>A wing (lying out along its side) raised <paramref name="up"/> degrees and swept back <paramref name="sweep"/>.</summary>
        void Wing(string name, float side, float up, float sweep = 0f) => Rot(name, new Vector3(0f, side * sweep, side * up));
    }
}
