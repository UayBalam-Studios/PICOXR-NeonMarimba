using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.Config
{
    /// <summary>The instrument-space axis a kit module stretches along (None = rigid).</summary>
    public enum KitAxis
    {
        None,
        X,
        Y,
        Z,
    }

    /// <summary>
    /// The marimba kit (GM-11b, PRD 5.7): the baked Blender modules and how each one stretches, read from the kit's JSON
    /// sidecars by SetupMarimbaKit. InstrumentMeshBuilder assembles them per size; the module meshes are readable.
    /// </summary>
    [CreateAssetMenu(menuName = "NeonMarimba/Config/Marimba Kit", fileName = "MarimbaKit")]
    public sealed class MarimbaKit : ScriptableObject
    {
        [Serializable]
        public sealed class Module
        {
            public string Name;
            public Mesh Mesh;

            [Tooltip("Stretch axis in instrument space; the module runs from 0 toward Sign × Axis.")]
            public KitAxis Axis;
            public int Sign = 1;

            [Tooltip("Authored length along the axis (m).")]
            public float Length;

            [Tooltip("Rigid zones at the start and the end (m); the core between them maps linearly.")]
            public float Start;
            public float End;

            [Tooltip("Meters per u on its texture set: u shifts with the stretch (0 = the texture stretches).")]
            public float Tile;

            [Tooltip("Bars: authored width and the rigid zone at each side (m).")]
            public float Width;
            public float Side;
        }

        public Module[] Modules = Array.Empty<Module>();

        /// <summary>The module named <paramref name="name"/>, or null.</summary>
        public Module Find(string name)
        {
            foreach (Module module in Modules)
            {
                if (module.Name == name) return module;
            }

            return null;
        }
    }
}
