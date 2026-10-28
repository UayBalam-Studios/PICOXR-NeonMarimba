using System.IO;
using NUnit.Framework;
using UayBalam.NeonMarimba.Editor.Art;
using UnityEngine;
using Layout = UayBalam.NeonMarimba.Scenarios.Pakal.PakalLayout;

namespace UayBalam.NeonMarimba.Tests
{
    /// <summary>
    /// Tumba de Pakal's layout (GM-30, Phase 14): the reference standalone's LAYOUT with z flipped to Unity's forward, the
    /// comfort radius kept clear, and ArtSource/pakal_layout.json current for the Blender kit.
    /// </summary>
    public class PakalLayoutTests
    {
        [Test]
        public void StandaloneLayout_ZFlipped()
        {
            // crypt.js: lid pivot (0, 2.15, −10.6), mask (0, 9, −13.8), sarcophagus z −8, near wall 8 and far wall −21,
            // G1 (−6.9, ·, −1.5), G9 (0, 3.75, 6.9), stairway z 8.3 → 27, bust (4.15, −1.0).
            Assert.AreEqual(new Vector3(0f, 2.15f, 10.6f), Layout.LidPivot);
            Assert.AreEqual(new Vector3(0f, 9f, 13.8f), Layout.MaskPosition);
            Assert.AreEqual(8f, Layout.SarcophagusZ);
            Assert.AreEqual(-8f, Layout.BackZ);
            Assert.AreEqual(21f, Layout.FrontZ);
            Assert.AreEqual(new Vector3(-6.9f, Layout.Floor, 1.5f), Layout.Lord(0));
            Assert.AreEqual(new Vector3(6.9f, Layout.Floor, 15f), Layout.Lord(7));
            Assert.AreEqual(new Vector3(0f, 3.75f, -6.9f), Layout.Lord(8), "G9 over the door behind the player");
            Assert.AreEqual(-8.3f, Layout.StairZ0);
            Assert.AreEqual(-27f, Layout.StairZ1);
            Assert.AreEqual(new Vector3(4.15f, Layout.Floor, 1f), Layout.BustPosition);
            Assert.AreEqual(12f, Layout.CapstoneHeight, 1e-5f, "ten courses of 0.75 m over the 4.5 m walls");
            Assert.AreEqual(1f, Layout.CapstoneHalfWidth, 1e-5f);
        }

        [Test]
        public void Lid_RisesTowardTheMask()
        {
            Vector3 far = Layout.LidPivot + Layout.LidRotation * new Vector3(0f, 0f, Layout.LidLength);
            Assert.Greater(far.y, 7f, "68° up: its bird end near y 7.15");
            Assert.Greater(far.z, Layout.LidPivot.z, "it leans away from the player");
            Assert.Less(Vector3.Dot(Layout.LidRotation * Vector3.up, Vector3.forward), 0f, "its carved face looks back at the player");
        }

        [Test]
        public void Lords_FaceTheMiddle_InChannelOrder()
        {
            Assert.AreEqual(Layout.LordCount, Layout.LordChannels.Length);
            Assert.AreEqual(Layout.LordCount, Layout.LordColors.Length);
            CollectionAssert.AreEqual(new[] { "band:low", "band:lowmid", "band:mid", "band:presence", "band:brilliance", "band:click" },
                new[] { Layout.LordChannels[0], Layout.LordChannels[1], Layout.LordChannels[2], Layout.LordChannels[3], Layout.LordChannels[4],
                    Layout.LordChannels[5] }, "G1–G6: the six bands, low to click");
            for (int k = 0; k < Layout.LordCount; k++)
            {
                Vector3 facing = Quaternion.Euler(0f, Layout.LordYaw(k), 0f) * Vector3.forward;
                Vector3 toMiddle = new Vector3(-Layout.Lord(k).x, 0f, k == 8 ? 1f : 0f).normalized;
                Assert.Greater(Vector3.Dot(facing, toMiddle), 0.99f, $"G{k + 1} faces the middle");
            }
        }

        [Test]
        public void MovingElements_OutsideTheStillRadius()
        {
            // What Phase 16 moves: the mask's float, the bust's scan ring, the scanner on the scaffold, the cinnabar's scan
            // bar and the motes over the sarcophagus (XR-06: nothing within 2.5 m moves).
            Vector3 head = new Vector3(0f, 1.6f, 0f);
            float Horizontal(Vector3 p) => new Vector2(p.x - head.x, p.z - head.z).magnitude;
            Assert.Greater(Horizontal(Layout.MaskPosition), Layout.StillRadius);
            Assert.Greater(Horizontal(Layout.BustPosition), Layout.StillRadius);
            Assert.Greater(Horizontal(new Vector3(Layout.ScaffoldX.y, 0f, Layout.ScaffoldZ.x)), Layout.StillRadius);
            Assert.Greater(Layout.SarcophagusZ - Layout.Box.y, Layout.StillRadius);
            Assert.Greater(Horizontal(Layout.ConsolePosition), Layout.StillRadius);
        }

        [Test]
        public void LayoutJson_UpToDate()
        {
            Assert.IsTrue(File.Exists(PakalLayoutExport.Path), "run Phase 14's setup");
            Assert.AreEqual(PakalLayoutExport.Json(), File.ReadAllText(PakalLayoutExport.Path).Replace("\r\n", "\n"),
                "ArtSource/pakal_layout.json is stale: run Tools/NeonMarimba/Setup/Phase 14");
        }
    }
}
