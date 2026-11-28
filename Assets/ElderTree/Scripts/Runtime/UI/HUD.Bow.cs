using ElderTree.CameraSystem;
using ElderTree.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElderTree.UI
{
    /// <summary>
    /// Bow HUD: a centre crosshair whose four ticks close in as the string comes back (gold and a
    /// pulse at full draw, warm tint over a target), a hit marker when an arrow lands, and the bow
    /// slot (left hand) with its mana cost per shot in the equipment cross. The cannon reuses the
    /// crosshair: the ticks close as it reloads and turn gold when a shell is ready.
    /// </summary>
    public partial class HUD
    {
        public Texture2D bowIcon;

        VisualElement crosshair, chDot, chHit;
        readonly VisualElement[] chTicks = new VisualElement[4];
        VisualElement bowSlot, clubSlot;
        Label ammoLabel;
        float fullDrawPulse, hitFlash, shotKick;
        bool hitWasFull, hitWasCrit;
        float hitSize = 1f;

        static readonly Vector2[] TickDirs = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };

        void BuildCrosshair()
        {
            crosshair = El("crosshair", root);
            for (int i = 0; i < 4; i++)
            {
                chTicks[i] = El(i % 2 == 0 ? "crosshair__tick crosshair__tick--v" : "crosshair__tick crosshair__tick--h", crosshair);
            }
            chDot = El("crosshair__dot", crosshair);
            chHit = El("crosshair__hit", crosshair);
            for (int i = 0; i < 4; i++)
            {
                var arm = El("crosshair__hit-arm", chHit);
                arm.style.rotate = new Rotate(45f + 90f * i);
            }
            crosshair.style.opacity = 0f;
            chHit.style.opacity = 0f;

            if (player != null)
            {
                player.FullDrawReached += () => fullDrawPulse = 1f;
                player.RangedFired += s => shotKick = Mathf.Max(shotKick, Mathf.Clamp(s, 0.3f, 1.6f));
                player.RangedHitConfirmed += OnRangedConfirmed;
            }
            CannonShell.HitTarget += OnShellHit;
            ArrowProjectile.HitTarget += OnArrowHit;
            VineSeeker.HitTarget += OnSpellHit;
            DruidOrb.HitTarget += OnOrbHit;
            VineRing.HitTarget += OnRingHit;
            Chakram.HitTarget += OnChakramHit;
        }

        void OnDisable()
        {
            ArrowProjectile.HitTarget -= OnArrowHit;
            VineSeeker.HitTarget -= OnSpellHit;
            DruidOrb.HitTarget -= OnOrbHit;
            VineRing.HitTarget -= OnRingHit;
            Chakram.HitTarget -= OnChakramHit;
            CannonShell.HitTarget -= OnShellHit;
            if (player != null) player.RangedHitConfirmed -= OnRangedConfirmed;
        }

        void OnShellHit(CannonShell s, IDamageable target, DamageInfo info) { hitFlash = 1f; ResetHitMark(info); hitWasFull = true; }

        /// <summary>The player's own shot landed (any weapon, including ones without a marker handler of their own).</summary>
        void OnRangedConfirmed(DamageInfo info, float dist) { hitFlash = 1f; ResetHitMark(info); }

        void OnChakramHit(Chakram c, IDamageable target, DamageInfo info) { hitFlash = 1f; ResetHitMark(info); hitWasFull = false; }

        void OnRingHit(VineRing r, IDamageable target, DamageInfo info) { hitFlash = 1f; ResetHitMark(info); hitWasFull = true; }

        void OnSpellHit(VineSeeker v, IDamageable target, DamageInfo info) { hitFlash = 1f; ResetHitMark(info); hitWasFull = v != null && v.Power > 0.6f; }
        void OnOrbHit(DruidOrb o, IDamageable target, DamageInfo info) { hitFlash = 1f; ResetHitMark(info); hitWasFull = true; }

        /// <summary>Marker size and colour from the blow: a critical gets the big red one, heavier hits a bigger one.</summary>
        void ResetHitMark(in DamageInfo info)
        {
            hitWasCrit = info.critical;
            hitSize = info.critical ? 1.6f : info.weight != ImpactWeight.Light || info.charged ? 1.2f : 1f;
        }

        void OnArrowHit(ArrowProjectile a, IDamageable target, DamageInfo info)
        {
            hitFlash = 1f;
            ResetHitMark(info);
            hitWasFull = a != null && a.FullDraw;
        }

        void BuildBowSlot(VisualElement cross)
        {
            bowSlot = cross.Q(className: "equip__slot--left");
            clubSlot = cross.Q(className: "equip__slot--right");
            if (bowSlot == null) return;
            if (bowIcon) { var img = El("equip__icon", bowSlot); img.style.backgroundImage = bowIcon; }
            ammoLabel = Lbl("", "equip__ammo", cross);
        }

        void TickBow(float dt)
        {
            if (crosshair == null) return;
            var cd = CameraDirector.Instance;
            float aim = cd != null ? cd.AimWeight : 0f;
            bool raised = player != null && player.BowRaised;
            crosshair.style.opacity = raised ? aim : Mathf.Min(aim, crosshair.resolvedStyle.opacity);

            float draw = player != null ? player.BowDraw : 0f;
            bool full = player != null && player.FullDraw;
            bool onTarget = player != null && player.AimOnTarget;

            // spread: wide while nocking, tight at the anchor
            float spread = Mathf.Lerp(38f, 11f, Ease.OutCubic(draw));
            // the shot kicks the sign open and up, then it settles
            shotKick = Mathf.MoveTowards(shotKick, 0f, dt * 5f);
            float kick = Ease.OutCubic(Mathf.Clamp01(shotKick));
            spread += kick * 20f;
            crosshair.style.translate = new Translate(0f, -kick * 7f);
            if (player != null && player.CurrentBowPhase == Player.BowPhase.Renock) spread = 38f;
            fullDrawPulse = Mathf.MoveTowards(fullDrawPulse, 0f, dt * 4f);
            float pop = 1f + Ease.OutCubic(fullDrawPulse) * 0.35f;
            Color tick = full ? Palette.UIGoldBright : new Color(1f, 0.98f, 0.93f, Mathf.Lerp(0.7f, 1f, draw));
            for (int i = 0; i < 4; i++)
            {
                var d = TickDirs[i] * spread * pop;
                chTicks[i].style.translate = new Translate(d.x, -d.y);
                chTicks[i].style.backgroundColor = tick;
            }
            chDot.style.backgroundColor = onTarget ? Palette.Lantern : new Color(1f, 0.98f, 0.93f, 0.95f);
            float ds = onTarget ? 1.25f : 1f;
            chDot.style.scale = new Scale(new Vector3(ds, ds, 1f));

            hitFlash = Mathf.MoveTowards(hitFlash, 0f, dt * (hitWasCrit ? 2.4f : 3.2f));
            chHit.style.opacity = hitFlash;
            // pops in big and snaps to size, then drifts outward as it fades
            float hitPop = hitFlash > 0.85f ? Mathf.Lerp(1f, 1.35f, (hitFlash - 0.85f) / 0.15f) : 1f;
            float hs = hitSize * hitPop * (1f + (1f - hitFlash) * 0.5f);
            chHit.style.scale = new Scale(new Vector3(hs, hs, 1f));
            chHit.style.rotate = new Rotate(hitWasCrit ? (1f - hitFlash) * 25f : 0f);
            Color armColor = hitWasCrit ? new Color(1f, 0.32f, 0.22f) : hitWasFull ? Palette.Lantern : new Color(1f, 0.97f, 0.9f);
            foreach (var arm in chHit.Children())
                arm.style.backgroundColor = armColor;

            // the lock-on reticle steps back while the bow's own sign is up
            if (reticle != null) reticle.style.opacity = (1f - reticlePop * 0.7f) * (1f - aim * 0.85f);

            // equipment: the raised weapon's slot lights up, the name follows it
            if (bowSlot != null)
            {
                bowSlot.EnableInClassList("equip__slot--active", raised);
                clubSlot?.EnableInClassList("equip__slot--active", !raised);
                if (equipName is Label l) l.text = raised ? RangedName : MeleeName;
            }
        }
    }
}
