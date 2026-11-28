using ElderTree.Audio;
using ElderTree.CameraSystem;
using ElderTree.Combat;
using ElderTree.Equipment;
using ElderTree.FX;
using UnityEngine;

namespace ElderTree.Player
{
    /// <summary>
    /// The shooter's side of ranged hit feedback (Docs/HIT_FEEDBACK.md). A melee blow lands under the player's nose;
    /// a shot lands 10-40 m away, where its 3D impact sound has faded and its sparks are a few pixels. So the hit is
    /// confirmed again at the shooter, scaled by weapon and by how far away it landed:
    /// <list type="bullet">
    /// <item>warmup: a tension buzz while drawing; the weapon's element (<see cref="CurrentElement"/>) gathers into the
    ///   tip as it charges and blooms in a soft ring when it is ready (full draw, bolt seated, cannon primed, chakram
    ///   in hand);</item>
    /// <item>release: a puff of air, the element's bloom at the bow rest or muzzle, the shot infused with the element
    ///   (it bursts in it where it lands), and <see cref="RangedFired"/> for the crosshair kick;</item>
    /// <item>confirm: a 2D hit tick (louder the further away it landed), a rumble pulse, a micro hit-stop by weapon,
    ///   a camera nudge along the shot that fades with distance, and on a critical a second ringing tick and a beat
    ///   of slow motion.</item>
    /// </list>
    /// The struck boss draws the impact itself in its own material (<see cref="ImpactFX"/>) and flinches
    /// (<see cref="Enemies.HitReaction"/>).
    /// </summary>
    public partial class PlayerController
    {
        /// <summary>Raised when a ranged weapon fires (strength ~0.5 light .. 1.5 cannon): the HUD kicks the crosshair.</summary>
        public event System.Action<float> RangedFired;
        /// <summary>Raised when one of this player's shots lands (info, metres from the camera).</summary>
        public event System.Action<DamageInfo, float> RangedHitConfirmed;

        float lastRangedCritAt = -9f;

        void HookRangedFeel(bool on)
        {
            if (on)
            {
                ArrowProjectile.HitTarget += OnArrowLanded;
                CannonShell.HitTarget += OnShellLanded;
                Chakram.HitTarget += OnChakramLanded;
                DruidOrb.HitTarget += OnOrbLanded;
                VineSeeker.HitTarget += OnSeekerLanded;
                FullDrawReached += OnRangedReady;
                ArrowFired += OnArrowFiredInfuse;
            }
            else
            {
                ArrowProjectile.HitTarget -= OnArrowLanded;
                CannonShell.HitTarget -= OnShellLanded;
                Chakram.HitTarget -= OnChakramLanded;
                DruidOrb.HitTarget -= OnOrbLanded;
                VineSeeker.HitTarget -= OnSeekerLanded;
                FullDrawReached -= OnRangedReady;
                ArrowFired -= OnArrowFiredInfuse;
                if (aura != null) Destroy(aura.gameObject);
            }
        }

        bool Mine(in DamageInfo info) => info.source == gameObject && !IsRemote;

        // per weapon: hit-stop (s), camera nudge, rumble. Spells and orbs keep their own stop and shake.
        void OnArrowLanded(ArrowProjectile a, IDamageable t, DamageInfo info)
        {
            if (!Mine(info)) return;
            bool bolt = UsingCrossbow;
            float hs = bolt ? 0.055f : a != null && a.FullDraw ? 0.045f : 0.022f;
            ConfirmRangedHit(info, hs, bolt ? 0.16f : a != null && a.FullDraw ? 0.12f : 0.06f, bolt ? 1.1f : a != null && a.FullDraw ? 1f : 0.6f);
        }
        void OnShellLanded(CannonShell s, IDamageable t, DamageInfo info) { if (Mine(info)) ConfirmRangedHit(info, 0.06f, 0f, 1.3f); }
        void OnChakramLanded(Chakram c, IDamageable t, DamageInfo info)
        {
            if (!Mine(info)) return;
            // the crescent passes through: its element bursts where it cut
            var set = ImpactKit.Element(RangedElement.Fae);
            if (set != null && set.hasBurst) FXManager.Spawn(set.burst, info.point, Quaternion.LookRotation(info.Normal), 0.9f);
            ConfirmRangedHit(info, 0.035f, 0f, 0.7f);
        }
        void OnOrbLanded(DruidOrb o, IDamageable t, DamageInfo info) { if (Mine(info)) ConfirmRangedHit(info, 0f, 0f, 1.2f); }
        void OnSeekerLanded(VineSeeker v, IDamageable t, DamageInfo info) { if (Mine(info)) ConfirmRangedHit(info, 0f, 0f, v != null && v.Power > 0.6f ? 1f : 0.6f); }

