using ElderTree.Audio;
using ElderTree.Combat;
using ElderTree.FX;
using UnityEngine;

namespace ElderTree.Enemies
{
    /// <summary>
    /// A bristle-backed marsh boar. It trots from one muddy patch to the next and roots in them, snout down, throwing up
    /// clods; a hunter in view makes it lift its head, ears up, and stare. Come close or sprint at it and it bolts. Strike
    /// it and it may turn on you first: a scrape of the hoof and a short tusking charge, then it runs. A neutral: it never
    /// starts a fight. Model: Reedhog.fbx (Head > EarL, EarR; LegFL, LegFR, LegHL, LegHR, Tail).
    /// </summary>
    public class Reedhog : Creature
    {
        [Header("Reedhog")]
        public float trotSpeed = 1.3f;
        public float boltSpeed = 5.6f;
        public float watchRange = 8f;
        [Tooltip("A hunter this close sends it running.")]
        public float boltRange = 3.8f;
        [Tooltip("A hunter sprinting within this range sends it running too.")]
        public float boltSprintRange = 9f;
        [Range(0f, 1f)] public float goreChance = 0.6f;
        public float goreDamage = 18f;

        enum Act { Idle, Trot, Root, Watch, Scrape, Gore, Bolt }
        Act act = Act.Idle;
        float actT, idleT, gait, moveAmt, rootT, look, earFlick, earT, zig, zigT;
        Vector3 trotTo, threat;
        bool struck;

        protected override void Start()
        {
            temper = Temper.Skittish;
            base.Start();
            trotTo = transform.position;
            idleT = Random.Range(0.5f, 3f);
            earT = Random.Range(1f, 3f);
        }

        void Go(Act a) { act = a; actT = 0f; struck = false; }

        protected override void OnHurt(in DamageInfo info, bool broke)
        {
            threat = lastAttacker;
            if (broke) { Go(Act.Bolt); return; }
            if (act != Act.Gore && act != Act.Scrape && act != Act.Bolt && Random.value < goreChance)
            {
                target = info.source != null ? info.source.GetComponentInParent<Player.PlayerController>() : null;
                Go(target != null ? Act.Scrape : Act.Bolt);
                if (act == Act.Scrape) AudioManager.Play(Sfx.Skid, transform.position, 0.35f, 1.4f);
            }
            else if (act != Act.Gore) Go(Act.Bolt);
        }

        Vector3 Fwd => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

        protected override void Think(float dt)
        {
            actT += dt;
            float moved = 0f;
            var near = Nearest(Mathf.Max(watchRange, boltSprintRange), out float nd);
            bool seen = near != null && CanSee(near, 0.5f);
            if (act != Act.Bolt && act != Act.Scrape && act != Act.Gore && !returning && near != null &&
                (nd < boltRange || (seen && near.IsSprinting && nd < boltSprintRange)))
            {
                threat = near.transform.position;
                Go(Act.Bolt);
                AudioManager.Play(Sfx.WhooshLight, transform.position, 0.3f, 1.3f);
            }

            switch (act)
            {
                case Act.Scrape:
                    // head down, a hoof scraping the mud, turning to line up its tusks on you
                    if (target != null) Face(target.transform.position - transform.position, 360f, dt);
                    if (Random.value < dt * 6f) FXManager.Spawn(FXType.DustSmall, transform.position + Fwd * 0.3f, Quaternion.identity, 0.5f);
                    if (actT > 0.7f) { Go(Act.Gore); AudioManager.Play(Sfx.WhooshHeavy, transform.position, 0.4f, 1.3f); }
                    break;
                case Act.Gore:
                    moved = Walk(Fwd, boltSpeed * 1.25f, dt, 1.5f);
                    if (!struck && target != null && Vector3.Distance(target.transform.position, transform.position) < 1.3f && FacingDot(target.transform.position) > 0.4f)
                    {
                        struck = true;
                        Strike(target, goreDamage, 30f, ImpactWeight.Heavy, transform.position);
                    }
                    if (actT > 0.75f || struck && actT > 0.35f || moved <= 0f && actT > 0.2f)
                    {
                        threat = target != null ? target.transform.position : transform.position - Fwd;
                        target = null;
                        Go(Act.Bolt);
                    }
                    break;
                case Act.Bolt:
                {
                    // a scramble away, zig-zagging, bending back toward home so it doesn't corner itself
                    if (returning || actT > 3.2f) { Go(Act.Idle); idleT = Random.Range(1f, 2f); break; }
                    if ((zigT -= dt) <= 0f) { zig = Random.Range(-35f, 35f); zigT = Random.Range(0.4f, 0.8f); }
                    Vector3 away = Flat(transform.position - threat);
                    if (away.sqrMagnitude < 0.01f) away = Fwd;
                    Vector3 dir = Quaternion.Euler(0, zig, 0) * (away.normalized + Flat(home - transform.position).normalized * 0.35f).normalized;
                    Face(dir, 420f, dt);
                    moved = Walk(Fwd, boltSpeed, dt, 1.8f);
                    if (moved <= 0f) yaw += 220f * dt;
                    if (Random.value < dt * 5f) FXManager.Spawn(FXType.DustSmall, transform.position, Quaternion.identity, 0.4f);
                    break;
                }
                case Act.Root:
                    // snout in the mud, shoving and tossing up clods
                    rootT += dt;
                    if (Random.value < dt * 2.5f) FXManager.Spawn(FXType.DustSmall, transform.position + Fwd * 0.85f, Quaternion.identity, 0.35f);
                    if (near != null && seen && nd < watchRange) { Go(Act.Watch); break; }
                    if (actT > idleT) { Go(Act.Idle); idleT = Random.Range(0.5f, 2f); }
                    break;
                case Act.Watch:
                    if (near == null || !seen || nd > watchRange + 1f) { Go(Act.Idle); idleT = Random.Range(1f, 2.5f); break; }
                    Face(near.transform.position - transform.position, 140f, dt);
                    break;
                case Act.Trot:
                    Face(trotTo - transform.position, 180f, dt);
                    if (FacingDot(trotTo) > 0.6f) moved = Walk(trotTo - transform.position, trotSpeed, dt);
                    if (FlatDist(trotTo) < 0.35f || (moved <= 0f && actT > 0.8f)) { Go(Act.Root); idleT = Random.Range(3f, 7f); }
                    if (near != null && seen && nd < watchRange) Go(Act.Watch);
                    break;
                default:
                    if (returning) { trotTo = home; Go(Act.Trot); break; }
                    if (near != null && seen && nd < watchRange) { Go(Act.Watch); break; }
                    if ((idleT -= dt) <= 0f)
                    {
                        Vector2 r = Random.insideUnitCircle * wanderRadius;
                        trotTo = home + new Vector3(r.x, 0f, r.y);
                        Go(Act.Trot);
                    }
                    break;
            }
            float speed = act == Act.Bolt || act == Act.Gore ? boltSpeed : trotSpeed;
            moveAmt = Mathf.MoveTowards(moveAmt, Mathf.Clamp01(moved / Mathf.Max(dt, 1e-4f) / speed), dt * 6f);
            gait += moved * (act == Act.Bolt || act == Act.Gore ? 2.3f : 4.2f);
            look = Mathf.MoveTowards(look, act == Act.Watch ? 1f : 0f, dt * 3f);
            if ((earT -= dt) <= 0f) { earFlick = 1f; earT = Random.Range(1.2f, 3.5f); }
            earFlick = Mathf.MoveTowards(earFlick, 0f, dt * 5f);
        }

