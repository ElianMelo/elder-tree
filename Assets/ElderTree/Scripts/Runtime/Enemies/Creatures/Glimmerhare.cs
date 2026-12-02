using ElderTree.Audio;
using ElderTree.Combat;
using UnityEngine;

namespace ElderTree.Enemies
{
    /// <summary>
    /// A small dark cave hare with glowing ear tips and tail: harmless, and wary. It nibbles the moss with little hops
    /// between patches; a hunter in view makes it sit up, ears tall, and watch; come close (or charge in, or strike it) and it
    /// bolts in long zig-zag bounds, then settles again further off. A neutral: it never fights back.
    /// Model: Glimmerhare.fbx (Head > EarL, EarR; LegFL, LegFR, LegHL, LegHR, Tail).
    /// </summary>
    public class Glimmerhare : Creature
    {
        [Header("Glimmerhare")]
        public float alertRange = 9f;
        [Tooltip("A hunter this close sends it running.")]
        public float boltRange = 4.5f;
        [Tooltip("A hunter sprinting within this range sends it running too.")]
        public float boltSprintRange = 10f;
        public float boltSpeed = 6.2f;
        public float hopSpeed = 1.4f;

        float idleT, alert, boltT, hopPhase, hopping, zig, zigT, nibble, earTwitch, earTwitchT, sitUp;
        Vector3 hopTo, fleeFrom;

        protected override void Start()
        {
            temper = Temper.Skittish;
            base.Start();
            hopTo = transform.position;
            idleT = Random.Range(1.5f, 4f);
            earTwitchT = Random.Range(1f, 3f);
        }

        protected override void OnHurt(in DamageInfo info, bool broke) => Bolt(lastAttacker);

        void Bolt(Vector3 from)
        {
            if (boltT <= 0f) AudioManager.Play(Sfx.WhooshLight, transform.position, 0.3f, 1.8f);
            boltT = Random.Range(2.4f, 3.4f);
            fleeFrom = from;
            zigT = 0f;
        }

        protected override void Think(float dt)
        {
            float moved = 0f;
            var near = Nearest(Mathf.Max(alertRange, boltSprintRange), out float nd);
            bool seen = near != null && CanSee(near, 0.35f);
            // close by it hears you even unseen; a charging hunter it must see
            if (!returning && near != null && (nd < boltRange || (seen && near.IsSprinting && nd < boltSprintRange)))
                Bolt(near.transform.position);

            if (boltT > 0f && !returning)
            {
                // running: long bounds away, zig-zagging, bending back toward home so it doesn't corner itself
                boltT -= dt;
                if ((zigT -= dt) <= 0f) { zig = Random.Range(-40f, 40f); zigT = Random.Range(0.35f, 0.7f); }
                Vector3 away = Flat(transform.position - fleeFrom);
                if (away.sqrMagnitude < 0.01f) away = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                Vector3 dir = Quaternion.Euler(0, zig, 0) * (away.normalized + Flat(home - transform.position).normalized * 0.3f).normalized;
                Face(dir, 540f, dt);
                moved = Walk(Quaternion.Euler(0, yaw, 0) * Vector3.forward, boltSpeed, dt, 2f);
                if (moved <= 0f) yaw += 200f * dt;               // a wall or a drop: veer off
                hopping = 1f;
                alert = 1f;
                sitUp = Mathf.MoveTowards(sitUp, 0f, dt * 6f);
                hopPhase += dt / 0.3f;
            }
            else if (returning)
            {
                Face(home - transform.position, 300f, dt);
                moved = Walk(home - transform.position, hopSpeed * 1.8f, dt);
                hopping = moved > 0f ? 1f : 0f;
                hopPhase += dt / 0.4f * hopping;
            }
            else
            {
                // watching: sat up, ears tall, turned toward whoever it sees
                bool watch = near != null && seen && nd < alertRange;
                alert = Mathf.MoveTowards(alert, watch ? 1f : 0f, dt * (watch ? 4f : 0.6f));
                sitUp = Mathf.MoveTowards(sitUp, watch ? 1f : 0f, dt * 3f);
                if (watch)
                {
                    Face(near.transform.position - transform.position, 220f, dt);
                    hopping = 0f;
                }
                else if (FlatDist(hopTo) > 0.3f)
                {
                    // little hops from patch to patch
                    Face(hopTo - transform.position, 260f, dt);
                    if (FacingDot(hopTo) > 0.8f)
                    {
                        moved = Walk(hopTo - transform.position, hopSpeed * (0.6f + Mathf.Abs(Mathf.Sin(hopPhase * Mathf.PI)) * 1.4f), dt, 0.8f);
                        if (moved <= 0f) hopTo = transform.position;
                    }
                    hopping = 1f;
                    hopPhase += dt / 0.42f;
                }
                else
                {
                    hopping = Mathf.MoveTowards(hopping, 0f, dt * 6f);
                    if ((idleT -= dt) <= 0f)
                    {
                        Vector2 r = Random.insideUnitCircle * wanderRadius;
                        hopTo = home + new Vector3(r.x, 0f, r.y);
                        idleT = Random.Range(2f, 5f);
                    }
                }
            }
            // between hops the phase rests at the bottom of a bound
            if (hopping < 0.5f) hopPhase = Mathf.MoveTowards(hopPhase, Mathf.Ceil(hopPhase), dt * 3f);
            nibble = hopping < 0.2f && sitUp < 0.2f ? nibble + dt : 0f;
            if ((earTwitchT -= dt) <= 0f) { earTwitch = 1f; earTwitchT = Random.Range(1.2f, 3.5f); }
            earTwitch = Mathf.MoveTowards(earTwitch, 0f, dt * 5f);
        }

