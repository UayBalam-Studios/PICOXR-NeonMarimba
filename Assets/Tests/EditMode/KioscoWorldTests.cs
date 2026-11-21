using System.Collections.Generic;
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
using Layout = UayBalam.NeonMarimba.Scenarios.Kiosco.KioscoLayout;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// Scenario_Kiosco's World (PRD GM-35, GM-19, GM-28, GM-15, 5.2, 5.7; the Kiosco feature, part 2): the kit's modules, the
    /// gray box replaced, the garland's pitch classes, the zones on safe channels, the lampposts' bands, the cut-outs, the
    /// lights and the bake.
    /// </summary>
    public class KioscoWorldTests
    {
        const string TablePath = "Assets/Config/ReactiveMaterialTable.asset";

        static Transform OpenWorld(out Scene scene)
        {
            scene = EditorSceneManager.OpenScene(SetupKiosco.KioscoScenePath, OpenSceneMode.Additive);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform world = root.transform.Find(SetupKiosco.WorldRoot);
                if (world != null) return world;
            }

            return null;
        }

        static Material Material(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>(SelvaMaterials.MaterialPath(KioscoWorldBuilder.Area, name));

        [Test]
        public void KitModules_MeetTheMeshContract()
        {
            foreach (string kit in KioscoWorldBuilder.Kits)
            {
                var sidecar = JsonUtility.FromJson<ArtMeshBaker.KitSidecar>(System.IO.File.ReadAllText(ArtMeshBaker.SidecarPath("Kiosco", kit)));
                Assert.IsNotEmpty(sidecar.modules, kit);
                foreach (ArtMeshBaker.KitSidecarModule module in sidecar.modules)
                {
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", module.mesh));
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
                Assert.IsNotNull(world, "Scenario_Kiosco has its World");
                foreach (string group in new[]
                         {
                             "Bandstand", "Roof", "Chandelier", "Garland", "Body", "Plaza", "Trees", "StreetLife", "Papel", "Cathedral", "Portales",
                             "Castillo", "Valley", "Sky", "Lighting",
                         })
                    Assert.IsNotNull(world.Find(group), group);
                Assert.IsNull(world.parent.Find("Generated"), "the gray box is gone");
                foreach (Renderer renderer in world.GetComponentsInChildren<Renderer>(true))
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        Assert.IsNotNull(material, renderer.name);
                        StringAssert.DoesNotStartWith("PH_", material.name, renderer.name);
                    }
                Assert.IsNotNull(world.GetComponent<LightPoolsView>(), "the light pools");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Garland_TwelvePitchClasses_CLeftToBRight()
        {
            // GM-19: the flowers hang C on the player's left to B on the right, each lit in its pitch class's colour (TEXCOORD3).
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", "KioscoGarland_Flowers"));
            Assert.IsTrue(mesh.isReadable);
            Vector3[] vertices = mesh.vertices;
            var channels = new List<Vector4>();
            mesh.GetUVs(3, channels);
            Assert.AreEqual(vertices.Length, channels.Count, "every vertex has its channel");
            var sums = new float[12];
            var counts = new int[12];
            for (int i = 0; i < vertices.Length; i++)
            {
                int pc = Mathf.RoundToInt(channels[i].x) - ChannelState.PitchClassStart;
                Assert.That(pc, Is.InRange(0, 11));
                sums[pc] += vertices[i].x;
                counts[pc]++;
            }

            for (int pc = 0; pc < 12; pc++) Assert.Greater(counts[pc], 0, $"pitch class {pc} has a flower");
            for (int pc = 1; pc < 12; pc++) Assert.Greater(sums[pc] / counts[pc], sums[pc - 1] / counts[pc - 1], $"pitch class {pc} right of {pc - 1}");
            Material garland = Material("AR_KioscoGarland");
            Assert.IsTrue(garland.IsKeywordEnabled("_NM_VCHANNEL"), "lit per vertex in its pitch class's colour, dimmed outside the scale");
        }

        [Test]
        public void Collars_EachLamppostOnItsSectorsBand()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Kiosco", "KioscoStreetLife_Collars"));
            Vector3[] vertices = mesh.vertices;
            var channels = new List<Vector4>();
            mesh.GetUVs(3, channels);
            var bands = new HashSet<int>();
            for (int i = 0; i < vertices.Length; i++)
            {
                int band = Mathf.RoundToInt(channels[i].x);
                Assert.AreEqual(KioscoWorldBuilder.SectorBand(vertices[i]), band);
                bands.Add(band);
            }

            Assert.AreEqual(ChannelState.BandCount, bands.Count, "the lampposts answer all six bands, sector by sector");
            Assert.AreEqual(ChannelState.BandLow, KioscoWorldBuilder.SectorBand(new Vector3(0f, 0f, 20f)), "low straight ahead");
            Assert.AreEqual(ChannelState.BandLowMid, KioscoWorldBuilder.SectorBand(new Vector3(20f, 0f, 5f)), "then clockwise");
        }

        [Test]
        public void LargeAreas_SafeChannels_ZonesOnTheirBands()
        {
            // GM-15: every plaza material's large-area slot reads its safe channel: the roof's underside and the cathedral's
            // four zones (low, lowmid, mid, presence), the dome, the curbs' neon; the light pools read safe channels.
            var table = AssetDatabase.LoadAssetAtPath<ReactiveMaterialTable>(TablePath);
            string[] suffixes = { string.Empty, "2", "3", "4" };
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { SelvaMaterials.FolderOf(KioscoWorldBuilder.Area) }))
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

            int[] bands = { ChannelState.BandLow, ChannelState.BandLowMid, ChannelState.BandMid, ChannelState.BandPresence };
            foreach (string name in new[] { "AR_KioscoRoof", "AR_KioscoCathedral" })
            {
                Material zones = Material(name);
                Assert.IsTrue(zones.IsKeywordEnabled("_NM_ZONES"), name);
                Assert.IsTrue(zones.GetTexture("_EmissionMap").name.EndsWith("_Zones"), name);
                for (int zone = 0; zone < 4; zone++) Assert.AreEqual(bands[zone], zones.GetFloat("_SafeChannel" + suffixes[zone]), $"{name} zone {zone}");
            }

            Assert.AreEqual(ChannelState.BandLow, Material("AR_KioscoNeon").GetFloat("_SafeChannel"), "the curbs' neon");
            var config = AssetDatabase.LoadAssetAtPath<KioscoConfig>(SetupKiosco.KioscoConfigPath);
            Assert.LessOrEqual(config.Pools.Length, LightPools.Capacity);
            foreach (LightPool pool in config.Pools) Assert.That(pool.SafeChannel, Is.InRange(0, ChannelState.SafeCount - 1), pool.Name);
        }

        [Test]
        public void CutOuts_AlphaClipped_ProbeLit_NoShadows()
        {
            foreach (string name in new[] { "AR_KioscoLattice", "AR_KioscoLace", "AR_KioscoPapel", "AR_KioscoFoliage" })
            {
                Material material = Material(name);
                Assert.IsTrue(material.IsKeywordEnabled("_NM_ALPHACLIP"), name);
                Assert.IsFalse(material.IsKeywordEnabled("_NM_LIGHTMAP"), name);
                StringAssert.EndsWith("_AlbedoA", material.GetTexture("_BaseMap").name, name);
            }

            Transform world = OpenWorld(out Scene scene);
            try
            {
                foreach ((string kit, string module, string group, _) in KioscoWorldBuilder.Probe)
                {
                    var renderer = world.Find($"{group}/{kit}_{module}").GetComponent<MeshRenderer>();
                    Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, renderer.shadowCastingMode, renderer.name);
                    Assert.AreEqual(ReceiveGI.LightProbes, renderer.receiveGI, renderer.name);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Castillo_WheelsFaceTheKiosk_OutsideTheStillRadius()
        {
            Transform world = OpenWorld(out Scene scene);
            try
            {
                for (int k = 0; k < Layout.CastilloWheels.Length; k++)
                {
                    Transform pivot = world.Find($"Castillo/Wheel{k + 1}Pivot");
                    Assert.IsNotNull(pivot, $"wheel {k + 1}");
                    Vector3 toKiosk = -new Vector3(pivot.position.x, 0f, pivot.position.z).normalized;
                    Assert.Greater(Vector3.Dot(pivot.rotation * Vector3.back, toKiosk), 0.99f, $"wheel {k + 1} faces the kiosk");
                    Assert.AreEqual(Layout.CastilloBase.y + Layout.CastilloWheels[k].x, pivot.position.y, 0.05f, $"wheel {k + 1}'s height");
                    Assert.Greater(pivot.position.magnitude, Layout.StillRadius);
                }

                Assert.IsNotNull(world.Find("Castillo/CrownPivot"), "the crown");
                Assert.Greater(world.Find("Roof/VanePivot").position.magnitude, Layout.StillRadius, "the vane");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Lights_AllBaked_NoRealtime()
        {
            // plaza.js's eleven, and since the visual-quality pass a rosa light for each standing castillo (fourteen).
            Transform world = OpenWorld(out Scene scene);
            try
            {
                Light[] lights = world.GetComponentsInChildren<Light>(true);
                Assert.AreEqual(14, lights.Length);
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
                Assert.IsFalse(KioscoLighting.IsStale(scene),
                    "Scenario_Kiosco's lightmaps are stale: run Tools/NeonMarimba/Setup/Bake Kiosco Lighting");
            }
            finally
            {
                if (previous.IsValid()) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