        void ConfirmRangedHit(in DamageInfo info, float hitStop, float shake, float weight)
        {
            float dist = cam != null ? Vector3.Distance(cam.transform.position, info.point) : 10f;
            float far = Mathf.InverseLerp(5f, 32f, dist);
            bool crit = info.critical;

            // 2D confirm: the 3D impact is quiet at range, this tick is not
            AudioManager.Play2D(Sfx.HitConfirm, Mathf.Lerp(0.3f, 0.75f, far) * Mathf.Lerp(0.8f, 1.1f, Mathf.Clamp01(weight - 0.5f)),
                Random.Range(0.97f, 1.03f) * (weight > 1.05f ? 0.9f : 1.05f));
            if (crit) AudioManager.Play2D(Sfx.HitConfirmCrit, 0.55f, Random.Range(0.98f, 1.04f));

            if (hitStop > 0f) TimeDirector.HitStop(crit ? Mathf.Max(hitStop * 1.6f, 0.07f) : hitStop);
            if (crit && Time.unscaledTime - lastRangedCritAt > 0.8f)
            {
                lastRangedCritAt = Time.unscaledTime;
                TimeDirector.SlowMo(0.28f, 0.45f);
            }
            if (shake > 0f) CameraDirector.Instance?.Shake(shake * Mathf.Lerp(1f, 0.4f, far) * (crit ? 1.5f : 1f), info.Travel);
            float r = Mathf.Clamp01(weight) * (crit ? 1.4f : 1f);
            input.Rumble(0.08f + 0.25f * r, 0.25f + 0.35f * r, 0.06f + 0.04f * r);
            RangedHitConfirmed?.Invoke(info, dist);
        }

        // ------------------------------------------------------------------ warmup and release
        /// <summary>Where the loaded shot sits: arrowhead, muzzle, or the chakram in hand.</summary>
        Vector3 RangedTipWorld()
        {
            if (chakramMode && CurrentRig != null && CurrentRig.chakram != null) return CurrentRig.chakram.position;
            if (cannonMode && cannonRig != null) return cannonRig.MuzzleWorld;
            if (bowRig != null && arrowPrefab != null)
            {
                Vector3 nock = bowRig.NockWorld, rest = bowRig.ArrowRestWorld;
                Vector3 d = rest - nock;
                return d.sqrMagnitude > 1e-4f ? nock + d.normalized * arrowPrefab.length : rest;
            }
            return transform.position + Vector3.up * 1.4f + transform.forward * 0.6f;
        }

        // ------------------------------------------------------------------ the element (Docs/HIT_FEEDBACK.md)
        /// <summary>The element of the raised ranged weapon: water (Shark crossbow), nature (Druid), fae pink (Fairy
        /// chakram), fire (Crocodile cannon), wood (the Elder Tree's own bow).</summary>
        public RangedElement CurrentElement => CurrentForm == null ? RangedElement.Wood : CurrentForm.rangedKind switch
        {
            RangedKind.Crossbow => RangedElement.Water,
            RangedKind.Cannon => RangedElement.Fire,
            RangedKind.Orb => RangedElement.Nature,
            RangedKind.Chakram => RangedElement.Fae,
            _ => RangedElement.Wood,
        };
        ElementSet CurrentElementSet => ImpactKit.Element(CurrentElement);

        /// <summary>Ready to loose: the element blooms softly around the head of the shot.</summary>
        void OnRangedReady()
        {
            if (IsRemote || State != PlayerState.Aim) return;
            var set = CurrentElementSet;
            if (set == null) return;
            FXManager.Spawn(set.ready, RangedTipWorld(), ReadyFacing(), cannonMode ? 1.25f : 1f);
            auraPulse = 1f;
        }

        /// <summary>The ring faces the camera so it reads as a circle around the tip.</summary>
        Quaternion ReadyFacing() => cam != null ? Quaternion.LookRotation(-cam.transform.forward) : Quaternion.LookRotation(-transform.forward);

        /// <summary>Called by every ranged weapon as it fires.</summary>
        void RangedReleaseFeel(Vector3 at, Vector3 dir, float strength, bool puff)
        {
            if (puff) FXManager.Spawn(FXType.ReleasePuff, at, Quaternion.LookRotation(dir.sqrMagnitude > 1e-4f ? dir : transform.forward), 0.6f + 0.5f * strength);
            var set = CurrentElementSet;
            if (set != null) FXManager.Spawn(set.ready, at, ReadyFacing(), 0.45f + 0.3f * strength);
            auraLevel = 0f;                                   // the gathered charge went with the shot
            RangedFired?.Invoke(strength);
        }

