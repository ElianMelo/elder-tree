using System.Collections;
using ElderTree.Audio;
using ElderTree.CameraSystem;
using ElderTree.FX;
using ElderTree.Player;
using ElderTree.World;
using UnityEngine;

namespace ElderTree.Enemies
{
    /// <summary>
    /// The Crocodile on a hunt map (World/HuntDirector, "The Drowned Marches"). Between bouts it sleeps on the ground in a
    /// clearing, engine cold, snoring; come near and it stirs and turns its snout to follow you. The first time, it is
    /// found asleep beside its airstrip and the departure cinematic plays. Found again (or struck), it snorts, roars, cranks
    /// its props and scrambles into the air (a short run and a hard climb: the trees close in round a hunt clearing) and
    /// fights over the clearing as it does over the garrison, its heights measured from the region's floor. Past each of
    /// the director's health thresholds it breaks off: a roar, a climb high over the canopy, a straight flight to another
    /// region, a circling descent and a touchdown, and it sleeps again there. Its wounds carry over; it can't be
    /// stance-broken while it flies between regions.
    /// </summary>
    public partial class CrocodileBoss : IHuntBoss
    {
        [Header("Hunt")]
        [Tooltip("Cruising speed between regions (m/s).")]
        public float huntTravelSpeed = 19f;
        [Tooltip("Height over the higher of the two regions' floors it crosses the canopy at (m).")]
        public float huntTravelHeight = 34f;
        [Tooltip("Its fight orbit over a hunt clearing (the clearings are smaller than the garrison's field).")]
        public float huntArenaRadius = 11f;
        [Tooltip("Its fight height over a hunt clearing's floor: clear of the banks round it.")]
        public float huntCruiseAltitude = 13f;
        [Tooltip("Turn-rate multiplier on hunt maps: its circles have to fit a clearing ringed by trees.")]
        public float huntTurnBoost = 2f;

        bool huntTravel, huntBegun, huntMet;
        float baseCruiseAltitude = -1f;

        public bool HuntRoaming => State == Mode.Roaming;
        public bool HuntTravelling => huntTravel;

        /// <summary>On a hunt map (the takeoff scrambles, the run-ins pick open sky, the moves stay over the clearing).</summary>
        bool Hunting => huntBegun && HuntDirector.Instance != null;

        /// <summary>A hunt threshold is crossed: break off and fly (not while knocked down, crashing or already going).</summary>
        bool HuntFleeDue
        {
            get
            {
                var d = HuntDirector.Instance;
                return d != null && huntBegun && !huntTravel && State != Mode.Staggered && State != Mode.Dead && State != Mode.Crashing &&
                       State != Mode.Cinematic && d.FleeDue(health / Mathf.Max(1f, maxHealth));
            }
        }

        /// <summary>Where it aims its swoops and runs: you, but never further out than the clearing's edge (on a hunt map you
        /// may stand on a bank it would fly into).</summary>
        Vector3 Aim
        {
            get
            {
                Vector3 p = PlayerPos;
                if (!Hunting) return p;
                Vector3 r = Flat(p - arenaCenter);
                float max = arenaRadius - 1f;
                return r.magnitude > max ? arenaCenter + r.normalized * max + Vector3.up * (p.y - arenaCenter.y) : p;
            }
        }

        /// <summary>Is the straight line between two points in the air blocked by the ground (banks, rocks, the upland)?</summary>
        static bool SkyBlocked(Vector3 a, Vector3 b) => Physics.Linecast(a, b, Blast.GroundMask, QueryTriggerInteraction.Ignore);

        void ApplyHuntScale()
        {
            if (baseCruiseAltitude < 0f) baseCruiseAltitude = cruiseAltitude;
            cruiseAltitude = Mathf.Max(baseCruiseAltitude, huntCruiseAltitude);
        }

