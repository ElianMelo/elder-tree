using ElderTree.Audio;
using ElderTree.Combat;
using ElderTree.FX;
using UnityEngine;

namespace ElderTree.Enemies
{
    /// <summary>
    /// A bog-fish the size of a dog: it lies in the mud with its frog eyes up, now and then crutching a few steps on its
    /// fins. A hunter in view and close, it comes for you in lurching fin-hops. Two blows: a lunge bite (it rears, the jaw
    /// drops open, then it throws itself forward and snaps) and, a little further off, a mud spit (it swells, the dorsal
    /// sail goes up, and it spits a cone of mud at your legs). Model: Mudskipper.fbx (Head > Jaw, FinL, FinR, Tail, Dorsal).
    /// </summary>
    public class Mudskipper : Creature
    {
        [Header("Mudskipper")]
        [Tooltip("It notices a hunter this close (with line of sight).")]
        public float aggroRange = 7f;
        [Tooltip("Past this distance it gives up the chase (as well as after losing sight of you for a while).")]
        public float giveUpRange = 12f;
        public float crawlSpeed = 0.8f;
        public float hopSpeed = 3.4f;
        public float biteRange = 1.9f;
        public float spitRange = 4.2f;
        public float biteDamage = 16f;
        public float spitDamage = 10f;

        enum Act { None, BiteWind, Bite, SpitWind, Spit, Recover }
        Act act;
        float actT, cooldown, idleT, gait, moveAmt, swell, sail, blink;
        Vector3 wanderTo;
        bool struck, wantSpit;
        float sFinL = -1f, sFinR = 1f;

        protected override void Start()
        {
            base.Start();
            sFinL = Side("FinL"); sFinR = Side("FinR");
            wanderTo = transform.position;
            idleT = Random.Range(1f, 4f);
        }

        protected override void OnHurt(in DamageInfo info, bool broke)
        {
            if (broke || act == Act.SpitWind) { Go(Act.Recover); actT = broke ? -0.8f : 0.1f; }
            if (target == null && info.source != null) target = info.source.GetComponentInParent<Player.PlayerController>();
        }

        void Go(Act a) { act = a; actT = 0f; struck = false; }

        Vector3 Fwd => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

        protected override void Think(float dt)
        {
            cooldown -= dt;
            actT += dt;
            float moved = 0f;
            if (returning)
            {
                target = null;
                act = Act.None;
                Face(home - transform.position, 300f, dt);
                moved = Walk(home - transform.position, hopSpeed * 0.7f, dt);
                moveAmt = Mathf.MoveTowards(moveAmt, 1f, dt * 4f);
                gait += moved * 2.2f;
                return;
            }
            TrackTarget(giveUpRange, 0.5f, dt);
            if (target == null)
            {
                var pc = Nearest(aggroRange, out _);
                if (pc != null && Mathf.Abs(pc.transform.position.y - transform.position.y) < 3f && CanSee(pc, 0.5f))
                {
                    target = pc;
                    cooldown = Mathf.Max(cooldown, 0.7f);
                    sail = 1f;
                    AudioManager.Play(Sfx.WaterSplash, transform.position, 0.35f, 1.5f);
                }
            }

            switch (act)
            {
                case Act.BiteWind:
                    if (target) Face(target.transform.position - transform.position, 500f, dt);
                    if (actT > 0.5f) { Go(Act.Bite); AudioManager.Play(Sfx.WhooshLight, transform.position, 0.55f, 1.2f); }
                    break;
                case Act.Bite:
                    moved = Walk(Fwd, 8f * (1f - actT / 0.28f), dt);
                    if (!struck && actT > 0.1f && target != null && Vector3.Distance(target.transform.position, transform.position) < 1.6f &&
                        FacingDot(target.transform.position) > 0.35f)
                    {
                        struck = true;
                        AudioManager.Play(Sfx.JawSnap, transform.position + Fwd * 0.6f, 0.6f, 1.6f);
                        Strike(target, biteDamage, 20f, ImpactWeight.Light, transform.position);
                    }
                    if (actT > 0.28f)
                    {
                        if (!struck) AudioManager.Play(Sfx.JawSnap, transform.position + Fwd * 0.6f, 0.4f, 1.7f);
                        Go(Act.Recover);
                        cooldown = Random.Range(1.3f, 2.2f);
                    }
                    break;
                case Act.SpitWind:
                    if (target) Face(target.transform.position - transform.position, 360f, dt);
                    swell = Mathf.Clamp01(actT / 0.7f);
                    if (actT > 0.7f) { Spit(); Go(Act.Spit); }
                    break;
                case Act.Spit:
                    if (actT > 0.3f) { Go(Act.Recover); cooldown = Random.Range(2f, 3f); }
                    break;
                case Act.Recover:
                    if (actT > 0.5f) act = Act.None;
                    break;
                default:
                    if (target != null)
                    {
                        Vector3 to = target.transform.position - transform.position;
                        float d = Flat(to).magnitude;
                        Face(to, 360f, dt);
                        if (cooldown <= 0f && wantSpit && d > biteRange && d < spitRange && FacingDot(target.transform.position) > 0.85f)
                        {
                            Go(Act.SpitWind);
                            wantSpit = Random.value < 0.35f;
                            AudioManager.Play(Sfx.WaterSplash, transform.position, 0.4f, 0.7f);
                        }
                        else if (cooldown <= 0f && d < biteRange + 0.3f && FacingDot(target.transform.position) > 0.75f)
                        {
                            Go(Act.BiteWind);
                            wantSpit = Random.value < 0.35f;
                        }
                        else if (d > biteRange * 0.85f) moved = Walk(to, hopSpeed * (0.45f + 0.55f * Mathf.Abs(Mathf.Sin(gait))), dt);
                    }
                    else
                    {
                        // a few crutching steps across its patch, then a long sulk in the mud
                        if (FlatDist(wanderTo) < 0.3f)
                        {
                            idleT -= dt;
                            if (idleT <= 0f)
                            {
                                Vector2 r = Random.insideUnitCircle * wanderRadius;
                                wanderTo = home + new Vector3(r.x, 0f, r.y);
                                idleT = Random.Range(2.5f, 6f);
                            }
                        }
                        else
                        {
                            Face(wanderTo - transform.position, 160f, dt);
                            moved = Walk(wanderTo - transform.position, crawlSpeed, dt);
                            if (moved <= 0f) wanderTo = transform.position;
                        }
                    }
                    break;
            }
            moveAmt = Mathf.MoveTowards(moveAmt, Mathf.Clamp01(moved / Mathf.Max(dt, 1e-4f) / hopSpeed * 2f), dt * 5f);
            gait += moved * 3.1f;
        }

