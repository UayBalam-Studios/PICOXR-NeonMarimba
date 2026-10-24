using System;
using System.Collections.Generic;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Layout = UayBalam.NeonMarimba.Scenarios.Selva.SelvaLacandonaLayout;

namespace UayBalam.NeonMarimba.Editor.Setup
{
    /// <summary>
    /// Builds Scenario_Selva's World from the Selva kit (PRD GM-20, 5.2, 5.7; Phase 10), group by group, each a child of
    /// ScenarioRoot/World named as in <see cref="SetupPhase10"/>'s Replaces map: the kit's baked modules under their
    /// NM_Lit materials (<see cref="SelvaMaterials"/>), static and lightmapped unless noted, and the baked lights. Every
    /// object updates in place by name. Idempotent.
    /// </summary>
    public static class SelvaWorldBuilder
    {
        const string Area = "Selva";
        const string SkyShader = "NeonMarimba/NM_Sky";

        /// <summary>Deck: the hex top (one row, ripples) and the rim with its brocade and the bollards' sodium lenses.</summary>
        public static Vector3[] BuildDeck(GameObject world, SelvaConfig selva, ReactiveMaterialTable table)
        {
            Dictionary<string, ArtMeshBaker.BakedModule> kit = ArtMeshBaker.BakeKit(Area, "SelvaDeck");
            Material top = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_Deck", TextureSet = "SelvaDeck_Top", Rows = new[] { "AR_Deck" }, Ripples = true,
            }, table);
            Material rim = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_DeckRim", TextureSet = "SelvaDeck_Trim", Mode = EmissionMode.Slots,
                Rows = new[] { "AR_DeckRim", "AR_SodiumLamps" },
            }, table);

            GameObject deck = Group(world, "Deck");
            float scale = selva.DeckTexelsPerMeter / selva.NearTexelsPerMeter;
            WorldRenderer(deck, "DeckTop", kit["DeckTop"].Lod0, top, scale);
            WorldRenderer(deck, "DeckRim", kit["DeckRim"].Lod0, rim, scale);

            Vector3[] lenses = kit["DeckRim"].Anchors;
            if (lenses.Length == Layout.BollardAzimuths.Length) return lenses;
            Debug.LogWarning("[Setup] SelvaDeck has no lens anchors: the sodium lights go at the layout's bollards.");
            lenses = new Vector3[Layout.BollardAzimuths.Length];
            for (int i = 0; i < lenses.Length; i++) lenses[i] = Layout.Bollard(i).Position + Vector3.up * Layout.BollardLampHeight;
            return lenses;
        }

        /// <summary>Terrain: near (to SelvaConfig.NearRadius) at the near lightmap density, far at the far one.</summary>
        public static void BuildTerrain(GameObject world, SelvaConfig selva, ReactiveMaterialTable table)
        {
            Dictionary<string, ArtMeshBaker.BakedModule> kit = ArtMeshBaker.BakeKit(Area, "SelvaTerrain");
            Material ground = SelvaMaterials.Build(new SelvaMaterialSpec
            {
                Name = "AR_Terrain_Mycelium", TextureSet = "SelvaTerrain", Rows = new[] { "AR_Terrain_Mycelium" }, Ripples = true,
            }, table);

            GameObject terrain = Group(world, "Terrain");
            WorldRenderer(terrain, "TerrainNear", kit["TerrainNear"].Lod0, ground, 1f);
            WorldRenderer(terrain, "TerrainFar", kit["TerrainFar"].Lod0, ground, selva.FarTexelsPerMeter / selva.NearTexelsPerMeter);
        }

        /// <summary>Sky: the dome under NM_Sky with the demo's sky map; not lightmapped, no probes, no fog.</summary>
        public static void BuildSky(GameObject world)
        {
            Dictionary<string, ArtMeshBaker.BakedModule> kit = ArtMeshBaker.BakeKit(Area, "SelvaSky");
            SetupUtils.EnsureFolder(SelvaMaterials.Folder);
            Material material = SetupUtils.EnsureMaterial(SelvaMaterials.MaterialPath("Selva_Sky"), SkyShader);
            string mapPath = $"{SelvaMaterials.TexturesFolder}/SelvaSky_Sky.png";
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(mapPath);
            if (map == null) throw new InvalidOperationException($"[Setup] Missing {mapPath}. Build the art first (docs/ART_PIPELINE.md).");
            if (material.GetTexture("_SkyMap") != map) material.SetTexture("_SkyMap", map);
            EditorUtility.SetDirty(material);

            GameObject sky = Group(world, "Sky");
            GameObject dome = SetupUtils.EnsureChild(sky, "Dome");
            dome.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            dome.transform.localScale = Vector3.one;
            SetupUtils.EnsureComponent<MeshFilter>(dome).sharedMesh = kit["Dome"].Lod0;
            var renderer = SetupUtils.EnsureComponent<MeshRenderer>(dome);
            SetupUtils.ConfigureUnlitRenderer(renderer, material);
            GameObjectUtility.SetStaticEditorFlags(dome, 0);
        }

        /// <summary>
        /// The demo's lights, all Baked (5.2): sodium at each bollard lens, the cyan overhead, the magenta back light, the
        /// front fill and the moon; and the scene's hemisphere ambient, which the bake carries into the lightmaps and probes.
        /// </summary>
        public static void BuildLights(GameObject world, SelvaConfig selva, Vector3[] lenses)
        {
            GameObject lighting = SetupUtils.EnsureChild(world, "Lighting");
            GameObject lights = SetupUtils.EnsureChild(lighting, "Lights");
            lights.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var expected = new HashSet<string>();
            foreach (BakedPointLight point in selva.PointLights)
            {
                if (!point.AtBollards)
                {
                    BakedLight(lights, point.Name, LightType.Point, point.Position, Quaternion.identity, point.Color, point.Intensity, point.Range);
                    expected.Add(point.Name);
                    continue;
                }

                for (int i = 0; i < lenses.Length; i++)
                {
                    string name = $"{point.Name}{i}";
                    BakedLight(lights, name, LightType.Point, lenses[i] + point.Position, Quaternion.identity, point.Color, point.Intensity, point.Range);
                    expected.Add(name);
                }
            }

            Quaternion moon = Quaternion.LookRotation(-selva.MoonDirection.normalized, Vector3.up);
            BakedLight(lights, "Moon", LightType.Directional, Vector3.zero, moon, selva.MoonColor, selva.MoonIntensity, 0f);
            expected.Add("Moon");
            ScenarioSetupUtils.RemoveUnexpectedChildren(lights, expected);

            Color sky = selva.AmbientSky * selva.AmbientIntensity, ground = selva.AmbientGround * selva.AmbientIntensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = Color.Lerp(sky, ground, 0.5f);
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
        }

        static void BakedLight(GameObject parent, string name, LightType type, Vector3 position, Quaternion rotation, Color color,
            float intensity, float range)
        {
            GameObject go = SetupUtils.EnsureChild(parent, name);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            var light = SetupUtils.EnsureComponent<Light>(go);
            light.type = type;
            light.lightmapBakeType = LightmapBakeType.Baked;
            light.color = color;
            light.intensity = intensity;
            if (type != LightType.Directional) light.range = range;
            light.shadows = LightShadows.Soft;
            if (type == LightType.Directional) light.shadowAngle = 1f;
            else light.shadowRadius = 0.05f;
            EditorUtility.SetDirty(light);
        }

        static GameObject Group(GameObject world, string name)
        {
            GameObject group = SetupUtils.EnsureChild(world, name);
            group.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            group.transform.localScale = Vector3.one;
            return group;
        }

        /// <summary>
        /// A static scenery renderer in world space: lightmapped at <paramref name="lightmapScale"/> × the near density, casting
        /// into the bake (no realtime light casts shadows), its reflections from the deck's probe.
        /// </summary>
        public static GameObject WorldRenderer(GameObject parent, string name, Mesh mesh, Material material, float lightmapScale)
        {
            GameObject go = SetupUtils.EnsureChild(parent, name);
            go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.transform.localScale = Vector3.one;
            SetupUtils.EnsureComponent<MeshFilter>(go).sharedMesh = mesh;
            var renderer = SetupUtils.EnsureComponent<MeshRenderer>(go);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = false;
            renderer.receiveGI = ReceiveGI.Lightmaps;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            renderer.scaleInLightmap = lightmapScale;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic |
                                                       StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            EditorUtility.SetDirty(renderer);
            return go;
        }
    }
}