        // ================================================================== IHuntBoss
        public void HuntRoam(Vector3 rest, float fightRadius)
        {
            StopAllCoroutines();
            brain = null;
            ClearProjectiles();
            EndIntroDressing();
            gameObject.SetActive(true);
            if (!huntBegun)
            {
                huntBegun = true;
                health = maxHealth;
                poise = maxPoise;
                phaseTwo = false;
            }
            ApplyHuntScale();
            arenaCenter = rest;
            arenaRadius = Mathf.Min(huntArenaRadius, fightRadius);
            orbitRadius = arenaRadius - 0.5f;
            huntTravel = false;

            // asleep. The first time it is found where the departure begins: parked beside its airstrip
            Vector3 at = rest;
            float face = Random.Range(0f, 360f);
            var a = CrocodileAirstrip.Find();
            if (!huntMet && a != null && a.park != null && Flat(a.park.position - rest).magnitude < 45f)
            {
                at = a.park.position;
                face = YawOf(Flat(a.park.forward));
            }
            transform.position = Blast.Floor(at);
            yaw = face;
            vel = Vector3.zero;
            yawRate = 0f;
            bank = 2.5f; pitch = 6f; pitchOffset = 6f; lift = -0.3f;
            propSpin = propTarget = 0f;
            engineRev = 0f;
            engineLevel = 0f;
            if (engineAudio) engineAudio.Stop();
            foreach (var s in engineSmoke)
            {
                if (!s) continue;
                if (phaseTwo) s.Play(true); else s.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // a wounded engine still smokes
            }
            closePressure = 0f;
            Pose(6f, 2.5f, -0.3f, 7f, 2f);
            ApplyAttitude(1f, false);
            SetBodyColliders(true);
            State = Mode.Roaming;
            currentMove = "Rest";
            brain = StartCoroutine(Roam());
        }

        public void HuntEngage(bool fresh)
        {
            StopAllCoroutines();
            brain = null;
            ClearProjectiles();
            EndIntroDressing();
            if (fresh)
            {
                health = maxHealth;
                poise = maxPoise;
                phaseTwo = false;
            }
            huntBegun = true;
            huntMet = true;
            huntTravel = false;
            ApplyHuntScale();
            forcedMove = null;
            closePressure = spinCd = hopCd = belchCd = 0f;
            gameObject.SetActive(true);
            engineLevel = 1f;
            if (engineAudio) { engineAudio.volume = 0f; engineAudio.Play(); }
            foreach (var s in engineSmoke) if (s && !phaseTwo) s.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            SetBodyColliders(true);
            State = Mode.Grounded;
            currentMove = "-";
            brain = StartCoroutine(HuntBout());
        }

        IEnumerator HuntBout()
        {
            yield return HuntAlert();
            yield return Takeoff();
            yield return Brain(false);
        }

        // ================================================================== asleep
        IEnumerator Roam()
        {
            const float breath = 2.1f;
            float bt = Random.value * breath, wake = 0f;
            int snores = Mathf.FloorToInt(bt / breath) + 1;
            bool growled = false;
            while (true)
            {
                float dt = Time.deltaTime;
                bt += dt;
                float b = Mathf.Sin(bt / breath * Mathf.PI * 2f);
                // someone close: it stirs, lifts its head off the mud and turns its snout after them, eyes half open
                PlayerController near = null;
                float nd = 24f;
                foreach (var pc in PlayerController.All)
                {
                    if (pc == null || pc.IsDead) continue;
                    float d = Flat(pc.transform.position - transform.position).magnitude;
                    if (d < nd) { nd = d; near = pc; }
                }
                wake = Mathf.MoveTowards(wake, near != null ? 1f : 0f, dt * (near != null ? 0.7f : 0.25f));
                float sleep = 1f - wake;
                if (near != null && wake > 0.4f) YawToward(near.transform.position, 9f * wake, dt);
                if (wake > 0.7f && !growled)
                {
                    growled = true;
                    AudioManager.Play(Sfx.CrocRoar, transform.position + transform.forward * 4f, 0.3f, 0.55f);
                    jawAngle += 8f;
                }
                if (wake < 0.2f) growled = false;
                Pose(Mathf.Lerp(6f - 0.8f * b, -1.5f - 0.6f * b, wake), 2.5f * sleep, Mathf.Lerp(-0.3f + 0.05f * b, -0.05f, wake),
                     7f + 6f * Mathf.Max(0f, b) * sleep + 3f * wake, 2f);
                if (bt / breath > snores + 0.05f)
                {
                    snores++;
                    if (sleep > 0.5f) RoamSnore(); else Snort();
                }
                GroundStep(dt);
                yield return null;
            }
        }

