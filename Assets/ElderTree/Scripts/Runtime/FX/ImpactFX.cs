using ElderTree.Audio;
using ElderTree.Combat;
using UnityEngine;

namespace ElderTree.FX
{
    /// <summary>What a body is made of, for its impact effect and sound.</summary>
    public enum ImpactSurface { Generic, Flesh, Fae, Scale, Bark }

    /// <summary>
    /// The point-of-impact layer of hit feedback (Docs/HIT_FEEDBACK.md). One call per landed blow spawns a layered,
    /// directional effect in the struck body's own material:
    /// <list type="bullet">
    /// <item>a core flash (a few frames of light right at the contact, the eye's anchor),</item>
    /// <item>a primary spray that keeps going the way the blow travelled (the exit spray: it tells you where the
    ///   shot came from and how hard it was),</item>
    /// <item>a smaller back-splash off the surface normal (toward the shooter),</item>
    /// <item>material debris with gravity (blood droplets, fae sparks, scale chips, splinters),</item>
    /// <item>a lingering element that keeps the spot readable after the flash (blood mist, glitter, falling leaves),</item>
    /// <item>and a material sound layered over the weapon's own hit sound.</item>
    /// </list>
    /// Size scales with the blow: light, heavy, full-draw / charged, and criticals.
    /// </summary>
    public static class ImpactFX
    {
        /// <summary>0.8 (light) .. ~2 (charged critical): how big this blow should look.</summary>
        public static float Strength(in DamageInfo info)
        {
            float s = info.weight switch { ImpactWeight.Light => 0.85f, ImpactWeight.Heavy => 1.15f, _ => 1.35f };
            if (info.charged) s *= 1.15f;
            if (info.critical) s *= 1.35f;
            if (info.explosive) s *= 0.8f;          // the blast has its own fireball; the body only answers it
            return Mathf.Clamp(s, 0.6f, 2.2f);
        }

        /// <summary>Spawn the impact on <paramref name="surface"/> at <see cref="DamageInfo.point"/>.</summary>
        /// <param name="bodyScale">How large the struck body is (the Druid is huge: its splinters are bigger).</param>
        public static void Play(ImpactSurface surface, in DamageInfo info, float bodyScale = 1f)
        {
            Vector3 p = info.point;
            Vector3 travel = info.Travel;
            Vector3 n = info.Normal;
            // a spray that keeps the blow's direction but lifts a little (gravity pulls it down in flight)
            Vector3 exit = (travel + Vector3.up * 0.25f).normalized;
            Vector3 back = (n * 0.8f - travel * 0.4f + Vector3.up * 0.35f).normalized;
            Vector3 glance = Vector3.Reflect(travel, n);
            glance = (glance + n * 0.35f + Vector3.up * 0.2f).normalized;
            float s = Strength(info) * bodyScale;
            Quaternion Look(Vector3 d) => Quaternion.LookRotation(d.sqrMagnitude > 1e-4f ? d : Vector3.up);

            switch (surface)
            {
                case ImpactSurface.Flesh:
                    FXManager.Spawn(FXType.ImpactFlash, p, Quaternion.identity, 0.55f * s);
                    FXManager.Spawn(FXType.BloodSpray, p, Look(exit), s);
                    FXManager.Spawn(FXType.BloodSplash, p, Look(back), 0.8f * s);
                    FXManager.Spawn(FXType.BloodMist, p, Look(back), s);
                    AudioManager.Play(Sfx.ImpactFlesh, p, Mathf.Clamp01(0.65f + 0.2f * s), Random.Range(0.94f, 1.04f) / Mathf.Sqrt(s));
                    break;

                case ImpactSurface.Fae:
                    // light, not meat: the shot shatters a shell of moonlight, sparks glance off, glitter drifts up
                    FXManager.Spawn(FXType.FaeBurst, p, Look(glance), s);
                    FXManager.Spawn(FXType.FaeGlitter, p, Quaternion.identity, s);
                    AudioManager.Play(Sfx.ImpactCrystal, p, Mathf.Clamp01(0.55f + 0.2f * s), Random.Range(1f, 1.12f) / Mathf.Sqrt(s));
                    break;

                case ImpactSurface.Scale:
                    // hard hide: a white-hot tick of sparks, scales chipped off along the glance, a puff of grit
                    FXManager.Spawn(FXType.ImpactFlash, p, Quaternion.identity, 0.45f * s);
                    FXManager.Spawn(FXType.ScaleChips, p, Look(glance), s);
                    FXManager.Spawn(FXType.HitSpark, p, Look(glance), 0.55f * s);
                    FXManager.Spawn(FXType.DustSmall, p, Look(n), 0.5f * s);
                    AudioManager.Play(Sfx.ImpactScale, p, Mathf.Clamp01(0.6f + 0.2f * s), Random.Range(0.92f, 1.05f) / Mathf.Sqrt(s));
                    break;

                case ImpactSurface.Bark:
                    // living wood: splinters punch out along the blow, leaves are shaken loose and flutter down
                    FXManager.Spawn(FXType.ImpactFlash, p, Quaternion.identity, 0.4f * s);
                    FXManager.Spawn(FXType.Splinters, p, Look(exit * 0.75f + back * 0.25f), s);
                    FXManager.Spawn(FXType.WoodChips, p, Look(back), 0.9f * s);
                    FXManager.Spawn(FXType.LeafFlutter, p + Vector3.up * 0.3f * bodyScale, Quaternion.identity, s);
                    AudioManager.Play(Sfx.ImpactLeaves, p, Mathf.Clamp01(0.5f + 0.2f * s), Random.Range(0.92f, 1.08f));
                    break;

                default:
                    FXManager.Spawn(FXType.HitSpark, p, Look(back), s);
                    break;
            }
        }
    }
}