        protected override void Pose(float dt)
        {
            float t = Time.time;
            float s = Mathf.Sin(gait), c = Mathf.Cos(gait);
            float m = moveAmt;
            bool run = act == Act.Bolt || act == Act.Gore;
            Vector2 rl = RecoilLean(20f);
            // legs (+x swings a foot back): a diagonal trot, or a bounding gallop (fore pair, then hind pair)
            float sw = run ? 48f : 30f;
            float fl = run ? -s * sw : -s * sw, fr = run ? -s * sw : s * sw;
            float hl = run ? -Mathf.Sin(gait + 2.2f) * sw : s * sw, hr = run ? -Mathf.Sin(gait + 2.2f) * sw : -s * sw;
            Rot("LegFL", new Vector3(fl * m, 0f, 0f));
            Rot("LegFR", new Vector3(fr * m, 0f, 0f));
            Rot("LegHL", new Vector3(hl * m, 0f, 0f));
            Rot("LegHR", new Vector3(hr * m, 0f, 0f));
            if (act == Act.Scrape) Rot("LegFR", new Vector3(Mathf.Sin(actT * 22f) * 30f + 10f, 0f, 0f));
            float pitch = run ? (act == Act.Gore ? 10f : -Mathf.Sin(gait) * 5f) : 0f;
            float lift = run ? Mathf.Abs(c) * 0.08f * m : Mathf.Abs(c) * 0.025f * m;
            if (act == Act.Scrape) pitch = 8f;
            Body(pitch + rl.x, rl.y + (act == Act.Root ? Mathf.Sin(t * 5f) * 4f : 0f), lift);
            // the head: down and shoving to root, low to gore, up to stare (+x pitches it down)
            float head = act == Act.Root ? 28f + Mathf.Sin(t * 8f) * 8f : act == Act.Gore || act == Act.Scrape ? 22f : -look * 14f + (run ? 6f : 4f * Mathf.Sin(t * 1.4f));
            Rot("Head", new Vector3(head, act == Act.Root ? Mathf.Sin(t * 3.3f) * 12f : 0f, 0f));
            // ears pricked to watch, laid flat running
            float lay = run ? -50f : act == Act.Watch ? 15f : -10f;
            float flick = Mathf.Sin(earFlick * Mathf.PI * 3f) * 20f * earFlick;
            Rot("EarL", new Vector3(lay, 0f, flick));
            Rot("EarR", new Vector3(lay, 0f, -flick * 0.5f));
            Rot("Tail", new Vector3(Mathf.Sin(t * (run ? 18f : 5f)) * 20f, Mathf.Sin(t * 3f) * 10f, 0f));
        }
    }
}
