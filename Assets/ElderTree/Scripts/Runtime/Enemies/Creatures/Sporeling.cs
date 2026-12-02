using ElderTree.Audio;
using ElderTree.Combat;
using ElderTree.FX;
using UnityEngine;

namespace ElderTree.Enemies
{
    /// <summary>
    /// A knee-high mushroom imp of the grotto: potters about its patch, and when a hunter comes near (and it can see
    /// them) it scurries in. Two blows: a clawing lunge (arms flung up, a hop forward) and, up close, a spore puff (the
    /// cap swells, shudders and bursts a cloud around it). Weak alone, a nuisance in threes. Model: Sporeling.fbx
    /// (Cap, ArmL, ArmR, LegL, LegR).
    /// </summary>
    public class Sporeling : Creature
    {
        [Header("Sporeling")]
        [Tooltip("It notices a hunter this close (with line of sight).")]
        public float aggroRange = 5.5f;
        [Tooltip("Past this distance it gives up the chase (as well as after losing sight of you for a while).")]
        public float giveUpRange = 10f;
        public float walkSpeed = 1.0f;
        public float runSpeed = 3.1f;
        public float lungeRange = 1.7f;
        public float puffRange = 2.4f;
        public float slapDamage = 14f;
        public float puffDamage = 11f;

        enum Act { None, SlapWind, Slap, PuffWind, Recover }
        Act act;
        float actT, cooldown, idleT, walkPhase, moveAmt, shudder, capSwell;
        Vector3 wanderTo;
        bool struck, wantPuff;
        float sArmL = -1f, sArmR = 1f, sLegL = -1f, sLegR = 1f;

        protected override void Start()
        {
            base.Start();
            sArmL = Side("ArmL"); sArmR = Side("ArmR"); sLegL = Side("LegL"); sLegR = Side("LegR");
            wanderTo = transform.position;
            idleT = Random.Range(0.5f, 3f);
        }

        protected override void OnHurt(in DamageInfo info, bool broke)
        {
            if (broke || act == Act.PuffWind) { Go(Act.Recover); actT = broke ? -0.8f : 0.2f; }
            // struck from afar while unaware: it comes for you
            if (target == null && temper == Temper.Hostile && info.source != null)
                target = info.source.GetComponentInParent<Player.PlayerController>();
        }

        void Go(Act a) { act = a; actT = 0f; struck = false; }

        protected override void Think(float dt)
        {
            cooldown -= dt;
            actT += dt;
            float moved = 0f;
            if (returning)
            {
                target = null;
                act = Act.None;
                Face(home - transform.position, 400f, dt);
                moved = Walk(home - transform.position, runSpeed * 0.8f, dt);
                moveAmt = Mathf.MoveTowards(moveAmt, moved / dt / runSpeed, dt * 6f);
                walkPhase += moved * 2.4f;
                return;
            }
            // who's about
            TrackTarget(giveUpRange, 0.6f, dt);
            if (target == null && !returning)
            {
                var pc = Nearest(aggroRange, out float d);
                if (pc != null && Mathf.Abs(pc.transform.position.y - transform.position.y) < 3.5f && CanSee(pc, 0.6f))
                {
                    target = pc;
                    cooldown = Mathf.Max(cooldown, 0.6f);
                    AudioManager.Play(Sfx.VineRustle, transform.position, 0.45f, 1.6f);
                    shudder = 0.6f;
                }
            }

            switch (act)
            {
                case Act.SlapWind:
                    if (target) Face(target.transform.position - transform.position, 540f, dt);
                    if (actT > 0.5f) { Go(Act.Slap); AudioManager.Play(Sfx.WhooshLight, transform.position, 0.6f, 1.5f); }
                    break;
                case Act.Slap:
                    moved = Walk(Quaternion.Euler(0, yaw, 0) * Vector3.forward, 6.5f * (1f - actT / 0.24f), dt);
                    if (!struck && actT > 0.08f && target != null && Vector3.Distance(target.transform.position, transform.position) < 1.45f &&
                        FacingDot(target.transform.position) > 0.3f)
                    {
                        struck = true;
                        Strike(target, slapDamage, 18f, ImpactWeight.Light, transform.position);
                    }
                    if (actT > 0.24f) { Go(Act.Recover); cooldown = Random.Range(1.4f, 2.4f); }
                    break;
                case Act.PuffWind:
                    shudder = 1f;
                    capSwell = Mathf.Clamp01(actT / 0.75f);
                    if (actT > 0.75f)
                    {
                        Puff();
                        Go(Act.Recover);
                        actT = -0.3f;
                        cooldown = Random.Range(2.2f, 3.2f);
                    }
                    break;
                case Act.Recover:
                    if (actT > 0.55f) act = Act.None;
                    break;
                default:
                    if (target != null)
                    {
                        Vector3 to = target.transform.position - transform.position;
                        float d = Flat(to).magnitude;
                        Face(to, 420f, dt);
                        // one roll per attack (not per frame): mostly slaps, now and then a spore puff
                        if (cooldown <= 0f && d < puffRange && wantPuff) { Go(Act.PuffWind); wantPuff = Random.value < 0.3f; AudioManager.Play(Sfx.SpellGather, transform.position, 0.35f, 1.8f); }
                        else if (cooldown <= 0f && d < lungeRange + 0.4f && FacingDot(target.transform.position) > 0.7f) { Go(Act.SlapWind); wantPuff = Random.value < 0.3f; }
                        else if (d > lungeRange * 0.8f) moved = Walk(to, runSpeed, dt);
                    }
                    else
                    {
                        // potter about the patch
                        if (FlatDist(wanderTo) < 0.3f)
                        {
                            idleT -= dt;
                            if (idleT <= 0f)
                            {
                                Vector2 r = Random.insideUnitCircle * wanderRadius;
                                wanderTo = home + new Vector3(r.x, 0f, r.y);
                                idleT = Random.Range(1.5f, 5f);
                            }
                        }
                        else
                        {
                            Face(wanderTo - transform.position, 200f, dt);
                            moved = Walk(wanderTo - transform.position, walkSpeed, dt);
                            if (moved <= 0f) wanderTo = transform.position;
                        }
                    }
                    break;
            }
            moveAmt = Mathf.MoveTowards(moveAmt, Mathf.Clamp01(moved / Mathf.Max(dt, 1e-4f) / runSpeed), dt * 6f);
            walkPhase += moved * 2.6f;
        }

