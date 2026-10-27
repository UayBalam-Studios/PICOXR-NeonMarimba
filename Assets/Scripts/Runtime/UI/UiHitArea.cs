using UnityEngine;
using UnityEngine.UI;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// An invisible raycast target (UI-01): widens a small control's poke and ray target to the minimum size without
    /// drawing anything. A child of the control, so its events reach the control.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiHitArea : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear();
    }
}