        /// <summary>The shot flies infused with the element and bursts in it where it stops.</summary>
        void InfuseShot(Transform shot, bool burstOnStop = true, float scale = 1f)
        {
            var set = CurrentElementSet;
            if (set == null || shot == null) return;
            var t = InfusionTrail.Attach(shot, set, scale);
            if (t != null && !burstOnStop) t.hasBurst = false;
        }

        void OnArrowFiredInfuse(ArrowProjectile a) { if (a != null) InfuseShot(a.transform); }

        // ------------------------------------------------------------------ charge aura
        // As in the reference: while the shot charges, motes of its element gather into the tip and a core of it
        // grows there; the more charged, the denser and brighter. Nothing white, nothing that pops: it swells.
        ParticleSystem aura;
        RangedElement auraElement;
        ParticleSystem[] auraParts;
        float[] auraRate, auraSize;
        float auraLevel, auraPulse;

        float ChargeTarget()
        {
            if (State == PlayerState.Cast) return castHeavy ? 0.35f + 0.65f * CastCharge01 : 0.3f;
            if (State != PlayerState.Aim) return 0f;
            if (chakramMode) return ChakramOut || chakramThrowing ? 0f : BowPhaseProgress;
            if (cannonMode || orbMode) return BowPhaseProgress >= 1f ? BowDraw : 0f;
            return CurrentBowPhase == BowPhase.Draw ? BowDraw : 0f;
        }

        Vector3 AuraPosition()
        {
            if (State == PlayerState.Cast) return SpellFocus;
            if (orbMode) return heldOrb != null ? heldOrb.transform.position : HandsMid();
            return RangedTipWorld();
        }

        void UpdateChargeAura(float dt)
        {
            if (dt <= 0f) return;
            bool active = !IsDead && (State == PlayerState.Aim || State == PlayerState.Cast);
            var set = active ? CurrentElementSet : null;
            if (set != null && set.charge != null && (aura == null || auraElement != set.element))
            {
                if (aura != null) Destroy(aura.gameObject);
                aura = Instantiate(set.charge);
                aura.gameObject.name = "ChargeAura_" + set.element;
                auraElement = set.element;
                auraParts = aura.GetComponentsInChildren<ParticleSystem>(true);
                auraRate = new float[auraParts.Length];
                auraSize = new float[auraParts.Length];
                for (int i = 0; i < auraParts.Length; i++)
                {
                    auraRate[i] = auraParts[i].emission.rateOverTimeMultiplier;
                    auraSize[i] = auraParts[i].main.startSizeMultiplier;
                }
                auraLevel = 0f;
            }
            if (aura == null) return;

            float target = set != null ? Mathf.Clamp01(ChargeTarget()) : 0f;
            auraLevel = Mathf.MoveTowards(auraLevel, target, dt * (target > auraLevel ? 2.5f : 6f));
            auraPulse = Mathf.MoveTowards(auraPulse, 0f, dt * 2.5f);
            bool on = set != null && auraLevel > 0.02f;
            if (on) aura.transform.SetPositionAndRotation(AuraPosition(), ReadyFacing());
            float k = Ease.OutCubic(auraLevel);
            for (int i = 0; i < auraParts.Length; i++)
            {
                var em = auraParts[i].emission;
                em.rateOverTimeMultiplier = on ? auraRate[i] * Mathf.Lerp(0.15f, 1f, k) * (1f + auraPulse) : 0f;
                var m = auraParts[i].main;
                m.startSizeMultiplier = auraSize[i] * Mathf.Lerp(0.45f, 1.15f, k) * (1f + auraPulse * 0.4f);
            }
            if (on && !aura.isPlaying) aura.Play(true);
            else if (!on && aura.isEmitting) aura.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        /// <summary>The string under tension: a faint buzz that rises with the draw and trembles at the anchor.</summary>
        void DrawTensionRumble(float dt)
        {
            if (BowDraw <= 0.02f) return;
            if (FullDraw) input.Rumble(0.02f, 0.06f + 0.03f * Mathf.Sin(Time.time * 23f), dt * 1.5f);
            else input.Rumble(0f, 0.03f + 0.09f * BowDraw, dt * 1.5f);
        }
    }
}
