using ElderTree.Audio;
using ElderTree.Combat;
using ElderTree.FX;
using UnityEngine;

namespace ElderTree.Enemies
{
    /// <summary>
    /// A grey marsh heron taller than a gnome. It wades the shallows in slow high steps, stands stock still with its
    /// neck drawn back, and stabs down at the water now and then. A hunter in view makes it stretch its neck tall and
    /// watch; come close, sprint at it or strike it and it runs three long strides with its wings opening, takes off
    /// and flaps low over the marsh to land somewhere else on its patch, away from you. A neutral: it never fights.
    /// Model: Stiltwader.fbx (Neck > Head, WingL, WingR, LegL, LegR, Tail).
    /// </summary>
    public class Stiltwader : Creature
    {
        [Header("Stiltwader")]
        public float wadeSpeed = 0.55f;
        public float watchRange = 10f;
        [Tooltip("A hunter this close sends it up.")]
        public float spookRange = 5f;
        [Tooltip("A hunter sprinting within this range sends it up too.")]
        public float spookSprintRange = 11f;
        public float flySpeed = 6.5f;
        [Tooltip("How far it flies when it's put up (m).")]
        public Vector2 flightLength = new Vector2(9f, 15f);

        enum Act { Idle, Wade, Fish, Run, Fly, Land }
        Act act = Act.Idle;
        float actT, idleT, gait, moveAmt, watch, strike, wingOpen, flap, flapRate, neckBack, fishAt;
        Vector3 wadeTo, from, to, runDir;
        float flightT, flightDur, arc;
        bool splashed;
        float sWingL = -1f, sWingR = 1f;

        protected override void Start()
        {
            temper = Temper.Skittish;
            base.Start();
            sWingL = Side("WingL"); sWingR = Side("WingR");
            wadeTo = transform.position;
            idleT = Random.Range(1f, 4f);
        }

        bool Airborne => act == Act.Fly;
        protected override bool Flies => Airborne;
        protected override void LateUpdate() { if (!Airborne) base.LateUpdate(); }

        protected override void OnHurt(in DamageInfo info, bool broke)
        {
            if (act != Act.Run && act != Act.Fly) Spook(lastAttacker);
        }

        void Go(Act a) { act = a; actT = 0f; }

        void Spook(Vector3 threat)
        {
            runDir = Flat(transform.position - threat);
            if (runDir.sqrMagnitude < 0.01f) runDir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            runDir.Normalize();
            Go(Act.Run);
            AudioManager.Play(Sfx.WhooshLight, transform.position, 0.4f, 0.7f);
        }

        /// <summary>Somewhere to land: on its patch (inside the leash), on open level ground, away from every hunter.</summary>
        bool PickLanding(out Vector3 spot)
        {
            spot = transform.position;
            float best = -1f;
            for (int i = 0; i < 16; i++)
            {
                Vector3 d = runDir;
                d = Quaternion.Euler(0f, Random.Range(-70f, 70f), 0f) * d;
                Vector3 p = transform.position + d * Random.Range(flightLength.x, flightLength.y);
                if (Flat(p - home).magnitude > leash - 1.5f) p = home + Flat(p - home).normalized * (leash - 1.5f) * Random.Range(0.4f, 1f);
                if (!Physics.Raycast(p + Vector3.up * 12f, Vector3.down, out var hit, 30f, Blast.GroundMask, QueryTriggerInteraction.Ignore)) continue;
                if (hit.normal.y < 0.8f || Mathf.Abs(hit.point.y - transform.position.y) > 4f) continue;
                if (FlatDist(hit.point) < 6f) continue;
                float near = 99f;
                foreach (var pc in Player.PlayerController.All)
                    if (pc != null && !pc.IsDead) near = Mathf.Min(near, Flat(pc.transform.position - hit.point).magnitude);
                Vector3 a = transform.position + Vector3.up * 3f, b = hit.point + Vector3.up * 3f;
                if (Physics.Linecast(a, b, Blast.GroundMask, QueryTriggerInteraction.Ignore)) continue;
                if (near > best) { best = near; spot = hit.point; }
            }
            return best >= 0f;
        }

