using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UayBalam.NeonMarimba.Config;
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
    /// Renders the app icon's 3D layers from the game itself, for the icon's composite (ArtSource/Blender/kit/Store/
    /// AppIcon.py lays them into its 2D brocade art). Bootstrap with Selva loaded as the game loads it lights them; the
    /// marimba is built and placed where a first-run player finds it, both mallets rest on bars just struck, and the reactive
    /// globals go through the game's own state (EditorGlobals), so the bars, their LED lines and the mallets' rims look as in
    /// play. Only the marimba and the mallets are drawn (a cut-out on a clear background). Needs a graphics device (the
    /// Editor, or batch mode without -nographics).
    /// </summary>
    public static class AppIconRenderer
    {
        /// <summary>A shipping world, by its ScenarioId's name (Scenario_&lt;World&gt;.unity, Config/Scenarios/&lt;World&gt;.asset).</summary>
        public enum World
        {
            Selva,
            Pakal,
            Kiosco,
        }

        /// <summary>What a cut-out draws: the marimba with its mallets, or the mallets alone.</summary>
        public enum Part
        {
            Marimba,
            Mallets,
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
        }

        /// <summary>The middle of the natural bars between the two struck ones, where a first-run player finds them (world).</summary>
        static readonly Vector3 StrikeCentre = new Vector3(0.084f, 0.957f, 0.45f);

        /// <summary>The icon's shot: high in front of the marimba, looking down on the two bars just struck, the mallets
        /// coming up from below as the player holds them, whole (grips and all) so they can break out of the icon's window;
        /// the composite crops the bars into the window.</summary>
        public static readonly Shot Icon = new Shot("icon", World.Selva, StrikeCentre + new Vector3(0f, 0.5f, -0.62f),
            StrikeCentre + new Vector3(0f, 0f, 0.05f), 46f);

        /// <summary>The bars the left and right mallets rest on, just struck: B4 and E5, cyan and magenta (the game's two
        /// inks); the phrase's earlier notes still glow.</summary>
        public const int LeftMidi = 71;
        public const int RightMidi = 76;

        static readonly (int midi, float glow)[] Glow = { (71, 1f), (76, 1f), (74, 0.5f), (72, 0.3f) };

        /// <summary>Where the layers go: source images the icon's Blender script reads (its INPUTS).</summary>
        public const string LayersFolder = "ArtSource/Images/AppIcon";
        public const int LayerSize = 2048;

        /// <summary>Where a first-run player stands: their eye height (PlacementConfig's default height follows it).</summary>
        const float EyeHeight = 1.65f;

        /// <summary>The render target's side for supersampling (each output is box-filtered down from about this).</summary>
        const int SupersampleTarget = 2048;

        /// <summary>Renders the icon's layers into ArtSource/Images/AppIcon: Marimba.png, Mallets.png and Strikes.json.</summary>
        [MenuItem("Tools/NeonMarimba/Art/Render App Icon Layers")]
        public static void RenderLayers()
        {
            Directory.CreateDirectory(LayersFolder);
            try
            {
                Stage stage = Stage.Open(Icon.World);
                WritePng(Path.Combine(LayersFolder, "Marimba.png"), stage.RenderCutout(Icon, LayerSize, Part.Marimba), LayerSize, LayerSize);
                WritePng(Path.Combine(LayersFolder, "Mallets.png"), stage.RenderCutout(Icon, LayerSize, Part.Mallets), LayerSize, LayerSize);
                File.WriteAllText(Path.Combine(LayersFolder, "Strikes.json"), stage.StrikesJson(Icon));
            }
            finally
            {
                Stage.Close();
            }

            Debug.Log($"[AppIcon] rendered the icon's layers into {LayersFolder}. Next: build the art " +
                      "(build_all.py --only AppIcon), then Tools/NeonMarimba/Setup/App Icon.");
        }

        /// <summary>Renders shots for review (no project files): one PNG per shot into <paramref name="folder"/>; a cut-out
        /// when <paramref name="part"/> is given.</summary>
        public static void RenderShots(IEnumerable<Shot> shots, string folder, int size = 1024, Part? part = null)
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
                    foreach (Shot shot in world.Value)
                    {
                        Color32[] pixels = part.HasValue ? stage.RenderCutout(shot, size, part.Value) : stage.Render(shot, size);
                        WritePng(Path.Combine(folder, shot.Name + ".png"), pixels, size, size);
                    }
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
            /// <summary>An unused layer: what a cut-out draws moves to it for the render.</summary>
            public const int CutoutLayer = 31;

            float _rippleSpeed;
            ChannelState _channels;
            RippleBuffer _ripples;
            Vector3 _left, _right;
            float _headRadius;
            readonly List<DroneSwarm> _swarms = new List<DroneSwarm>();
            readonly List<Renderer> _instrument = new List<Renderer>();
            readonly List<Renderer> _mallets = new List<Renderer>();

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

                InstrumentLayout layout = BuildInstrument(out Transform instrument, stage._instrument);
                stage._headRadius = AssetDatabase.LoadAssetAtPath<StrikeConfig>("Assets/Config/StrikeConfig.asset").HeadRadius;
                stage._left = StrikePoint(layout, instrument, LeftMidi);
                stage._right = StrikePoint(layout, instrument, RightMidi);
                PoseMallets(stage._left, stage._right, stage._mallets);

                var reactive = AssetDatabase.LoadAssetAtPath<ReactiveConfig>("Assets/Config/ReactiveConfig.asset");
                stage._rippleSpeed = reactive.RippleSpeed;
                var looper = AssetDatabase.LoadAssetAtPath<LooperConfig>("Assets/Config/LooperConfig.asset");
                var definition = AssetDatabase.LoadAssetAtPath<ScenarioDefinition>($"Assets/Config/Scenarios/{world}.asset");
                ScriptableObject worldConfig = definition != null ? definition.World : null;   // the world's own config (its fog, key light, pools)

                // The phrase: C5 and D5, then both mallets together on B4 and E5; rendered 0.4 s after the strike.
                var strikes = new List<EditorGlobals.PreviewStrike>
                {
                    new EditorGlobals.PreviewStrike(0f, 72, 0.8f, StrikePoint(layout, instrument, 72)),
                    new EditorGlobals.PreviewStrike(0.25f, 74, 0.85f, StrikePoint(layout, instrument, 74)),
                    new EditorGlobals.PreviewStrike(0.5f, LeftMidi, 0.95f, stage._left),
                    new EditorGlobals.PreviewStrike(0.5f, RightMidi, 0.95f, stage._right),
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
            public Color32[] Render(Shot shot, int size) => Render(shot, size, null);

            /// <summary>
            /// Only <paramref name="part"/>, lit by the world as in play, on a clear background: straight alpha, for compositing
            /// over the icon's 2D art.
            /// </summary>
            public Color32[] RenderCutout(Shot shot, int size, Part part) => Render(shot, size, part);

            /// <summary>
            /// Where the mallet heads touch their bars in the shot (u right, v down, 0..1 of the image), the ripple ellipse's
            /// radii there for a 5 cm ring on the bars' plane, and the notes' colours (sRGB hex): for the composite's rings.
            /// </summary>
            public string StrikesJson(Shot shot)
            {
                Camera camera = Configure(shot, out GameObject go);
                try
                {
                    string Strike(Vector3 head, int midi)
                    {
                        Vector3 touch = head - Vector3.up * _headRadius;
                        Vector3 c = camera.WorldToViewportPoint(touch);
                        Vector3 rx = camera.WorldToViewportPoint(touch + Vector3.right * 0.05f);
                        Vector3 rz = camera.WorldToViewportPoint(touch + Vector3.forward * 0.05f);
                        string F(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);
                        return $"{{\"midi\": {midi}, \"u\": {F(c.x)}, \"v\": {F(1f - c.y)}, \"ru\": {F(Mathf.Abs(rx.x - c.x))}, " +
                               $"\"rv\": {F(Mathf.Abs(rz.y - c.y))}, \"colour\": \"{ColorUtility.ToHtmlStringRGB(PitchColorMap.NoteColor(midi))}\"}}";
                    }

                    return "{\n  \"strikes\": [\n    " + Strike(_left, LeftMidi) + ",\n    " + Strike(_right, RightMidi) + "\n  ]\n}\n";
                }
                finally
                {
                    Object.DestroyImmediate(go);
                }
            }

            static Camera Configure(Shot shot, out GameObject go)
            {
                go = new GameObject("AppIconCamera") { hideFlags = HideFlags.HideAndDontSave };
                var camera = go.AddComponent<Camera>();
                camera.nearClipPlane = 0.02f;
                camera.farClipPlane = 1000f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.fieldOfView = shot.Fov;
                camera.aspect = 1f;
                go.transform.SetPositionAndRotation(shot.Eye, Quaternion.LookRotation(shot.Target - shot.Eye, Vector3.up));
                return camera;
            }

            Color32[] Render(Shot shot, int size, Part? part)
            {
                int factor = Mathf.Max(1, Mathf.RoundToInt((float)SupersampleTarget / size));
                int full = size * factor;
                Camera camera = Configure(shot, out GameObject go);
                bool cutout = part.HasValue;
                camera.backgroundColor = cutout ? Color.clear : Color.black;
                var subject = new List<Renderer>(_mallets);
                if (part == Part.Marimba) subject.AddRange(_instrument);
                var layers = new int[subject.Count];
                for (int i = 0; i < subject.Count; i++) layers[i] = subject[i].gameObject.layer;
                if (cutout)
                {
                    foreach (Renderer r in subject) r.gameObject.layer = CutoutLayer;
                    camera.cullingMask = 1 << CutoutLayer;
                }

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
                    return Downsample(texture.GetPixels32(), full, factor, cutout);
                }
                finally
                {
                    for (int i = 0; i < subject.Count; i++) subject[i].gameObject.layer = layers[i];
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
        static InstrumentLayout BuildInstrument(out Transform instrument, List<Renderer> renderers)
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
            renderers.Add(Assign(so, "_bars", data, "NM_Bars").GetComponent<MeshRenderer>());
            builder.BuildHardware(layout, -playHeight, data);
            renderers.Add(Assign(so, "_resonatorsFrame", data, "NM_Hardware").GetComponent<MeshRenderer>());
            builder.BuildLights(layout, data);
            renderers.Add(Assign(so, "_lights", data, "NM_Lights").GetComponent<MeshRenderer>());
            BarLabelMeshBuilder.Build(layout, config.NoteLabelsDefault, config, data);
            MeshFilter labels = Assign(so, "_labels", data, "NM_BarLabels");
            labels.GetComponent<MeshRenderer>().enabled = config.NoteLabelsDefault != NoteLabelMode.Off;
            renderers.Add(labels.GetComponent<MeshRenderer>());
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
        static void PoseMallets(Vector3 left, Vector3 right, List<Renderer> renderers)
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
                renderers.AddRange(pivot.GetComponentsInChildren<Renderer>(true));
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

        /// <summary>
        /// Box filter by <paramref name="factor"/>, averaging in linear light. Opaque renders stay opaque; a cut-out's colour
        /// is premultiplied (the clear background counts as black), so it is averaged as such and then un-premultiplied
        /// for a straight-alpha PNG.
        /// </summary>
        static Color32[] Downsample(Color32[] source, int sourceSize, int factor, bool cutout)
        {
            int size = sourceSize / factor;
            var result = new Color32[size * size];
            float n = factor * factor;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = 0f, g = 0f, b = 0f, a = 0f;
                for (int dy = 0; dy < factor; dy++)
                for (int dx = 0; dx < factor; dx++)
                {
                    Color32 c = source[(y * factor + dy) * sourceSize + x * factor + dx];
                    r += ToLinear(c.r);
                    g += ToLinear(c.g);
                    b += ToLinear(c.b);
                    a += c.a / 255f;
                }

                a /= n;
                if (!cutout)
                {
                    result[y * size + x] = new Color32(ToSrgb(r / n), ToSrgb(g / n), ToSrgb(b / n), 255);
                    continue;
                }

                float unpremultiply = a > 0f ? 1f / (n * a) : 0f;
                result[y * size + x] = new Color32(ToSrgb(r * unpremultiply), ToSrgb(g * unpremultiply), ToSrgb(b * unpremultiply),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255));
            }

            return result;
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
