using System.Collections.Generic;
using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Art;
using UayBalam.NeonMarimba.Editor.Setup;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Selva = UayBalam.NeonMarimba.Scenarios.Selva.SelvaLacandonaLayout;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>Scenario_Selva's World (PRD GM-20, 5.2, 5.7; Phase 10): the kit's modules, their placement and the bake.</summary>
    public class SelvaWorldTests
    {
        const string ScenePath = "Assets/Scenes/Scenario_Selva.unity";
        static readonly string[] Kits = { "SelvaDeck", "SelvaTerrain", "SelvaSky" };

        static Transform OpenWorld(out Scene scene)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform world = root.transform.Find(SetupPhase10.WorldRoot);
                if (world != null) return world;
            }

            return null;
        }

        [Test]
        public void KitModules_MeetTheMeshContract()
        {
            foreach (string kit in Kits)
            {
                var sidecar = JsonUtility.FromJson<ArtMeshBaker.KitSidecar>(System.IO.File.ReadAllText(ArtMeshBaker.SidecarPath("Selva", kit)));
                foreach (ArtMeshBaker.KitSidecarModule module in sidecar.modules)
                {
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtMeshBaker.MeshPath("Selva", module.mesh));
                    CollectionAssert.IsEmpty(ArtMeshBaker.CheckContract(mesh, module.budget, module.isStatic), module.mesh);
                }
            }
        }

        [Test]
        public void World_ReplacesTheGrayBox_DeckTerrainSky()
        {
            Transform world = OpenWorld(out Scene scene);
            try
            {
                Assert.IsNotNull(world);
                foreach (string group in new[] { "Deck", "Terrain", "Sky", "Lighting" }) Assert.IsNotNull(world.Find(group), group);
                Transform generated = world.parent.Find("Generated");
                foreach (string piece in new[] { "Deck", "Ground", "Sky" }) Assert.IsNull(generated.Find(piece), $"gray-box {piece}");

                // The deck's top is at y 0 and spans the layout's hexagon; the terrain meets its skirt.
                Bounds top = world.Find("Deck/DeckTop").GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.AreEqual(0f, top.max.y, 1e-3f);
                Assert.AreEqual(Selva.DeckHexRadius, top.max.x, 0.01f, "corners at ±90°");
                Bounds near = world.Find("Terrain/TerrainNear").GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.AreEqual(-Selva.DeckSkirtDepth, near.min.y, 0.02f);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void SodiumLights_AtEveryBollard_AllBaked()
        {
            Transform world = OpenWorld(out Scene scene);
            try
            {
                var sodium = new List<Light>();
                foreach (Light light in world.GetComponentsInChildren<Light>(true))
                {
                    Assert.AreEqual(LightmapBakeType.Baked, light.lightmapBakeType, light.name);
                    if (light.name.StartsWith("Sodium")) sodium.Add(light);
                }

                Assert.AreEqual(Selva.BollardAzimuths.Length, sodium.Count);
                for (int i = 0; i < sodium.Count; i++)
                {
                    Vector3 bollard = Selva.Bollard(i).Position;
                    Vector3 light = sodium[i].transform.position;
                    Assert.Less(Vector2.Distance(new Vector2(bollard.x, bollard.z), new Vector2(light.x, light.z)), 0.01f, sodium[i].name);
                    Assert.AreEqual(Selva.BollardLampHeight, light.y, 0.02f, $"{sodium[i].name} at its lens, the demo's lamp height");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void EveryWorldMaterial_HasASupportedShader()
        {
            Transform world = OpenWorld(out Scene scene);
            try
            {
                foreach (Renderer renderer in world.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        Assert.IsNotNull(material, renderer.name);
                        Assert.IsTrue(material.shader.isSupported, $"{renderer.name}: {material.shader.name}");
                        Assert.AreNotEqual("Hidden/InternalErrorShader", material.shader.name, renderer.name);
                    }
                }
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
                Assert.IsFalse(SelvaLighting.IsStale(scene),
                    "Scenario_Selva's lightmaps are stale: run Tools/NeonMarimba/Setup/Bake Selva Lighting");
            }
            finally
            {
                if (previous.IsValid()) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
