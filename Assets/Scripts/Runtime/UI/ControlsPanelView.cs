using UayBalam.NeonMarimba.Core;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// The Controls panel beside the pause menu (UI-05): one row per action with its control chip. The next / previous
    /// world row shows only when more than one world ships.
    /// </summary>
    public sealed class ControlsPanelView : MonoBehaviour
    {
        [SerializeField] GameObject _worldRow;

        void Start()
        {
            bool worlds = GameServices.Registry.TryGet(out GameFlow flow) && flow.OffersWorldSelect;
            _worldRow.SetActive(worlds);
        }
    }
}