        /// <summary>A snore you hear from the clearing's edge, not across the map (the cinematic's clip, fading with distance).</summary>
        void RoamSnore()
        {
            var cam = Camera.main;
            float d = cam != null ? Vector3.Distance(cam.transform.position, transform.position) : 99f;
            float k = Mathf.Clamp01(1f - (d - 8f) / 26f);
            if (k > 0.02f && introSnoreClip != null)
                AudioManager.PlayClip2D(introSnoreClip, introSnoreVolume * 0.85f * k * k, introSnorePitch * Random.Range(0.95f, 1.05f));
            FXManager.Spawn(FXType.DustSmall, Snout, Quaternion.LookRotation(transform.forward + Vector3.down * 0.4f), 0.3f);
        }

        /// <summary>Found: a snort, the head comes up, it swings round on you and roars, and the props crank and catch.</summary>
        IEnumerator HuntAlert()
        {
            currentMove = "Alert";
            Snort();
            propTarget = 0f;
            bool roared = false;
            yield return Hold(1.8f, (k, dt) =>
            {
                if (PlayerAlive) YawToward(PlayerPos, 80f, dt);
                if (!roared && k > 0.35f)
                {
                    roared = true;
                    AudioManager.Play(Sfx.CrocRoar, transform.position + transform.forward * 4f, 1f, Random.Range(0.95f, 1.05f));
                    engineRev = 1f;
                    propTarget = 1500f;
                    CameraDirector.Instance?.Shake(0.3f, Vector3.down);
                    FXManager.Spawn(FXType.Dust, transform.position + transform.forward * 3f, Quaternion.identity, 1.6f);
                }
                float e = Ease.OutCubic(Mathf.Clamp01(k * 2.2f));
                Pose(Mathf.Lerp(6f, roared ? -10f : -4f, e), 0f, Mathf.Lerp(-0.3f, 0.2f, e), roared ? 42f : 12f, 6f);
            });
            Pose(0f, 0f, 0f, 0f, 3f);
            currentMove = "-";
        }