        protected override void Think(float dt)
        {
            actT += dt;
            float moved = 0f;
            var near = Nearest(Mathf.Max(watchRange, spookSprintRange), out float nd);
            bool seen = near != null && CanSee(near, 1.5f);
            if (act != Act.Run && act != Act.Fly && act != Act.Land && near != null &&
                (nd < spookRange || (seen && near.IsSprinting && nd < spookSprintRange)))
                Spook(near.transform.position);

            switch (act)
            {
                case Act.Run:
                    // three long strides, wings coming open
                    Face(runDir, 500f, dt);
                    moved = Walk(runDir, 3.2f + actT * 4f, dt, 2f);
                    wingOpen = Mathf.MoveTowards(wingOpen, 1f, dt * 2.5f);
                    if (actT > 0.55f)
                    {
                        if (!PickLanding(out to)) { Go(Act.Idle); break; }
                        from = transform.position;
                        flightDur = Mathf.Max(1.2f, Flat(to - from).magnitude / flySpeed);
                        arc = 2.6f + Mathf.Abs(to.y - from.y) * 0.5f;
                        flightT = 0f;
                        Go(Act.Fly);
                        FXManager.Spawn(FXType.Splash, transform.position, Quaternion.identity, 0.5f);
                        AudioManager.Play(Sfx.WhooshHeavy, transform.position, 0.45f, 0.8f);
                    }
                    break;
                case Act.Fly:
                {
                    flightT += dt;
                    float s = Mathf.Clamp01(flightT / flightDur);
                    Vector3 p = Vector3.Lerp(from, to, s);
                    // up fast off the ground, a long low glide, then down onto its feet
                    p.y = Mathf.Lerp(from.y, to.y, s) + arc * Mathf.Sin(Mathf.Pow(s, 0.7f) * Mathf.PI);
                    Vector3 step = p - transform.position;
                    if (Flat(step).sqrMagnitude > 1e-6f) Face(Flat(step), 300f, dt);
                    transform.position = p;
                    wingOpen = 1f;
                    flapRate = s < 0.3f ? 11f : s > 0.8f ? 13f : 6f;
                    if (s >= 1f) { Go(Act.Land); FXManager.Spawn(FXType.Splash, transform.position, Quaternion.identity, 0.4f); }
                    break;
                }
                case Act.Land:
                    wingOpen = Mathf.MoveTowards(wingOpen, 0f, dt * 1.6f);
                    if (actT > 0.9f) { Go(Act.Idle); idleT = Random.Range(2f, 4f); }
                    break;
                case Act.Fish:
                    // stock still, neck drawn back... then the stab
                    if (!splashed && actT > fishAt)
                    {
                        splashed = true;
                        strike = 1f;
                        Vector3 beak = transform.position + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.75f;
                        FXManager.Spawn(FXType.Splash, beak, Quaternion.identity, 0.3f);
                        AudioManager.Play(Sfx.WaterSplash, beak, 0.25f, 1.6f);
                    }
                    if (actT > fishAt + 1.2f) { Go(Act.Idle); idleT = Random.Range(1f, 3f); }
                    break;
                case Act.Wade:
                    Face(wadeTo - transform.position, 90f, dt);
                    if (FacingDot(wadeTo) > 0.7f) moved = Walk(wadeTo - transform.position, wadeSpeed * (0.3f + Mathf.Abs(Mathf.Sin(gait)) * 1.4f), dt, 0.8f);
                    if (FlatDist(wadeTo) < 0.3f || (moved <= 0f && actT > 1f)) { Go(Act.Idle); idleT = Random.Range(1f, 4f); }
                    break;
                default:
                    if (returning) { wadeTo = home; Go(Act.Wade); break; }
                    if (near != null && seen && nd < watchRange) { Face(near.transform.position - transform.position, 120f, dt); break; }
                    if ((idleT -= dt) <= 0f)
                    {
                        if (Random.value < 0.45f) { Go(Act.Fish); fishAt = Random.Range(1.6f, 3.2f); splashed = false; }
                        else
                        {
                            Vector2 r = Random.insideUnitCircle * wanderRadius;
                            wadeTo = home + new Vector3(r.x, 0f, r.y);
                            Go(Act.Wade);
                        }
                    }
                    break;
            }
            watch = Mathf.MoveTowards(watch, near != null && seen && nd < watchRange && act != Act.Fly ? 1f : 0f, dt * 2f);
            if (act != Act.Run && act != Act.Fly && act != Act.Land) wingOpen = Mathf.MoveTowards(wingOpen, 0f, dt * 2f);
            moveAmt = Mathf.MoveTowards(moveAmt, Mathf.Clamp01(moved / Mathf.Max(dt, 1e-4f) / 3f), dt * 5f);
            gait += moved * 2.2f;
            strike = Mathf.MoveTowards(strike, 0f, dt * 2.2f);
            neckBack = Mathf.MoveTowards(neckBack, act == Act.Fish && !splashed ? 1f : 0f, dt * 2f);
        }

