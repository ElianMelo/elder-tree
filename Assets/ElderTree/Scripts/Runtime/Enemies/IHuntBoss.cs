using UnityEngine;

namespace ElderTree.Enemies
{
    /// <summary>
    /// A boss that can be hunted across a region map (World/HuntDirector): it waits somewhere, is found, fights, and at
    /// health thresholds flies off to another region to be chased. Health carries over between bouts.
    /// </summary>
    public interface IHuntBoss
    {
        /// <summary>Wait in a region (out of the fight): placed at <paramref name="rest"/>, idling, but can be struck.</summary>
        void HuntRoam(Vector3 rest, float fightRadius);
        /// <summary>Start (or pick back up) fighting where it is. <paramref name="fresh"/>: the very first bout (full reset).</summary>
        void HuntEngage(bool fresh);
        /// <summary>Waiting somewhere, out of the fight.</summary>
        bool HuntRoaming { get; }
        /// <summary>Flying between regions.</summary>
        bool HuntTravelling { get; }
    }
}
