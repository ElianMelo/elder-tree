using ElderTree.Combat;
using UnityEngine;

namespace ElderTree.Player
{
    /// <summary>
    /// PvP: makes another player's tree something your weapons can strike. Added by the network layer to each remote
    /// tree when the session is a PvP match. It gives the tree a hurtbox (so swings, arrows, blasts and spells find it
    /// the same way they find a boss) and a lock-on target. A blow that lands is scaled for PvP and sent to the tree's
    /// owner through <see cref="PlayerController.TakeHit"/>, where their own i-frames and guard judge it.
    /// <para>Teammates, fallen trees, and everyone outside the fighting part of a round can't be struck or locked on to:
    /// <see cref="IsAlive"/> reads false for them.</para>
    /// </summary>
    public class PvpTarget : MonoBehaviour, IDamageable
    {
        PlayerController pc;

        public bool IsAlive => pc != null && !pc.IsDead && Pvp.DamageOpen && Pvp.IsEnemy(pc);
        public Transform Root => transform;
        public PlayerController Player => pc;

        void Awake() => pc = GetComponent<PlayerController>();

        public bool ReceiveHit(in DamageInfo info)
        {
            if (!IsAlive) return false;
            var hit = info;
            float max = pc.stats != null ? pc.stats.maxHealth * Pvp.MaxHitFraction : float.MaxValue;
            hit.damage = Mathf.Round(Mathf.Min(info.damage * Pvp.DamageScale, max));
            hit.poiseDamage = info.poiseDamage * Pvp.DamageScale;
            return pc.TakeHit(hit);
        }

        /// <summary>Make a remote tree strikable: hurtbox (a trigger capsule sized like its body), target, lock point.</summary>
        public static PvpTarget Attach(PlayerController remote, string displayName)
        {
            if (remote == null) return null;
            var existing = remote.GetComponent<PvpTarget>();
            if (existing != null) return existing;
            var target = remote.gameObject.AddComponent<PvpTarget>();

            float radius = 0.5f, height = 2.2f;
            Vector3 center = new Vector3(0f, 1.1f, 0f);
            var cc = remote.GetComponent<CharacterController>();
            if (cc != null) { radius = cc.radius; height = cc.height; center = cc.center; }

            var hb = new GameObject("PvP Hurtbox");
            hb.layer = Explosions.HurtboxLayer;
            hb.transform.SetParent(remote.transform, false);
            var cap = hb.AddComponent<CapsuleCollider>();
            cap.isTrigger = true;
            cap.direction = 1;
            cap.radius = radius + 0.08f;
            cap.height = Mathf.Max(height, cap.radius * 2f);
            cap.center = center;
            hb.AddComponent<Hurtbox>();

            var lp = new GameObject("PvP Lock Point").transform;
            lp.SetParent(remote.transform, false);
            lp.localPosition = new Vector3(0f, Mathf.Max(1.2f, center.y + height * 0.2f), 0f);
            var t = remote.gameObject.AddComponent<Targetable>();
            t.lockPoint = lp;
            t.lockRadius = 0.45f;
            t.displayName = string.IsNullOrEmpty(displayName) ? "Tree" : displayName;
            return target;
        }
    }
}