        void Puff()
        {
            Vector3 c = transform.position + Vector3.up * 0.7f;
            FXManager.Spawn(FXType.Smoke, c, Quaternion.identity, 1.3f);
            FXManager.Spawn(FXType.FaeGlitter, c, Quaternion.identity, 1.2f);
            AudioManager.Play(Sfx.BombPop, c, 0.55f, 1.5f);
            Dev.HitDebug.Cylinder(gameObject, "Spore puff", transform.position, puffRange, 0f, 2f);
            foreach (var pc in Player.PlayerController.All)
                if (pc != null && !pc.IsDead && FlatDist(pc.transform.position) < puffRange && Mathf.Abs(pc.transform.position.y - transform.position.y) < 2f)
                    Strike(pc, puffDamage, 12f, ImpactWeight.Light, transform.position);
            capSwell = 0f;
        }

        protected override void Pose(float dt)
        {
            float s = Mathf.Sin(walkPhase), c = Mathf.Cos(walkPhase);
            float m = moveAmt;
            shudder = Mathf.MoveTowards(shudder, 0f, dt * 1.5f);
            if (act != Act.PuffWind) capSwell = Mathf.MoveTowards(capSwell, 0f, dt * 4f);
            float t = Time.time;
            float jit = shudder * Mathf.Sin(t * 55f) * 5f;
            Vector2 rl = RecoilLean();

            float armUp = 0f, capBack = 0f, lean = m * 8f, lift = Mathf.Abs(c) * 0.05f * m;
            if (act == Act.SlapWind) { float k = Mathf.Clamp01(actT / 0.35f); armUp = 140f * k; capBack = -18f * k; lean = -10f * k; }
            else if (act == Act.Slap) { float k = Mathf.Clamp01(actT / 0.12f); armUp = 140f - 190f * k; capBack = 14f * k; lean = 18f; lift = Mathf.Sin(Mathf.Clamp01(actT / 0.24f) * Mathf.PI) * 0.25f; }
            else if (act == Act.Recover) { float k = Mathf.Clamp01(1f - actT / 0.55f); armUp = -40f * k; lean = 10f * k; }
            if (IsStaggered) { lean = 32f; capBack = 20f; armUp = -30f; lift = -0.12f; }

            Body(lean + rl.x + jit * 0.3f, rl.y + jit, lift, capSwell * -0.12f);
            Rot("Cap", new Vector3(capBack + Mathf.Sin(t * 2.1f) * 3f, Mathf.Sin(t * 0.9f) * 6f, jit));
            if (parts.TryGetValue("Cap", out var cap) && cap.t) cap.t.localScale = Vector3.one * (1f + capSwell * 0.35f);
            float swing = 38f * m;
            Rot("LegL", new Vector3(-s * swing, 0f, 0f));
            Rot("LegR", new Vector3(s * swing, 0f, 0f));
            Rot("ArmL", new Vector3(s * swing * 0.8f - armUp, 0f, sArmL * (10f + armUp * 0.12f)));
            Rot("ArmR", new Vector3(-s * swing * 0.8f - armUp, 0f, sArmR * (10f + armUp * 0.12f)));
        }
    }
}