        void Spit()
        {
            Vector3 mouth = transform.position + Fwd * 0.7f + Vector3.up * 0.25f;
            FXManager.Spawn(FXType.Splash, mouth + Fwd * 0.8f, Quaternion.LookRotation(Fwd), 0.8f);
            FXManager.Spawn(FXType.Dust, mouth + Fwd * 1.8f, Quaternion.identity, 0.9f);
            AudioManager.Play(Sfx.BombPop, mouth, 0.5f, 0.75f);
            Dev.HitDebug.Cylinder(gameObject, "Mud spit", transform.position + Fwd * spitRange * 0.5f, spitRange * 0.5f, 0f, 1.6f);
            foreach (var pc in Player.PlayerController.All)
            {
                if (pc == null || pc.IsDead) continue;
                Vector3 d = Flat(pc.transform.position - transform.position);
                if (d.magnitude > spitRange || Vector3.Angle(Fwd, d) > 32f || Mathf.Abs(pc.transform.position.y - transform.position.y) > 1.8f) continue;
                Strike(pc, spitDamage, 26f, ImpactWeight.Light, transform.position);
            }
            swell = 0f;
        }

        protected override void Pose(float dt)
        {
            float t = Time.time;
            float s = Mathf.Sin(gait), c = Mathf.Cos(gait);
            float m = moveAmt;
            if (act != Act.SpitWind) swell = Mathf.MoveTowards(swell, 0f, dt * 5f);
            sail = Mathf.MoveTowards(sail, target != null ? 1f : 0f, dt * 1.5f);
            if ((blink -= dt) < -0.12f) blink = Random.Range(2f, 5f);
            Vector2 rl = RecoilLean(26f);

            // a fin-crutch: both fins plant and the body heaves forward over them, the tail pushing
            float heave = Mathf.Max(0f, s) * m;
            float pitch = -heave * 10f, lift = heave * 0.14f, jaw = 4f + Mathf.Sin(t * 1.3f) * 2f, head = 0f;
            float fin = -s * 38f * m, tail = c * 20f * m + Mathf.Sin(t * 1.7f) * 6f;
            if (act == Act.BiteWind) { float k = Mathf.Clamp01(actT / 0.4f); pitch = -22f * k; head = -16f * k; jaw = 48f * k; lift = 0.1f * k; fin = -30f * k; }
            else if (act == Act.Bite) { float k = Mathf.Clamp01(actT / 0.12f); pitch = Mathf.Lerp(-22f, 14f, k); head = Mathf.Lerp(-16f, 8f, k); jaw = Mathf.Lerp(48f, 0f, k); lift = Mathf.Sin(Mathf.Clamp01(actT / 0.28f) * Mathf.PI) * 0.3f; fin = 40f; tail = -25f; }
            else if (act == Act.SpitWind) { pitch = -8f * swell; head = -12f * swell; jaw = 8f + 10f * swell; tail = Mathf.Sin(t * 30f) * 8f * swell; }
            else if (act == Act.Spit) { float k = 1f - Mathf.Clamp01(actT / 0.3f); jaw = 55f * k; head = -6f * k; pitch = 6f * k; }
            else if (act == Act.Recover) { float k = Mathf.Clamp01(1f - actT / 0.5f); pitch = 6f * k; jaw = 10f * k; }
            if (IsStaggered) { pitch = 4f; lift = -0.05f; jaw = 30f; fin = 50f; tail = Mathf.Sin(t * 22f) * 25f; }

            Body(pitch + rl.x, rl.y + Mathf.Sin(gait * 0.5f) * 5f * m, lift, -swell * 0.1f);
            Rot("Head", new Vector3(head, Mathf.Sin(t * 0.7f) * 4f, 0f));
            Rot("Jaw", new Vector3(jaw, 0f, 0f));
            // fins swing fore and aft about the shoulder (+x pushes a fin back)
            Rot("FinL", new Vector3(fin, 0f, sFinL * 6f));
            Rot("FinR", new Vector3(fin, 0f, sFinR * 6f));
            Rot("Tail", new Vector3(0f, tail, 0f));
            // the sail folds flat at rest, stands when it hunts or swells
            Rot("Dorsal", new Vector3(Mathf.Lerp(-55f, 0f, Mathf.Max(sail, swell)), 0f, 0f));
        }
    }
}
