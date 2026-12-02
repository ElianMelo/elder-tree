using System.Collections;
using System.Collections.Generic;
using ElderTree.Audio;
using ElderTree.CameraSystem;
using ElderTree.FX;
using ElderTree.World;
using UnityEngine;

namespace ElderTree.Enemies
{
    /// <summary>
    /// The Fairy on a hunt map (World/HuntDirector). Between bouts she waits in a region, drifting in slow circles over
    /// her resting place and turning to watch anyone who comes near. Found, she startles, blooms and fights from where
    /// she is (no descent from the sky). Past each of the director's health thresholds she breaks off: a cry, a rise
    /// with her arms flung wide, then a fast flight out through the tunnels to another region, where she settles and
    /// waits again. She can be struck all the while; her wounds carry over.
    /// </summary>
    public partial class FairyBoss : IHuntBoss
    {
        [Header("Hunt")]
        public float huntFlightSpeed = 11f;
        public float huntRoamRadius = 2.4f;

        bool huntTravel, huntBegun;

        public bool HuntRoaming => State == Mode.Roaming;
        public bool HuntTravelling => huntTravel;

        /// <summary>A hunt threshold is crossed: break off and fly (not while knocked down or already going).</summary>
        bool HuntFleeDue
        {
            get
            {
                var d = HuntDirector.Instance;
                return d != null && State != Mode.Staggered && State != Mode.Dead && !huntTravel && d.FleeDue(health / Mathf.Max(1f, maxHealth));
            }
        }

        public void HuntRoam(Vector3 rest, float fightRadius)
        {
            StopAllCoroutines();
            moveRoutine = null;
            ClearProjectiles();
            gameObject.SetActive(true);
            if (model) model.localScale = modelRestScale;
            HideIntroMoon();
            StopDance(0.05f);
            if (!huntBegun)
            {
                huntBegun = true;
                health = maxHealth;
                poise = maxPoise;
                phaseTwo = false;
            }
            arenaCenter = rest;
            arenaRadius = fightRadius;
            huntTravel = false;
            groundY = Blast.Floor(rest).y;
            ResetPose();
            hover = hoverHeight + 0.8f;
            vel = Vector3.zero;
            yaw = Random.Range(0f, 360f);
            Place(rest + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * huntRoamRadius);
            prevPos = transform.position;
            State = Mode.Roaming;
            currentMove = "Rest";
            StartCoroutine(Roam());
        }

        public void HuntEngage(bool fresh)
        {
            StopAllCoroutines();
            moveRoutine = null;
            if (fresh)
            {
                health = maxHealth;
                poise = maxPoise;
                phaseTwo = false;
            }
            huntBegun = true;
            forcedMove = null;
            swoopCd = 6f; spiralCd = 4f; moonCd = 3f; fleeCd = 1.5f; closeTimer = 0f;
            gameObject.SetActive(true);
            huntTravel = false;
            groundY = Blast.Floor(transform.position).y;
            State = Mode.Hovering;
            currentMove = "-";
            StartCoroutine(HuntBout());
        }

        IEnumerator HuntBout()
        {
            yield return HuntAlert();
            yield return Brain(false);
        }

        // ================================================================== waiting
        IEnumerator Roam()
        {
            float a = Random.Range(0f, 360f), t = Random.value * 10f, twirlAt = Random.Range(5f, 9f);
            float spin = 0f;
            while (true)
            {
                float dt = Time.deltaTime;
                t += dt;
                a += dt * 11f;
                Vector3 target = arenaCenter + Quaternion.Euler(0, a, 0) * Vector3.forward * huntRoamRadius;
                Locomote(Flat(target - transform.position) * 0.7f, dt, 0.35f);
                bool watching = PlayerAlive && Vector3.Distance(PlayerPos, transform.position) < 30f;
                RestPose(3f);
                // a lazy drift with her arms low and open, the wings slow, now and then a turn on the spot
                Arms(-62f, 38f, 22f, -58f, 44f, 26f);
                Wings(4f, 16f, 4.2f, 2f);
                tHover = hover = Mathf.Lerp(hover, hoverHeight + 0.9f + Mathf.Sin(t * 0.55f) * 0.35f, Ease.Damp(2f, dt));
                tLean = 2f;
                tHeadTrack = watching ? 1f : 0.2f;
                if (t > twirlAt && spin <= 0f) { spin = 360f; Chime(0.25f, 1.6f); }
                if (spin > 0f)
                {
                    float step = Mathf.Min(spin, 300f * dt);
                    spin -= step;
                    yaw += step;
                    Arms(20f, 80f, 12f, 20f, 80f, 12f);
                    Wings(16f, 28f, 8f, -6f);
                    if (spin <= 0f) twirlAt = t + Random.Range(6f, 11f);
                }
                else if (watching) FacePlayer(dt, 0.25f);
                else Face(vel.sqrMagnitude > 0.01f ? vel : Heading, 40f, dt);
                yield return null;
            }
        }

