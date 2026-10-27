using System.Collections.Generic;
using TMPro;
using UayBalam.NeonMarimba.Scenarios.Selva;
using UayBalam.NeonMarimba.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>One thing drawn: its bounds, triangles, draw calls and how many of them are transparent.</summary>
    readonly struct BudgetPiece
    {
        public readonly Bounds Bounds;
        public readonly long Triangles;
        public readonly int Draws;
        public readonly int Transparent;

        public BudgetPiece(Bounds bounds, long triangles, int draws, int transparent)
        {
            Bounds = bounds;
            Triangles = triangles;
            Draws = draws;
            Transparent = transparent;
        }
    }

    /// <summary>
    /// PERF-02 / PERF-07 counting shared by the budget tests: a scene's renderers (the drones' instanced sets and their
    /// halo particles counted in every view), the worst of eight headings through a 120° × 100° frustum at eye height,
    /// and an estimate of a UI prefab's cost.
    /// </summary>
    static class SceneBudget
    {
        public const int TransparentQueue = 2500;
        static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 1e4f);

        public static long Triangles(Mesh mesh)
        {
            long triangles = 0;
            for (int s = 0; s < mesh.subMeshCount; s++) triangles += mesh.GetIndexCount(s) / 3;
            return triangles;
        }

        static int TransparentCount(IEnumerable<Material> materials)
        {
            int count = 0;
            foreach (Material material in materials)
            {
                if (material != null && material.renderQueue > TransparentQueue) count++;
            }

            return count;
        }

        /// <summary>Every active renderer in <paramref name="scene"/>; <paramref name="everything"/> sums their triangles.</summary>
        public static List<BudgetPiece> Collect(Scene scene, out long everything)
        {
            var pieces = new List<BudgetPiece>();
            everything = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!renderer.gameObject.activeInHierarchy) continue;
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (filter == null || filter.sharedMesh == null) continue;
                    long triangles = Triangles(filter.sharedMesh);
                    pieces.Add(new BudgetPiece(renderer.bounds, triangles, Mathf.Max(1, renderer.sharedMaterials.Length),
                        TransparentCount(renderer.sharedMaterials)));
                    everything += triangles;
                }

                // The drones' halos are one particle system wherever the drones fly: counted in every view.
                foreach (ParticleSystemRenderer halos in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    long cards = 2L * halos.GetComponent<ParticleSystem>().main.maxParticles;
                    pieces.Add(new BudgetPiece(Everywhere, cards, 1, TransparentCount(halos.sharedMaterials)));
                    everything += cards;
                }

                // The drones are drawn instanced, one call per set.
                foreach (DroneSwarm swarm in root.GetComponentsInChildren<DroneSwarm>(true))
                {
                    var serialized = new SerializedObject(swarm);
                    var mesh = (Mesh)serialized.FindProperty("_mesh").objectReferenceValue;
                    long triangles = Triangles(mesh) * serialized.FindProperty("_homes").arraySize;
                    SerializedProperty materials = serialized.FindProperty("_materials");
                    var list = new List<Material>();
                    for (int i = 0; i < materials.arraySize; i++) list.Add((Material)materials.GetArrayElementAtIndex(i).objectReferenceValue);
                    pieces.Add(new BudgetPiece(Everywhere, triangles, materials.arraySize, TransparentCount(list)));
                    everything += triangles;
                }
            }

            return pieces;
        }

        /// <summary>
        /// The worst of eight headings from the deck at eye height (each figure is its own worst): what a frustum wider
        /// than both eyes' together (120° × 100°) touches, so whole merged meshes count once any part shows.
        /// </summary>
        public static (long triangles, int draws, int transparent, float yaw) Worst(List<BudgetPiece> pieces)
        {
            var go = new GameObject("BudgetCamera") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.fieldOfView = 100f;
                camera.aspect = Mathf.Tan(60f * Mathf.Deg2Rad) / Mathf.Tan(50f * Mathf.Deg2Rad);
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = 1000f;
                long worstTriangles = 0;
                int worstDraws = 0, worstTransparent = 0;
                float worstYaw = 0f;
                for (float yaw = 0f; yaw < 360f; yaw += 45f)
                {
                    go.transform.SetPositionAndRotation(new Vector3(0f, 1.65f, 0f), Quaternion.Euler(0f, yaw, 0f));
                    Plane[] planes = GeometryUtility.CalculateFrustumPlanes(camera);
                    long triangles = 0;
                    int draws = 0, transparent = 0;
                    foreach (BudgetPiece piece in pieces)
                    {
                        if (!GeometryUtility.TestPlanesAABB(planes, piece.Bounds)) continue;
                        triangles += piece.Triangles;
                        draws += piece.Draws;
                        transparent += piece.Transparent;
                    }

                    if (triangles > worstTriangles) (worstTriangles, worstYaw) = (triangles, yaw);
                    worstDraws = Mathf.Max(worstDraws, draws);
                    worstTransparent = Mathf.Max(worstTransparent, transparent);
                }

                return (worstTriangles, worstDraws, worstTransparent, worstYaw);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>
        /// A UI prefab's cost, all transparent: per canvas, one draw per distinct (material, texture) its visible graphics use
        /// (uGUI batches those that don't overlap; <paramref name="runs"/> is the no-batching bound: each change of material
        /// or texture in hierarchy order); triangles at 2 per quad, 18 per sliced image, 2 per character.
        /// </summary>
        public static (int draws, long triangles) Ui(GameObject prefab, out int runs)
        {
            // A sprite packed in an atlas draws from the atlas: they share one texture (PERF-07, Phase 12).
            var atlases = new List<UnityEngine.U2D.SpriteAtlas>();
            foreach (string guid in AssetDatabase.FindAssets("t:SpriteAtlas"))
            {
                var atlas = AssetDatabase.LoadAssetAtPath<UnityEngine.U2D.SpriteAtlas>(AssetDatabase.GUIDToAssetPath(guid));
                if (atlas != null) atlases.Add(atlas);
            }

            GameObject instance = Object.Instantiate(prefab);
            try
            {
                int draws = 0;
                long triangles = 0;
                runs = 0;
                foreach (Canvas canvas in instance.GetComponentsInChildren<Canvas>(true))
                {
                    var pairs = new HashSet<(Material, Object)>();
                    (Material, Object) last = (null, null);
                    foreach (Graphic graphic in canvas.GetComponentsInChildren<Graphic>(false))
                    {
                        if (!graphic.enabled || graphic is UiHitArea || graphic.color.a <= 0f && !(graphic is TMP_Text)) continue;
                        if (graphic.GetComponentInParent<Canvas>() != canvas) continue; // a nested canvas counts on its own

                        Object texture = graphic.mainTexture;
                        if (graphic is Image sprited && sprited.sprite != null)
                        {
                            foreach (UnityEngine.U2D.SpriteAtlas atlas in atlases)
                            {
                                if (atlas.CanBindTo(sprited.sprite)) texture = atlas;
                            }
                        }

                        (Material, Object) key = (graphic.materialForRendering, texture);
                        pairs.Add(key);
                        if (!key.Equals(last)) runs++;
                        last = key;
                        triangles += graphic is TMP_Text text ? 2L * text.text.Length
                            : graphic is Image image && image.type == Image.Type.Sliced ? 18 : 2;
                    }

                    draws += pairs.Count;
                }

                return (draws, triangles);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