        protected override void Pose(float dt)
        {
            float t = Time.time;
            Vector2 rl = RecoilLean(16f);
            bool air = act == Act.Fly;
            flap += dt * (air ? flapRate : 9f);
            float f = Mathf.Sin(flap);
            // legs: slow high wading steps; running strides; trailing straight back in the air (+x swings a foot back)
            float s = Mathf.Sin(gait);
            float legL = air ? 75f : -s * (act == Act.Run ? 45f : 26f) * Mathf.Max(moveAmt, act == Act.Run ? 1f : 0f);
            float legR = air ? 75f : s * (act == Act.Run ? 45f : 26f) * Mathf.Max(moveAmt, act == Act.Run ? 1f : 0f);
            if (act == Act.Land) { float k = 1f - Mathf.Clamp01(actT / 0.3f); legL = legR = 40f * k; }
            Rot("LegL", new Vector3(legL, 0f, 0f));
            Rot("LegR", new Vector3(legR, 0f, 0f));
            // the body: level in the air, a forward lean running, a bob as it wades
            float pitch = air ? 8f : act == Act.Run ? 18f : act == Act.Fish ? 10f * (1f - strike) + 22f * strike : 0f;
            float lift = air ? 0f : -Mathf.Abs(Mathf.Cos(gait)) * 0.03f * moveAmt;
            Body(pitch + rl.x, rl.y, lift);
            // the neck: tall to watch, drawn back to fish then flung down, tucked into an S in flight
            float neck = air ? -40f : -22f * watch - 30f * neckBack + 70f * strike;
            Rot("Neck", new Vector3(neck + Mathf.Sin(t * 0.9f) * 2f, 0f, 0f));
            Rot("Head", new Vector3(air ? 35f : 10f * neckBack - 15f * strike + 6f * watch, Mathf.Sin(t * 0.6f) * 10f * (1f - watch), 0f));
            // wings: folded back along the body; to fly they swing out sideways at the shoulder, then beat up and down
            float beat = wingOpen * (air ? f * 45f : f * 10f) + wingOpen * 10f;
            WingPose("WingL", sWingL, wingOpen * 82f, beat);
            WingPose("WingR", sWingR, wingOpen * 82f, beat);
            if (air && Mathf.Sin(flap - dt * flapRate) > 0f && f <= 0f) AudioManager.Play(Sfx.WhooshLight, transform.position, 0.18f, 0.6f);
            Rot("Tail", new Vector3(air ? -15f : Mathf.Sin(t * 1.3f) * 3f, 0f, 0f));
        }

        /// <summary>A folded wing (lying back along the body) swung <paramref name="open"/> degrees out from the side, then
        /// raised <paramref name="beat"/> degrees about the body's long axis.</summary>
        void WingPose(string name, float side, float open, float beat)
        {
            if (!parts.TryGetValue(name, out var p) || p.t == null) return;
            p.t.localRotation = Quaternion.AngleAxis(side * beat, Vector3.forward) * Quaternion.AngleAxis(-side * open, Vector3.up) * p.rest;
        }
    }
}
