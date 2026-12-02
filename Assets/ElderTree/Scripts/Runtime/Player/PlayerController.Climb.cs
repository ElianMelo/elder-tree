using ElderTree.Audio;
using ElderTree.CameraSystem;
using ElderTree.FX;
using ElderTree.World;
using UnityEngine;

namespace ElderTree.Player
{
    /// <summary>
    /// Getting up things (the hunt maps are built for it):
    ///  * vine walls (<see cref="Climbable"/>): push into one and you take hold; the stick climbs up, down and across, Jump
    ///    kicks off backward, Dodge lets go; at the top you pull yourself over. The pack has no climbing clips, so the
    ///    body holds the falling pose (frozen) while <see cref="ClimbRig"/> reaches hands and feet up the wall in turn;
    ///  * ledges: in the air, drift into a wall whose top is within reach (about chest to a hand above the head) and you
    ///    catch it and mantle over. A jump at a waist-high wall does the same;
    ///  * bounce caps (<see cref="BounceCap"/>): stand on one and it throws you up.
    /// </summary>
    public partial class PlayerController
    {
        [Header("Climb")]
        public float climbUpSpeed = 3.1f;
        public float climbDownSpeed = 4.0f;
        public float climbSideSpeed = 2.6f;
        [Tooltip("Sprint (Dodge held) on the vines: speed multiplier; drains stamina like running.")]
        public float climbSprintMul = 1.6f;
        [Tooltip("Distance kept between the feet line and the wall face.")]
        public float climbStandOff = 0.42f;
        [Tooltip("A ledge this high above the feet (min, max) can be caught from the air.")]
        public Vector2 ledgeReach = new Vector2(0.45f, 2.05f);
        public float mantleTime = 0.62f;

        Climbable climbing;
        float climbCooldown, climbPhase, climbMoveAmt;
        Vector3 mantleFrom, mantleTo;
        bool climbAnimFrozen;

        /// <summary>For ClimbRig: on a wall (or pulling over its top), the face and how far the hands/feet cycle has gone.</summary>
        public bool ClimbIKActive => !IsRemote && (State == PlayerState.Climb || (State == PlayerState.Mantle && climbing != null));
        public Climbable ClimbFace => climbing;
        public float ClimbPhase => climbPhase;
        /// <summary>0..1 through the pull-over at the top (0 while climbing).</summary>
        public float MantleProgress => State == PlayerState.Mantle ? Mathf.Clamp01(stateTime / mantleTime) : 0f;
        /// <summary>How hard the climber is moving (0 still, 1 full speed): the limbs reach further when moving.</summary>
        public float ClimbEffort => climbMoveAmt;

        // ------------------------------------------------------------------ entering
        /// <summary>From standing or the air: pushing into a vine wall takes hold of it.</summary>
        bool TryStartClimb()
        {
            if (climbCooldown > 0f || !input.GameplayEnabled || moveInputMag < 0.4f) return false;
            var c = Climbable.Find(transform.position, moveInputWorld);
            if (c == null) return false;
            climbing = c;
            ClimbRig.Ensure(animator, this);
            SetState(PlayerState.Climb);
            IsSprinting = false;
            motor.SetPlanarVelocityImmediate(Vector3.zero);
            motor.SetVerticalVelocity(0f);
            FaceInstant(-c.Normal);
            animator.CrossFadeInFixedTime("Fall", 0.15f);
            climbAnimFrozen = false;
            climbPhase = 0f;
            AudioManager.Play(Sfx.VineRustle, transform.position + Vector3.up, 0.5f, 1.1f);
            FXManager.Spawn(FXType.LeafFlutter, transform.position + Vector3.up * 1.2f + c.Normal * 0.1f, Quaternion.identity, 0.6f);
            return true;
        }

        void ClimbTicks(float dt)
        {
            climbCooldown -= dt;
            // standing on a spring cap: it throws you
            if (motor.Grounded && (State == PlayerState.Locomotion || State == PlayerState.Landing || (State == PlayerState.Air && stateTime > 0.05f)))
            {
                var cap = BounceCap.TryAt(transform.position);
                if (cap != null) Bounce(cap);
            }
        }

        void Bounce(BounceCap cap)
        {
            cap.Fire();
            motor.Jump(cap.height);
            motor.SetPlanarVelocityImmediate(motor.PlanarVelocity * 0.4f + cap.launch);
            EnterAir(true);
            squash = 0.16f;
            CameraDirector.Instance?.Shake(0.15f, Vector3.up);
        }

