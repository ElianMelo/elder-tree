using System;
using ElderTree.Audio;
using UnityEngine;

namespace ElderTree.FX
{
    /// <summary>
    /// The hit-feedback kit: the impact-material particle prefabs (blood, fae sparks, scales, splinters and leaves),
    /// the ranged warmup / release glints, and the impact and hit-confirm sound cues. It lives in Resources so every
    /// scene picks it up at load (<see cref="FXManager"/> and <see cref="AudioManager"/> merge it with what the scene
    /// was built with) without rebuilding the stages. Built by "Elder Tree/4b. Build Impact FX".
    /// </summary>
    public class ImpactKit : ScriptableObject
    {
        public const string ResourceName = "ImpactKit";

        public FXManager.Entry[] effects = Array.Empty<FXManager.Entry>();
        public AudioManager.Cue[] cues = Array.Empty<AudioManager.Cue>();
        public ElementSet[] elements = Array.Empty<ElementSet>();

        /// <summary>The effects of one ranged element (null when the kit has none).</summary>
        public static ElementSet Element(RangedElement e)
        {
            var kit = Instance;
            if (kit == null || kit.elements == null) return null;
            foreach (var s in kit.elements) if (s != null && s.element == e) return s;
            return null;
        }

        static ImpactKit cached;
        static bool looked;

        public static ImpactKit Instance
        {
            get
            {
                if (cached == null && !looked)
                {
                    looked = true;
                    cached = Resources.Load<ImpactKit>(ResourceName);
                }
                return cached;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cached = null; looked = false; }
    }
}