        // ================================================================== breaking off
        IEnumerator HuntRetreat()
        {
            var dir = HuntDirector.Instance;
            if (dir == null || dir.map == null) yield break;
            var path = dir.PlanFlight(transform.position, out int dest);
            var reg = dir.map.Get(dest);
            if (path.Count == 0 || reg == null) yield break;
            huntMet = true;
            currentMove = "Retreat";
            if (!Airborne) yield return Takeoff();
            Roar(0.9f);
            CameraDirector.Instance?.Shake(0.3f, Vector3.up);
            huntTravel = true;
            currentMove = "Flight";

            // up over the canopy and away, straight for the new region
            Vector3 goal = reg.rest;
            float floor0 = arenaCenter.y;
            float high = Mathf.Max(floor0, goal.y) + huntTravelHeight;
            float t = 0f;
            while (t < 45f)
            {
                float dt = Time.deltaTime;
                t += dt;
                Vector3 to = Flat(goal - transform.position);
                // over the new clearing: join its fight orbit, coming down to the cruise height over its floor
                if (to.magnitude < orbitRadius + 9f) break;
                bool climbing = transform.position.y < high - 4f && Flat(transform.position - arenaCenter).magnitude < 30f;
                Steer(to, high, climbing ? cruiseSpeed * 1.1f : huntTravelSpeed, dt, 0.9f);
                // its ground follows it (a blow that kills it on the way drops it where it is)
                arenaCenter = new Vector3(transform.position.x, floor0, transform.position.z);
                yield return null;
            }
            arenaCenter = goal;
            arenaRadius = Mathf.Min(huntArenaRadius, reg.fightRadius);
            orbitRadius = arenaRadius - 0.5f;
            // the descent: a circling glide down onto the new clearing's orbit
            t = 0f;
            while (t < 12f && transform.position.y > Alt(cruiseAltitude) + 1.2f)
            {
                float dt = Time.deltaTime;
                t += dt;
                Steer(OrbitDir(), Alt(cruiseAltitude), cruiseSpeed * 1.15f, dt, 1.1f);
                yield return null;
            }
            yield return Orbit(1.2f);

            // touchdown (the same run-in as its charge, without the charge) and a roll out onto the mud
            PlanHuntLanding(out Vector3 S, out Vector3 H, out Vector3 A, awayFrom: true);
            t = 0f;
            while (t < 9f && Flat(A - transform.position).magnitude > 6f)
            {
                float dt = Time.deltaTime;
                t += dt;
                Steer(A - transform.position, A.y, cruiseSpeed, dt, 1.2f);
                yield return null;
            }
            State = Mode.Landing;
            propTarget = 1500f;
            yield return FlyPath(S, H, 9f, 0.8f);
            State = Mode.Charging;
            transform.position = S;
            vel = H * 9f;
            yaw = YawOf(H);
            Touchdown(0.9f);
            yield return Roll(0f, 2.6f, false, 7f);
            huntTravel = false;
            propTarget = 300f;
            // it settles, the engine coughs and dies
            yield return Hold(1.4f, (k, dt) => Pose(6f * k, 2.5f * k, -0.3f * k, 7f, 2f));
            propTarget = 0f;
            dir.Arrived(dest);
            if (engineAudio) engineAudio.Stop();
            engineLevel = 0f;
            State = Mode.Roaming;
            currentMove = "Rest";
            SetBodyColliders(true);
            brain = StartCoroutine(Roam());
        }

        // ================================================================== landings over a hunt clearing
        /// <summary>
        /// A touchdown point, the heading it rolls along and the point it glides in from. In the garrison the run-in comes
        /// from well outside the field; a hunt clearing is ringed by banks and trees, so of 16 bearings it takes the one
        /// nearest the ideal (across the clearing from you, or for a landing anywhere) whose glide path is open sky.
        /// </summary>
        void PlanHuntLanding(out Vector3 S, out Vector3 H, out Vector3 A, bool awayFrom = false)
        {
            Vector3 c = arenaCenter;
            Vector3 pRel = Flat(PlayerPos - c);
            float ideal = !awayFrom && pRel.magnitude > 2.5f ? Mathf.Atan2(pRel.z, pRel.x) + Mathf.PI : Random.Range(0f, Mathf.PI * 2f);
            float best = float.MaxValue;
            S = Blast.Floor(c);
            H = Heading;
            A = S - H * 10f + Vector3.up * 6f;
            for (int k = 0; k < 16; k++)
            {
                float off = (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 22.5f;
                float ang = ideal + off * Mathf.Deg2Rad;
                Vector3 s = Blast.Floor(c + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * (arenaRadius * 0.5f));
                Vector3 h = awayFrom ? Flat(c - s) : Flat(Aim - s);
                if (h.sqrMagnitude < 1f) h = Flat(c - s);
                h = h.sqrMagnitude > 1e-3f ? h.normalized : Vector3.forward;
                Vector3 a = s - h * 10f + Vector3.up * 6f;
                float score = Mathf.Abs(off);
                if (SkyBlocked(a - h * 8f + Vector3.up * 2f, a)) score += 500f;
                if (SkyBlocked(a, s + Vector3.up * 1.6f)) score += 1000f;
                if (Blast.Ground(a).y > a.y - 3f) score += 1000f;
                if (score < best) { best = score; S = s; H = h; A = a; }
            }
        }
    }
}