        /// <summary>Found: she startles round to face you and blooms, arms and wings wide.</summary>
        IEnumerator HuntAlert()
        {
            currentMove = "Alert";
            interruptible = false;
            Chime(0.8f, 1.2f);
            AudioManager.Play(Sfx.OrbCharge, transform.position + Vector3.up * 2f, 0.6f, 1.4f);
            Dust(3f);
            yield return Hold(1.1f, (k, dt) =>
            {
                Brake(dt, 2f);
                FacePlayer(dt, 2.5f);
                float e = Ease.OutCubic(Mathf.Clamp01(k * 1.8f));
                Arms(-10f * e - 70f * (1f - e), 85f, 15f, -10f * e - 70f * (1f - e), 85f, 15f);
                Wings(15f * e, 34f, 10f, -8f * e);
                tLean = -8f * e;
                tHeadPitch = -10f * e;
                tHover = hoverHeight;
                glowBoost = Mathf.Sin(k * Mathf.PI) * 2f;
            });
            glowBoost = 0f;
            Dust(1f);
            currentMove = "-";
        }

        // ================================================================== breaking off
        IEnumerator HuntRetreat()
        {
            var dir = HuntDirector.Instance;
            if (dir == null) yield break;
            List<Vector3> path = dir.PlanFlight(transform.position, out int dest);
            if (path.Count == 0) yield break;
            State = Mode.Fleeing;
            currentMove = "Retreat";
            interruptible = false;
            foreach (var m in held) if (m) m.Cancel();
            held.Clear();
            Gather(0, false); Gather(1, false);

            // a cry: she rises, arms flung wide, and her light flares
            Chime(1f, 0.95f);
            AudioManager.Play(Sfx.OrbCharge, transform.position + Vector3.up * 2f, 0.9f, 1.05f);
            float h0 = hover;
            yield return Hold(1.0f, (k, dt) =>
            {
                Brake(dt, 2f);
                FacePlayer(dt);
                hover = Mathf.Lerp(h0, hoverHeight + 3f, Ease.InOutCubic(k));
                Arms(15f, 100f, 6f, 15f, 100f, 6f);
                Wings(28f, 42f, 13f, -12f);
                tLean = -14f; tHeadPitch = -22f;
                glowBoost = k * 2.5f;
            });
            WingBeat(1f);
            AudioManager.Play(Sfx.WhooshHeavy, transform.position + Vector3.up * 1.5f, 0.8f, 1.25f);
            FXManager.Spawn(FXType.SlamRing, Blast.Ground(transform.position) + Vector3.up * 0.05f, Quaternion.identity, 2.2f);
            CameraDirector.Instance?.Shake(0.2f, Vector3.up);
            glowBoost = 0.6f;

            // the flight: along the director's line, through the tunnels, fast, leaning into it
            huntTravel = true;
            currentMove = "Flight";
            Dust(6f);
            Vector3 p = transform.position;
            float speed = 2f, beat = 0f;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 goal = path[i];
                bool last = i == path.Count - 1;
                while ((goal - p).magnitude > (last ? 0.15f : 0.9f))
                {
                    float dt = Time.deltaTime;
                    float want = last ? Mathf.Clamp((goal - p).magnitude * 1.6f, 1.2f, huntFlightSpeed) : huntFlightSpeed;
                    speed = Mathf.MoveTowards(speed, want, 16f * dt);
                    Vector3 step = Vector3.ClampMagnitude(goal - p, speed * dt);
                    p += step;
                    Vector3 travel = Flat(step);
                    if (travel.sqrMagnitude > 1e-6f) Face(travel, 420f, dt);
                    vel = step / Mathf.Max(dt, 1e-4f);
                    // keep her ground and hover honest, so a blow that fells her mid-flight drops her where she is
                    arenaCenter = p;
                    float floor = Blast.Floor(p).y;
                    if (p.y < floor + 0.4f) p.y = floor + 0.4f;
                    groundY = floor;
                    hover = p.y - floor;
                    transform.position = p;
                    tLean = last ? 6f : 26f; tBank = 0f;
                    Arms(-40f, 160f, 14f, -40f, 160f, 14f);
                    tHip[0] = tHip[1] = -20f; tKnee[0] = 30f; tKnee[1] = 18f;
                    Wings(12f, 44f, 14f, 0f);
                    sharp = 7f;
                    if ((beat -= dt) <= 0f) { beat = 0.3f; WingBeat(0.4f); }
                    yield return null;
                }
            }
            huntTravel = false;
            glowBoost = 0f;
            Dust(1.5f);
            var reg = dir.map != null ? dir.map.Get(dest) : null;
            if (reg != null) { arenaCenter = reg.rest; arenaRadius = reg.fightRadius; }
            groundY = Blast.Floor(transform.position).y;
            hover = transform.position.y - groundY;
            State = Mode.Roaming;
            currentMove = "Rest";
            dir.Arrived(dest);
            StartCoroutine(Roam());
        }
    }
}
