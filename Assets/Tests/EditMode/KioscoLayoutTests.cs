using System.IO;
using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Art;
using UnityEngine;
using Layout = UayBalam.NeonMarimba.Scenarios.Kiosco.KioscoLayout;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// Kiosco de Jovel's layout (GM-35, the feature's first part): the reference standalone's LAYOUT with z flipped to
    /// Unity's forward, the garland's twelve flowers in chromatic order (GM-19), the comfort radius kept clear, and
    /// ArtSource/kiosco_layout.json current for the Blender kit.
    /// </summary>
    public class KioscoLayoutTests
    {
        [Test]
        public void StandaloneLayout_ZFlipped()
        {
            // plaza.js: the cathedral's façade at z −44, the balloons at (−9.2, ·, −13.2), the stalls at x 27.4, the plaza floor
            // 4.3 m below the deck; the castillo (plaza.js's (19, −4.3, −20)) centred on its diagonal walk since the
            // visual-quality pass.
            Assert.AreEqual(44f, Layout.CathedralZ, "the cathedral straight ahead");
            Assert.AreEqual(new Vector3(19.5f, -4.3f, 19.5f), Layout.CastilloBase);
            Assert.AreEqual(new Vector3(-9.2f, -4.3f, 13.2f), Layout.Balloons);
            Assert.AreEqual(-4.3f, Layout.Floor);
            Assert.AreEqual(Layout.Floor, Layout.CastilloBase.y);
        }

        [Test]
        public void Castillo_FrontRight_FacingTheKiosk()
        {
            float azimuth = Mathf.Atan2(Layout.CastilloBase.x, Layout.CastilloBase.z) * Mathf.Rad2Deg;
            Assert.That(azimuth, Is.InRange(35f, 55f), "through the bandstand's front-right face");
            Vector3 front = Quaternion.Euler(0f, Layout.CastilloYaw, 0f) * Vector3.forward;
            Vector3 toKiosk = new Vector3(-Layout.CastilloBase.x, 0f, -Layout.CastilloBase.z).normalized;
            Assert.Greater(Vector3.Dot(front, toKiosk), 0.999f, "its wheels face the bandstand");
        }

        [Test]
        public void Castillos_OneOnEachDiagonalWalk_Centred()
        {
            // The diagonal walks run along |x| = |z|: each castillo stands on its centreline, one per walk, all the same
            // distance out, beyond the still radius.
            var all = new System.Collections.Generic.List<Vector3>(Layout.CastilloOthers) { Layout.CastilloBase };
            Assert.AreEqual(4, all.Count);
            var quadrants = new System.Collections.Generic.HashSet<(int, int)>();
            foreach (Vector3 c in all)
            {
                Assert.AreEqual(Mathf.Abs(c.x), Mathf.Abs(c.z), 1e-4f, $"{c}: on its walk's centreline");
                Assert.AreEqual(Layout.Floor, c.y);
                Assert.AreEqual(new Vector2(Layout.CastilloBase.x, Layout.CastilloBase.z).magnitude, new Vector2(c.x, c.z).magnitude, 1e-4f);
                Assert.Greater(new Vector2(c.x, c.z).magnitude, Layout.StillRadius);
                quadrants.Add((System.Math.Sign(c.x), System.Math.Sign(c.z)));
            }

            Assert.AreEqual(4, quadrants.Count, "one on each walk");
        }

        [Test]
        public void Garland_TwelveFlowers_CToBLeftToRight()
        {
            float previous = float.NegativeInfinity;
            for (int pc = 0; pc < Layout.FlowerCount; pc++)
            {
                Vector3 flower = Layout.Flower(pc);
                Assert.Greater(flower.x, previous, $"pitch class {pc} right of {pc - 1} (GM-19)");
                previous = flower.x;
                Assert.Greater(flower.z, 0f, "over the bandstand's front half");
                Assert.AreEqual(Layout.GarlandHeight, flower.y, 1e-5f);
                float radius = new Vector2(flower.x, flower.z).magnitude;
                Assert.Less(radius, Layout.ColumnRadius, "inside the eave beam");
                Assert.Greater(radius, Layout.RailRadius - 1f, "out at the bandstand's rim");
            }

            Assert.AreEqual(-Layout.Flower(0).x, Layout.Flower(Layout.FlowerCount - 1).x, 1e-4f, "symmetric about the cathedral's axis");
        }

        [Test]
        public void Octagon_ColumnsAtTheCorners_FaceZeroStraightAhead()
        {
            for (int k = 0; k < 8; k++)
            {
                Vector3 column = Layout.Column(k);
                Assert.AreEqual(Layout.ColumnRadius, new Vector2(column.x, column.z).magnitude, 1e-4f);
            }

            Assert.AreEqual(0f, Layout.FaceAzimuth(0), "the front face looks at the cathedral, between two columns");
            Assert.AreEqual(22.5f, Layout.ColumnAzimuth(0));
            Vector3 front = Layout.AtAzimuth(0f, 10f, 0f);
            Assert.AreEqual(0f, front.x, 1e-5f);
            Assert.AreEqual(10f, front.z, 1e-5f, "azimuth 0 is +Z, the player's forward");
            Assert.Greater(Layout.AtAzimuth(90f, 10f, 0f).x, 9.99f, "positive azimuth is the player's right");
        }

        [Test]
        public void MovingElements_OutsideTheStillRadius()
        {
            // XR-06: what moves (the flowers bloom, the castillo's wheels spin, the globos rise) stays out of the still radius.
            for (int pc = 0; pc < Layout.FlowerCount; pc++)
                Assert.Greater(new Vector2(Layout.Flower(pc).x, Layout.Flower(pc).z).magnitude, Layout.StillRadius);
            Assert.Greater(new Vector2(Layout.CastilloBase.x, Layout.CastilloBase.z).magnitude, Layout.StillRadius);
            Assert.Greater(Layout.ChandelierHeight - 1.8f, 1f, "the chandelier hangs well above the player's head");
        }

        [Test]
        public void LayoutJson_UpToDate()
        {
            Assert.IsTrue(File.Exists(KioscoLayoutExport.Path), "run the Kiosco setup");
            Assert.AreEqual(KioscoLayoutExport.Json(), File.ReadAllText(KioscoLayoutExport.Path).Replace("\r\n", "\n"),
                "ArtSource/kiosco_layout.json is stale: run Tools/NeonMarimba/Setup/Kiosco - The third world");
        }
    }
}
