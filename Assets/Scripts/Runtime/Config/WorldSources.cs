using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>
    /// A world's config that gives its fog and key light (GM-18): SelvaConfig, PakalConfig and KioscoConfig. WorldLook reads
    /// any config through this, so a new world needs no branch there.
    /// </summary>
    public interface IWorldLookSource
    {
        WorldLook Look { get; }
    }

    /// <summary>
    /// A world's config that carries light pools (5.5, NM_Lit's _NM_POOLS): PakalConfig and KioscoConfig. LightPoolsView
    /// and the bake's globals (EditorGlobals.PushIdle) read the pools through this.
    /// </summary>
    public interface ILightPoolSource
    {
        LightPool[] Pools { get; }

        /// <summary>Where the world's root stands in the scene: its pools are in the world's own frame (Kiosco's World is
        /// offset so the player stands off the kiosk's centre, the Kiosco realism feature).</summary>
        Vector3 PoolOrigin { get; }
    }
}
