using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Layout = UayBalam.NeonMarimba.Scenarios.Pakal.PakalLayout;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>Scenario_Pakal's World (PRD GM-30, GM-19, GM-15, 5.2, 5.7; Phase 15): the kit's modules, the gray box replaced, the lid's
    /// zones, the mask's pitch classes, the lords' channels, the lights and the bake.</summary>
    public class PakalWorldTests
    {
        const string ScenePath = "Assets/Scenes/Scenario_Pakal.unity";
        const string TablePath = "Assets/Config/ReactiveMaterialTable.asset";

        static Transform OpenWorld(out Scene scene)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform world = root.transform.Find(SetupPhase15.WorldRoot);
                if (world != null) return world;
            }

            return null;
        }

        static Material Material(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>(SelvaMaterials.MaterialPath(PakalWorldBuilder.Area, name));

        [Test]
        public void KitModules_MeetTheMeshContract()
        {
            foreach (string kit in PakalWorldBuilder.Kits)
            {
                var sidecar = JsonUtility.FromJson<ArtMeshBaker.KitSidecar>(System.IO.File.ReadAllText(ArtMeshBaker.SidecarPath("Pakal", kit)));
                foreach (ArtMeshBaker.KitSidecarModule module in sidecar.modules)
                {
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Pakal", module.mesh));
                    CollectionAssert.IsEmpty(ArtMeshBaker.CheckContract(mesh, module.budget, module.isStatic), module.mesh);
                }
            }
        }

        [Test]
        public void World_ReplacesTheGrayBox()
        {
            Transform world = OpenWorld(out Scene scene);
            try
            {
                Assert.IsNotNull(world, "Scenario_Pakal has its World");
                foreach (string group in new[]
                         {
                             "Vault", "Glyphs", "Dais", "Sarcophagus", "Lid", "Lords", "Beams", "Stair", "Scaffold", "Console", "Mask", "Relics",
                             "Incensarios", "Door", "Head", "Lighting",
                         })
                    Assert.IsNotNull(world.Find(group), group);
                Assert.IsNull(world.parent.Find("Generated"), "the gray box is gone");
                foreach (Renderer renderer in world.GetComponentsInChildren<Renderer>(true))
                    foreach (Material material in renderer.sharedMaterials)
                        StringAssert.DoesNotStartWith("PH_", material.name, renderer.name);
                Assert.IsNotNull(world.GetComponent<LightPoolsView>(), "the light pools");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Lid_FourZones_OnSafeChannels_JadeFiguresRoseFrame()
        {
            // GM-30, GM-15: the lid is a large area, so its four zones read flash-limited channels: the figures (the maw, Pakal,
            // the World Tree) on low, lowmid and mid in jade, the frame and ground on presence in rose.
            Material lid = Material("AR_PakalLid");
            Assert.IsTrue(lid.IsKeywordEnabled("_NM_ZONES"));
            Assert.IsTrue(lid.GetTexture("_EmissionMap").name.EndsWith("_Zones"));
            int[] safe = { ChannelState.BandLow, ChannelState.BandLowMid, ChannelState.BandMid, ChannelState.BandPresence };
            string[] suffixes = { string.Empty, "2", "3", "4" };
            ColorUtility.TryParseHtmlString(Layout.Palette.Jade, out Color jade);
            for (int zone = 0; zone < 4; zone++) Assert.AreEqual(safe[zone], lid.GetFloat("_SafeChannel" + suffixes[zone]), $"zone {zone}");
            Color figure = lid.GetColor("_EmissionColor");
            Assert.AreEqual(jade.r, figure.r, 0.02f);
            Assert.AreEqual(jade.g, figure.g, 0.02f);
            Color frame = lid.GetColor("_EmissionColor4");
            Assert.Greater(frame.r, frame.g * 3f, "the frame glows rose");
            foreach (string name in new[] { "AR_PakalBand", "AR_PakalPanels" })
            {
                Material zones = Material(name);
                Assert.IsTrue(zones.IsKeywordEnabled("_NM_ZONES"), name);
                for (int zone = 0; zone < 4; zone++) Assert.GreaterOrEqual(zones.GetFloat("_SafeChannel" + suffixes[zone]), 0f, $"{name} zone {zone}");
            }
        }

        [Test]
        public void Mask_TwelvePitchClasses_CLeftToBRight()
        {
            // GM-19: the mask's tiles stand in pitch-class columns, C on the viewer's left to B on the right.
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Pakal", "PakalMask_Tiles"));
            Assert.IsTrue(mesh.isReadable);
            Vector3[] vertices = mesh.vertices;
            var channels = new List<Vector2>();
            mesh.GetUVs(1, channels);
            var sums = new float[12];
            var counts = new int[12];
            for (int i = 0; i < vertices.Length; i++)
            {
                int pc = Mathf.RoundToInt(channels[i].x) - ChannelState.PitchClassStart;
                Assert.That(pc, Is.InRange(0, 11));
                sums[pc] += vertices[i].x;
                counts[pc]++;
            }

            for (int pc = 0; pc < 12; pc++) Assert.Greater(counts[pc], 0, $"pitch class {pc} has tiles");
            for (int pc = 1; pc < 12; pc++) Assert.Greater(sums[pc] / counts[pc], sums[pc - 1] / counts[pc - 1], $"pitch class {pc} right of {pc - 1}");
            Material tiles = Material("AR_PakalMaskTiles");
            Assert.AreEqual(1f, tiles.GetFloat("_VertexChannel"));
            Assert.AreEqual(4f, tiles.GetFloat("_ColorSource"), "PitchLean: jade leaning to the note's colour");
        }

        [Test]
        public void Lords_EachOnItsChannel_InItsColour()
        {
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            int[] channels =
            {
                ChannelState.BandLow, ChannelState.BandLowMid, ChannelState.BandMid, ChannelState.BandPresence, ChannelState.BandBrilliance,
                ChannelState.BandClick, ChannelState.Rms, ChannelState.Onset, ChannelState.Harmony,
            };
            string[] suffixes = { string.Empty, "2", "3" };
            for (int k = 0; k < Layout.LordCount; k++)
            {
                Assert.IsTrue(table.TryGet($"AR_PakalLord{k + 1}", out ReactiveMaterialTable.Entry row));
                Assert.AreEqual(channels[k], row.Channel, $"G{k + 1}");
                ColorUtility.TryParseHtmlString(Layout.LordColors[k], out Color colour);
                Assert.AreEqual(colour.linear.r, row.EmissionColor.r, 0.01f, $"G{k + 1}");
                Material material = Material($"AR_PakalLords{"ABC"[k / 3]}");
                Assert.AreEqual(channels[k], material.GetFloat("_Channel" + suffixes[k % 3]), $"G{k + 1}'s slot");
            }
        }

        [Test]
        public void LargeAreas_SafeChannels_LightPoolsSafe()
        {
            // GM-15: every crypt material's large-area slot reads its safe channel; the light pools (large areas) read safe ones.
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            string[] suffixes = { string.Empty, "2", "3", "4" };
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { SelvaMaterials.FolderOf(PakalWorldBuilder.Area) }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material.shader.name != "NeonMarimba/NM_Lit") continue;
                string[] rows = SelvaMaterials.RowsOf(material);
                for (int slot = 0; slot < rows.Length; slot++)
                {
                    Assert.IsTrue(table.TryGet(rows[slot], out ReactiveMaterialTable.Entry row), $"{material.name}: '{rows[slot]}'");
                    if (row.LargeArea) Assert.AreEqual(row.SafeChannel, material.GetFloat("_SafeChannel" + suffixes[slot]), $"{material.name} {slot}");
                }
            }

            var config = AssetDatabase.LoadAssetAtPath<PakalConfig>(SetupPhase14.PakalConfigPath);
            Assert.LessOrEqual(config.Pools.Length, LightPools.Capacity);
            foreach (LightPool pool in config.Pools) Assert.That(pool.SafeChannel, Is.InRange(0, ChannelState.SafeCount - 1), pool.Name);
        }

        [Test]
        public void Lights_TwelveBaked_NoRealtime()
        {
            Transform world = OpenWorld(out Scene scene);
            try
            {
                Light[] lights = world.GetComponentsInChildren<Light>(true);
                Assert.AreEqual(12, lights.Length);
                foreach (Light light in lights) Assert.AreEqual(LightmapBakeType.Baked, light.lightmapBakeType, light.name);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Lightmaps_BakedFromTheCurrentWorld()
        {
            Scene previous = SceneManager.GetActiveScene();
            OpenWorld(out Scene scene);
            try
            {
                SceneManager.SetActiveScene(scene);
                Assert.IsFalse(PakalLighting.IsStale(scene),
                    "Scenario_Pakal's lightmaps are stale: run Tools/NeonMarimba/Setup/Bake Pakal Lighting");
            }
            finally
            {
                if (previous.IsValid()) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