        // ------------------------------------------------------------------ on the wall
        void UpdateClimb(float dt)
        {
            var c = climbing;
            if (c == null || !c.isActiveAndEnabled) { LetGo(Vector3.zero); return; }
            // freeze the falling pose once it has blended in: the rig does the reaching
            if (!climbAnimFrozen && stateTime > 0.18f) { animator.speed = 0f; climbAnimFrozen = true; }

            Vector2 stick = input.GameplayEnabled ? input.Move : Vector2.zero;
            if (stick.magnitude < 0.2f) stick = Vector2.zero;
            Vector3 l = c.Local(transform.position);

            // off the wall: a kick backward, or just letting go
            if (input.GameplayEnabled && input.HasBufferedJump && stateTime > 0.2f)
            {
                input.ConsumeJump();
                if (stick.y < -0.5f) { LetGo(c.Normal * 1.2f); return; }
                FaceInstant(c.Normal);
                LetGo(c.Normal * 3.6f, hop: 0.7f);
                return;
            }
            if (input.GameplayEnabled && input.HasBufferedDodge) { input.ConsumeDodge(); LetGo(c.Normal * 1.2f); return; }

            // sprinting up the vines: Dodge held, like on the ground (it costs stamina)
            bool wantsSprint = input.GameplayEnabled && input.SprintHeld && stick != Vector2.zero;
            if (stats.Stamina <= 0f) sprintBlocked = true;
            if (sprintBlocked && (stats.Stamina > 25f || !input.SprintHeld)) sprintBlocked = false;
            IsSprinting = wantsSprint && !sprintBlocked;
            if (IsSprinting) stats.DrainStamina(sprintStaminaPerSec, dt);
            float mul = IsSprinting ? climbSprintMul : 1f;
            float up = (stick.y > 0f ? stick.y * climbUpSpeed : stick.y * climbDownSpeed) * mul;
            // Right is the face's own right (seen from the front); you hang facing into it, so stick-right is its left
            float side = -stick.x * climbSideSpeed * mul;
            // the edges of the vines
            float half = c.width * 0.5f - 0.3f;
            if ((l.x >= half && side > 0f) || (l.x <= -half && side < 0f)) side = 0f;

            // at the top: pull over onto whatever is up there
            if (l.y > c.height - 1.15f && stick.y > 0.3f)
            {
                if (TryMantleTop(c)) return;
                up = 0f;
            }
            Vector3 move = Vector3.up * up + c.Right * side;
            // keep the stand-off from the face
            move += c.Normal * (climbStandOff - l.z) * 8f;
            var flags = motor.Controller.Move(move * dt);
            // reached the floor climbing down: step off
            if (up < 0f && (flags & CollisionFlags.Below) != 0) { ReturnToLocomotion(0.2f); return; }
            FaceTowards(transform.position - c.Normal, 720f, dt);

            float moved = new Vector2(up, side).magnitude;
            climbMoveAmt = Mathf.MoveTowards(climbMoveAmt, Mathf.Clamp01(moved / climbUpSpeed), dt * 5f);
            float before = climbPhase;
            climbPhase += moved * dt * 0.85f;     // longer strokes at the faster climb (a flail otherwise)
            if (Mathf.Floor(before * 2f) != Mathf.Floor(climbPhase * 2f))
                AudioManager.Play(Sfx.VineRustle, transform.position + Vector3.up * 1.6f, 0.22f, Random.Range(1.0f, 1.25f));
        }

        void LetGo(Vector3 push, float hop = 0f)
        {
            climbing = null;
            climbCooldown = 0.45f;
            animator.speed = 1f;
            if (hop > 0f) motor.Jump(hop);
            else motor.SetVerticalVelocity(0f);
            motor.SetPlanarVelocityImmediate(push);
            EnterAir(hop > 0f);
        }

