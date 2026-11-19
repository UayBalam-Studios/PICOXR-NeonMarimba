using System.Collections.Generic;
using System.IO;
using UayBalam.NeonMarimba.Config;
using UayBalam.NeonMarimba.Editor.Setup;
using UayBalam.NeonMarimba.Instrument;
using UayBalam.NeonMarimba.Reactive;
using UayBalam.NeonMarimba.Scenarios.Common;
using UayBalam.NeonMarimba.Scenarios.Selva;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UayBalam.NeonMarimba.Editor.Art
{
    /// <summary>
    /// Renders the app icon from the game itself (the human's pick, 2026-11-19: Selva from just behind the marimba, the
    /// temple and its calendar wheel ahead). Bootstrap with the world loaded as the game loads it, the marimba built and
    /// placed where a first-run player finds it, both mallets resting on bars just struck, and the reactive globals pushed
    /// through the game's own state (EditorGlobals), so the bars, rims, ripples and world answer as in play. Writes the
    /// 1024 px master and Android's adaptive layers under Assets/Art/Store, then AppIconSetup assigns them. Needs a
    /// graphics device (the Editor, or batch mode without -nographics).
    /// </summary>
    public static class AppIconRenderer
    {
        public enum World
        {
            Selva,
            Pakal,
        }

        /// <summary>One camera on one world: where it stands and looks (world, metres), its vertical FOV.</summary>
        public readonly struct Shot
        {
            public readonly string Name;
            public readonly World World;
            public readonly Vector3 Eye;
            public readonly Vector3 Target;
            public readonly float Fov;

            public Shot(string name, World world, Vector3 eye, Vector3 target, float fov)
            {
                Name = name;
                World = world;
                Eye = eye;
                Target = target;
                Fov = fov;
            }

            public Shot WithFov(float fov) => new Shot(Name, World, Eye, Target, fov);
        }

        /// <summary>
        /// The icon: low behind the marimba, looking up past the mallets to the temple, the calendar wheel crowning it.
        /// Framed so the wheel and the mallets' heads sit inside the adaptive icon's 66 dp safe circle.
        /// </summary>
        public static readonly Shot Icon = new Shot("icon", World.Selva, new Vector3(0.05f, 1.12f, -0.38f), new Vector3(0f, 19.3f, 60f), 68f);

        /// <summary>The bars the left and right mallets rest on, just struck (A4 and E5, either side of the frieze's
        /// emblem from the icon's eye); other bars still glowing from the phrase.</summary>
        public const int LeftMidi = 69;
        public const int RightMidi = 76;

        static readonly (int midi, float glow)[] Glow = { (69, 1f), (76, 1f), (72, 0.55f), (71, 0.35f) };

        public const int MasterSize = 1024;
        public static readonly int[] AdaptiveSizes = { 432, 324, 216, 162, 108, 81 };

        /// <summary>Android shows the middle 72 of an adaptive layer's 108 dp, and guarantees only the middle 66 dp circle.</summary>
        public const float AdaptiveShown = 72f / 108f;
        public const float AdaptiveSafe = 66f / 108f;

        /// <summary>Where a first-run player stands: their eye height (PlacementConfig's default height follows it).</summary>
        const float EyeHeight = 1.65f;

        /// <summary>The render target's long side for supersampling (each output is box-filtered down from about this).</summary>
        const int SupersampleTarget = 1728;

        /// <summary>The field of view that puts <paramref name="fov"/>'s frame in the adaptive layer's shown middle.</summary>
        public static float AdaptiveFov(float fov) =>
            2f * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) / AdaptiveShown) * Mathf.Rad2Deg;

        /// <summary>Renders the icon into Assets/Art/Store and assigns it (AppIconSetup). Also a review sheet if NM_ICON_OUT is set.</summary>
        [MenuItem("Tools/NeonMarimba/Art/Render App Icon")]
        public static void RenderIcon()
        {
            Directory.CreateDirectory(AppIconSetup.AndroidFolder);
            Stage stage = Stage.Open(Icon.World);
            Color32[] master;
            var backgrounds = new Dictionary<int, Color32[]>();
            try
            {
                master = stage.Render(Icon, MasterSize);
                WritePng(AppIconSetup.MasterPath, master, MasterSize, MasterSize);
                Shot wide = Icon.WithFov(AdaptiveFov(Icon.Fov));
                foreach (int size in AdaptiveSizes)
                {
                    backgrounds[size] = stage.Render(wide, size);
                    WritePng(AppIconSetup.ExportPath(AppIconSetup.AdaptiveLayers[0], size), backgrounds[size], size, size);
                    WritePng(AppIconSetup.ExportPath(AppIconSetup.AdaptiveLayers[1], size), new Color32[size * size], size, size);
                }
            }
            finally
            {
                Stage.Close();
            }

            string review = System.Environment.GetEnvironmentVariable("NM_ICON_OUT");
            if (!string.IsNullOrEmpty(review))
            {
                Directory.CreateDirectory(review);
                WritePng(Path.Combine(review, "icon_review.png"), ReviewSheet(master, backgrounds[432], 432), ReviewWidth, ReviewHeight);
            }

            AssetDatabase.Refresh();
            AppIconSetup.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log($"[AppIcon] rendered {AppIconSetup.MasterPath} and {AdaptiveSizes.Length} adaptive sizes from the {Icon.World} shot.");
        }

        /// <summary>Renders shots for review (no project files): one PNG per shot into <paramref name="folder"/>.</summary>
        public static void RenderShots(IEnumerable<Shot> shots, string folder, int size = MasterSize)
        {
            Directory.CreateDirectory(folder);
            var byWorld = new Dictionary<World, List<Shot>>();
            foreach (Shot shot in shots)
            {
                if (!byWorld.TryGetValue(shot.World, out List<Shot> list)) byWorld[shot.World] = list = new List<Shot>();
                list.Add(shot);
            }

            try
            {
                foreach (KeyValuePair<World, List<Shot>> world in byWorld)
                {
                    Stage stage = Stage.Open(world.Key);
                    foreach (Shot shot in world.Value) WritePng(Path.Combine(folder, shot.Name + ".png"), stage.Render(shot, size), size, size);
                }
            }
            finally
            {
                Stage.Close();
            }
        }

        /// <summary>The scenes opened for one world, the marimba built and placed, the mallets posed and the globals pushed.</summary>
        public sealed class Stage
        {
            float _rippleSpeed;
            ChannelState _channels;
            RippleBuffer _ripples;
            readonly List<DroneSwarm> _swarms = new List<DroneSwarm>();

            public static Stage Open(World world)
            {
                var stage = new Stage();
                EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity", OpenSceneMode.Single);
                Scene scene = EditorSceneManager.OpenScene($"Assets/Scenes/Scenario_{world}.unity", OpenSceneMode.Additive);
                SceneManager.SetActiveScene(scene); // as SceneScenarioLoader does: the world's lighting and fog
                LightProbes.Tetrahedralize();

                foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    canvas.enabled = false;
                foreach (GameObject root in SceneManager.GetSceneByPath("Assets/Scenes/Bootstrap.unity").GetRootGameObjects())
                    HideOffstage(root.transform);

                InstrumentLayout layout = BuildInstrument(out Transform instrument);
                Vector3 left = StrikePoint(layout, instrument, LeftMidi);
                Vector3 right = StrikePoint(layout, instrument, RightMidi);
                PoseMallets(left, right);

                var reactive = AssetDatabase.LoadAssetAtPath<ReactiveConfig>("Assets/Config/ReactiveConfig.asset");
                stage._rippleSpeed = reactive.RippleSpeed;
                var looper = AssetDatabase.LoadAssetAtPath<LooperConfig>("Assets/Config/LooperConfig.asset");
                var definition = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>($"Assets/Config/Scenarios/{world}.asset");
                ScriptableObject worldConfig = world == World.Selva
                    ? AssetDatabase.LoadAssetAtPath<SelvaConfig>("Assets/Config/SelvaConfig.asset")
                    : AssetDatabase.LoadAssetAtPath<PakalConfig>("Assets/Config/PakalConfig.asset");

                // The phrase: B4 and C5 (cyan, blue), then both mallets together; rendered 0.4 s after, the rings in flight.
                // The world's note tint leans to the notes just played, so the phrase keeps it in the game's teal and magenta.
                var strikes = new List<EditorGlobals.PreviewStrike>
                {
                    new EditorGlobals.PreviewStrike(0f, 71, 0.8f, StrikePoint(layout, instrument, 71)),
                    new EditorGlobals.PreviewStrike(0.25f, 72, 0.85f, StrikePoint(layout, instrument, 72)),
                    new EditorGlobals.PreviewStrike(0.5f, LeftMidi, 0.95f, left),
                    new EditorGlobals.PreviewStrike(0.5f, RightMidi, 0.95f, right),
                };
                EditorGlobals.PushIdle(reactive, worldConfig, definition);
                (stage._channels, stage._ripples) = EditorGlobals.PushStrikes(reactive, 440f, looper.LoopReactiveScale, strikes, 0.9f);
                PushBars(layout);

                foreach (DroneSwarm swarm in Object.FindObjectsByType<DroneSwarm>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    stage._swarms.Add(swarm);
                return stage;
            }

            /// <summary>Back to Bootstrap alone, from disk: the staging is never saved.</summary>
            public static void Close() => EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity", OpenSceneMode.Single);

            /// <summary>The shot at <paramref name="size"/> px, rendered larger (8× MSAA) and box-filtered down in linear light.</summary>
            public Color32[] Render(Shot shot, int size)
            {
                int factor = Mathf.Max(1, Mathf.RoundToInt((float)SupersampleTarget / size));
                int full = size * factor;
                var go = new GameObject("AppIconCamera") { hideFlags = HideFlags.HideAndDontSave };
                var camera = go.AddComponent<Camera>();
                camera.nearClipPlane = 0.02f;
                camera.farClipPlane = 1000f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.fieldOfView = shot.Fov;
                go.transform.SetPositionAndRotation(shot.Eye, Quaternion.LookRotation(shot.Target - shot.Eye, Vector3.up));
                var rt = new RenderTexture(full, full, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
                camera.targetTexture = rt;
                var texture = new Texture2D(full, full, TextureFormat.RGBA32, false);
                try
                {
                    foreach (DroneSwarm swarm in _swarms)
                        swarm.Draw(0.9f, 0f, _channels.Channels, _ripples.Origins, _ripples.Notes, _rippleSpeed);
                    camera.Render();
                    RenderTexture.active = rt;
                    texture.ReadPixels(new Rect(0, 0, full, full), 0, 0);
                    texture.Apply();
                    return Downsample(texture.GetPixels32(), full, factor);
                }
                finally
                {
                    RenderTexture.active = null;
                    camera.targetTexture = null;
                    Object.DestroyImmediate(rt);
                    Object.DestroyImmediate(texture);
                    Object.DestroyImmediate(go);
                }
            }
        }

        /// <summary>What a player never sees in play: the menus, the debug panel, the contact rings, and XRI's stock controller
        /// models and pointer visuals (the mallets stand in for the controllers).</summary>
        static void HideOffstage(Transform t)
        {
            string n = t.name;
            if (n == "UI" || n == "ReactiveDebugPanel" || n.StartsWith("ContactRing"))
            {
                t.gameObject.SetActive(false);
                return;
            }

            if (n.EndsWith("Controller Visual") || n.EndsWith("Interactor"))
            {
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                return;
            }

            foreach (Transform child in t) HideOffstage(child);
        }

        /// <summary>Builds the marimba's meshes into Bootstrap's InstrumentView and places its anchor as a first run does.</summary>
        static InstrumentLayout BuildInstrument(out Transform instrument)
        {
            InstrumentView view = Object.FindFirstObjectByType<InstrumentView>(FindObjectsInactive.Include);
            var so = new SerializedObject(view);
            var config = (InstrumentConfig)so.FindProperty("_config").objectReferenceValue;
            var visual = (MarimbaVisualConfig)so.FindProperty("_visual").objectReferenceValue;
            var kit = (MarimbaKit)so.FindProperty("_kit").objectReferenceValue;
            var anchor = (InstrumentAnchor)so.FindProperty("_anchor").objectReferenceValue;
            var placementConfig = AssetDatabase.LoadAssetAtPath<PlacementConfig>("Assets/Config/PlacementConfig.asset");
            float playHeight = new InstrumentPlacement(placementConfig).DefaultHeight(EyeHeight);
            Pose pose = InstrumentPlacement.AnchorPose(Vector3.zero, 0f, placementConfig.DistanceDefault, playHeight);
            anchor.transform.SetPositionAndRotation(pose.position, pose.rotation);

            var builder = new InstrumentMeshBuilder(config, visual, new MarimbaKitModules(kit));
            InstrumentLayout layout = InstrumentLayout.Build(config, config.RangeDefault);
            var data = new MeshData(32768);
            builder.BuildBars(layout, data);
            Assign(so, "_bars", data, "NM_Bars");
            builder.BuildHardware(layout, -playHeight, data);
            Assign(so, "_resonatorsFrame", data, "NM_Hardware");
            builder.BuildLights(layout, data);
            Assign(so, "_lights", data, "NM_Lights");
            BarLabelMeshBuilder.Build(layout, config.NoteLabelsDefault, config, data);
            MeshFilter labels = Assign(so, "_labels", data, "NM_BarLabels");
            labels.GetComponent<MeshRenderer>().enabled = config.NoteLabelsDefault != NoteLabelMode.Off;
            instrument = view.transform;
            return layout;
        }

        static MeshFilter Assign(SerializedObject view, string field, MeshData data, string name)
        {
            var filter = (MeshFilter)view.FindProperty(field).objectReferenceValue;
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            data.ApplyTo(mesh);
            filter.sharedMesh = mesh;
            filter.GetComponent<MeshRenderer>().enabled = true;
            return filter;
        }

        /// <summary>Where a mallet head rests on a bar (world): over its centre line, a little toward the player.</summary>
        static Vector3 StrikePoint(InstrumentLayout layout, Transform instrument, int midi)
        {
            BarSpec bar = layout[layout.IndexOfMidi(midi)];
            var strike = AssetDatabase.LoadAssetAtPath<StrikeConfig>("Assets/Config/StrikeConfig.asset");
            float z = Mathf.Lerp(bar.FrontZ, bar.BackZ, 0.4f);
            return instrument.TransformPoint(new Vector3(bar.X, bar.TopY + strike.HeadRadius, z));
        }

        /// <summary>Both mallets as held: the grip below the shoulders and nearer the body, the head on its bar.</summary>
        static void PoseMallets(Vector3 left, Vector3 right)
        {
            var strike = AssetDatabase.LoadAssetAtPath<StrikeConfig>("Assets/Config/StrikeConfig.asset");
            foreach (MalletRig rig in Object.FindObjectsByType<MalletRig>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(rig);
                var pivot = (Transform)so.FindProperty("_malletPivot").objectReferenceValue;
                Vector3 head = rig.Hand == Hand.Left ? left : right;
                float side = rig.Hand == Hand.Left ? -1f : 1f;
                var grip = new Vector3(head.x * 0.7f + side * 0.06f, head.y + 0.13f, head.z - 0.33f);
                Vector3 direction = (head - grip).normalized;
                rig.gameObject.SetActive(true);
                pivot.gameObject.SetActive(true);
                pivot.SetPositionAndRotation(head - direction * strike.ShaftLength, Quaternion.LookRotation(direction, Vector3.up));
            }
        }

        /// <summary>The bars' glow and colours and the mallet rims, as InstrumentGlobals writes them just after the strike.</summary>
        static void PushBars(InstrumentLayout layout)
        {
            var visual = AssetDatabase.LoadAssetAtPath<MarimbaVisualConfig>("Assets/Config/MarimbaVisualConfig.asset");
            var colors = new Vector4[BarGlowState.Capacity];
            var glow = new float[BarGlowState.Capacity];
            for (int i = 0; i < layout.BarCount && i < colors.Length; i++) colors[i] = PitchColorMap.NoteColor(layout[i].Midi).linear;
            foreach ((int midi, float value) in Glow)
            {
                int index = layout.IndexOfMidi(midi);
                if (index >= 0) glow[index] = value;
            }

            Color leftColor = PitchColorMap.NoteColor(LeftMidi).linear;
            Color rightColor = PitchColorMap.NoteColor(RightMidi).linear;
            const float flash = 0.9f;
            glow[visual.RimSlotLeft] = flash;
            glow[visual.RimSlotRight] = flash;
            colors[visual.RimSlotLeft] = Color.Lerp(visual.RimColor, leftColor, flash);
            colors[visual.RimSlotRight] = Color.Lerp(visual.RimColor, rightColor, flash);
            Shader.SetGlobalVectorArray(ShaderIds.BarColor, colors);
            Shader.SetGlobalFloatArray(ShaderIds.BarGlow, glow);
            Shader.SetGlobalVector(ShaderIds.Mallet, new Vector4(flash, flash, 0f, 0f));
            Shader.SetGlobalColor(ShaderIds.MalletColorLeft, leftColor);
            Shader.SetGlobalColor(ShaderIds.MalletColorRight, rightColor);
        }

        // ---- pixels (rows bottom-up, as Unity stores them) ----

        static float[] _toLinear;

        static float ToLinear(byte c)
        {
            if (_toLinear == null)
            {
                _toLinear = new float[256];
                for (int i = 0; i < 256; i++) _toLinear[i] = Mathf.GammaToLinearSpace(i / 255f);
            }

            return _toLinear[c];
        }

        static byte ToSrgb(float linear) => (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.LinearToGammaSpace(linear) * 255f), 0, 255);

        /// <summary>Box filter by <paramref name="factor"/>, averaging in linear light; keeps alpha opaque.</summary>
        static Color32[] Downsample(Color32[] source, int sourceSize, int factor)
        {
            int size = sourceSize / factor;
            var result = new Color32[size * size];
            float n = factor * factor;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = 0f, g = 0f, b = 0f;
                for (int dy = 0; dy < factor; dy++)
                for (int dx = 0; dx < factor; dx++)
                {
                    Color32 c = source[(y * factor + dy) * sourceSize + x * factor + dx];
                    r += ToLinear(c.r);
                    g += ToLinear(c.g);
                    b += ToLinear(c.b);
                }

                result[y * size + x] = new Color32(ToSrgb(r / n), ToSrgb(g / n), ToSrgb(b / n), 255);
            }

            return result;
        }

        const int Cell = 512;
        const int ReviewWidth = Cell * 4;
        const int ReviewHeight = Cell;

        /// <summary>
        /// For review: the master; the adaptive icon as launchers mask it (the shown middle of the background, as a circle and
        /// as a rounded square, with the 66 dp safe circle marked); and the master at 48 px, enlarged, the smallest it is seen.
        /// </summary>
        static Color32[] ReviewSheet(Color32[] master, Color32[] background, int backgroundSize)
        {
            var sheet = new Color32[ReviewWidth * ReviewHeight];
            Paste(sheet, Resample(master, MasterSize, Cell), 0);

            int shown = Mathf.RoundToInt(backgroundSize * AdaptiveShown);
            Color32[] middle = Resample(Crop(background, backgroundSize, (backgroundSize - shown) / 2, shown), shown, Cell);
            float safe = Cell * AdaptiveSafe / AdaptiveShown * 0.5f;
            Paste(sheet, Mask(middle, (x, y) => Mathf.Pow(Mathf.Abs(x), 2f) + Mathf.Pow(Mathf.Abs(y), 2f) <= 1f, safe), 1);
            Paste(sheet, Mask(middle, (x, y) => Mathf.Pow(Mathf.Abs(x), 5f) + Mathf.Pow(Mathf.Abs(y), 5f) <= 1f, safe), 2);

            Color32[] tiny = Resample(master, MasterSize, 48);
            var enlarged = new Color32[Cell * Cell];
            for (int y = 0; y < Cell; y++)
            for (int x = 0; x < Cell; x++)
                enlarged[y * Cell + x] = tiny[y * 48 / Cell * 48 + x * 48 / Cell];
            Paste(sheet, enlarged, 3);
            return sheet;
        }

        /// <summary>A shape mask (inside(x, y) on -1..1) on a dark grey ground, with the safe circle drawn faintly.</summary>
        static Color32[] Mask(Color32[] image, System.Func<float, float, bool> inside, float safeRadius)
        {
            var result = new Color32[Cell * Cell];
            var ground = new Color32(40, 40, 46, 255);
            var guide = new Color32(255, 255, 255, 255);
            float c = Cell * 0.5f;
            for (int y = 0; y < Cell; y++)
            for (int x = 0; x < Cell; x++)
            {
                float u = (x + 0.5f - c) / c, v = (y + 0.5f - c) / c;
                if (!inside(u, v))
                {
                    result[y * Cell + x] = ground;
                    continue;
                }

                float r = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c));
                result[y * Cell + x] = Mathf.Abs(r - safeRadius) < 1f ? Color32.Lerp(image[y * Cell + x], guide, 0.5f) : image[y * Cell + x];
            }

            return result;
        }

        static Color32[] Crop(Color32[] image, int size, int offset, int crop)
        {
            var result = new Color32[crop * crop];
            for (int y = 0; y < crop; y++)
            for (int x = 0; x < crop; x++)
                result[y * crop + x] = image[(y + offset) * size + x + offset];
            return result;
        }

        /// <summary>Resampled by the GPU (bilinear blits, halving while more than twice too big).</summary>
        static Color32[] Resample(Color32[] image, int size, int to)
        {
            var source = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            source.SetPixels32(image);
            source.Apply();
            Texture current = source;
            var temporaries = new List<RenderTexture>();
            int s = size;
            while (s / 2 >= to)
            {
                s /= 2;
                RenderTexture half = RenderTexture.GetTemporary(s, s, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                half.filterMode = FilterMode.Bilinear;
                Graphics.Blit(current, half);
                temporaries.Add(half);
                current = half;
            }

            RenderTexture target = RenderTexture.GetTemporary(to, to, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(current, target);
            var output = new Texture2D(to, to, TextureFormat.RGBA32, false);
            RenderTexture.active = target;
            output.ReadPixels(new Rect(0, 0, to, to), 0, 0);
            output.Apply();
            RenderTexture.active = null;
            Color32[] pixels = output.GetPixels32();
            RenderTexture.ReleaseTemporary(target);
            foreach (RenderTexture t in temporaries) RenderTexture.ReleaseTemporary(t);
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(output);
            return pixels;
        }

        static void Paste(Color32[] sheet, Color32[] cell, int column)
        {
            for (int y = 0; y < Cell; y++)
            for (int x = 0; x < Cell; x++)
                sheet[y * ReviewWidth + column * Cell + x] = cell[y * Cell + x];
        }

        static void WritePng(string path, Color32[] pixels, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }
    }
}