        protected override void Pose(float dt)
        {
            float t = Time.time;
            // a bound: up and forward, the body stretching out in the air and bunching on landing
            float k = hopPhase - Mathf.Floor(hopPhase);
            float air = Mathf.Sin(k * Mathf.PI) * hopping;
            float big = boltT > 0f ? 1f : 0.45f;
            Vector2 rl = RecoilLean(18f);
            float pitch = -sitUp * 34f + (k < 0.5f ? -14f : 10f) * air * big;
            Body(pitch + rl.x, rl.y, air * 0.34f * big + sitUp * 0.06f + Mathf.Sin(t * 2.6f) * 0.004f);
            // hind legs kick back as it launches, tuck as it lands; fore legs reach ahead
            float kick = Mathf.Sin(k * Mathf.PI * 2f) * hopping;
            Rot("LegHL", new Vector3(kick * 50f * big + sitUp * 25f, 0f, 0f));      // +x swings a foot back
            Rot("LegHR", new Vector3(kick * 50f * big + sitUp * 25f, 0f, 0f));
            Rot("LegFL", new Vector3(-kick * 40f * big - sitUp * 10f, 0f, 0f));
            Rot("LegFR", new Vector3(-kick * 40f * big - sitUp * 10f, 0f, 0f));
            // the head: a nibbling nod at the moss, up and level when watching
            float chew = nibble > 0f ? Mathf.Max(0f, Mathf.Sin(t * 7f)) * 9f + 18f : 0f;
            Rot("Head", new Vector3(chew - alert * 6f + sitUp * 22f, 0f, 0f));
            // ears: laid back when running, tall when alert, a flick now and then
            float lay = boltT > 0f ? 55f : 18f * (1f - alert);
            float flick = Mathf.Sin(earTwitch * Mathf.PI * 3f) * 18f * earTwitch;
            Rot("EarL", new Vector3(-lay, 0f, -8f + flick));      // -x tips an ear back
            Rot("EarR", new Vector3(-lay, 0f, 8f));
            Rot("Tail", new Vector3(Mathf.Sin(t * 9f) * 8f * alert, 0f, 0f));
        }
    }
}