        // ------------------------------------------------------------------ pulling over
        bool TryMantleTop(Climbable c)
        {
            Vector3 probe = transform.position - c.Normal * 0.75f + Vector3.up * 3.2f;
            if (!Physics.Raycast(probe, Vector3.down, out var hit, 3.2f, motor.groundMask, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < 0.6f) return false;
            float h = hit.point.y - transform.position.y;
            if (h < 0.3f || h > 2.4f) return false;
            if (!HeadroomAt(hit.point)) return false;
            StartMantle(hit.point);
            return true;
        }

        /// <summary>In the air, drifting into a wall: catch its top if it is within reach.</summary>
        bool TryLedgeGrab()
        {
            if (climbCooldown > 0f || !input.GameplayEnabled || motor.VerticalVelocity > 3.5f) return false;
            Vector3 fwd = transform.forward;
            if (moveInputMag < 0.3f || Vector3.Dot(moveInputWorld.normalized, fwd) < 0.5f) return false;
            float r = motor.Controller.radius;
            Vector3 chest = transform.position + Vector3.up * 1.15f;
            if (!Physics.SphereCast(chest - fwd * 0.1f, 0.18f, fwd, out var wall, r + 0.55f, motor.groundMask, QueryTriggerInteraction.Ignore))
                return false;
            if (Mathf.Abs(wall.normal.y) > 0.55f) return false;
            Vector3 inward = -new Vector3(wall.normal.x, 0f, wall.normal.z).normalized;
            Vector3 probe = new Vector3(wall.point.x, transform.position.y + ledgeReach.y + 0.4f, wall.point.z) + inward * 0.4f;
            if (!Physics.Raycast(probe, Vector3.down, out var top, ledgeReach.y + 0.4f - ledgeReach.x + 0.1f, motor.groundMask, QueryTriggerInteraction.Ignore))
                return false;
            if (top.normal.y < 0.7f) return false;
            float h = top.point.y - transform.position.y;
            if (h < ledgeReach.x || h > ledgeReach.y) return false;
            if (!HeadroomAt(top.point + inward * 0.1f)) return false;
            FaceInstant(inward);
            climbing = null;
            StartMantle(top.point + inward * 0.1f);
            return true;
        }

        bool HeadroomAt(Vector3 p)
        {
            float r = motor.Controller.radius;
            return !Physics.CheckCapsule(p + Vector3.up * (r + 0.12f), p + Vector3.up * (motor.Controller.height - r), r * 0.92f,
                motor.groundMask, QueryTriggerInteraction.Ignore);
        }

        void StartMantle(Vector3 to)
        {
            mantleFrom = transform.position;
            mantleTo = to + Vector3.up * 0.02f;
            SetState(PlayerState.Mantle);
            IsSprinting = false;
            animator.speed = 1f;
            animator.CrossFadeInFixedTime("JumpStart", 0.1f);
            motor.Controller.enabled = false;
            AudioManager.Play(Sfx.Jump, transform.position, 0.6f, 0.9f);
            AudioManager.Play(Sfx.VineRustle, to, 0.35f, 0.9f);
        }

        void UpdateMantle(float dt)
        {
            float k = Mathf.Clamp01(stateTime / mantleTime);
            // up first, then over: the hips come up the wall, then the body rolls forward onto the top
            float rise = Ease.OutCubic(Mathf.Clamp01(k / 0.6f));
            float over = Ease.InOutCubic(Mathf.Clamp01((k - 0.35f) / 0.65f));
            Vector3 p = Vector3.Lerp(mantleFrom, mantleTo, over);
            p.y = Mathf.Lerp(mantleFrom.y, mantleTo.y + 0.08f, rise);
            if (k > 0.9f) p.y = Mathf.Lerp(p.y, mantleTo.y, (k - 0.9f) / 0.1f);
            transform.position = p;
            if (k > 0.55f && stateTime - dt < mantleTime * 0.55f) animator.CrossFadeInFixedTime("Land", 0.12f, 0, 0.1f);
            if (k >= 1f)
            {
                motor.Teleport(mantleTo, transform.rotation);
                climbing = null;
                climbCooldown = 0.3f;
                FXManager.Spawn(FXType.DustSmall, mantleTo, Quaternion.identity, 0.8f);
                AudioManager.Play(Sfx.Footstep, mantleTo, 0.5f);
                ReturnToLocomotion(0.2f);
            }
        }

        /// <summary>Leaving the wall some other way (a hit, death, a cinematic): put the animator and the body back.</summary>
        void ClimbStateExit(PlayerState from, PlayerState to)
        {
            if (from != PlayerState.Climb && from != PlayerState.Mantle) return;
            if (to == PlayerState.Climb || to == PlayerState.Mantle) return;
            animator.speed = 1f;
            if (!motor.Controller.enabled) motor.Controller.enabled = true;
            if (to != PlayerState.Air) climbing = null;
        }
    }
}
