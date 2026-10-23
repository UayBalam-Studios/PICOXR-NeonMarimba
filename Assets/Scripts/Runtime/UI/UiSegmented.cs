using System;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// A group of option cards (UI-11: sizes, labels, mallets, keys, scales, reactivity, handedness) or the Options rail
    /// tabs; exactly one is selected. Pressing one selects it and raises <see cref="Changed"/> with its index.
    /// </summary>
    public sealed class UiSegmented : MonoBehaviour
    {
        [SerializeField] UiButton[] _segments = Array.Empty<UiButton>();

        public event Action<int> Changed;

        public int Selected { get; private set; } = -1;

        public int Count => _segments.Length;

        void Awake()
        {
            for (int i = 0; i < _segments.Length; i++)
            {
                int index = i; // listeners are added once, at boot
                _segments[i].onClick.AddListener(() => Select(index, true));
            }
        }

        /// <summary>Shows segment <paramref name="index"/> selected; raises Changed only when <paramref name="notify"/>.</summary>
        public void Select(int index, bool notify)
        {
            Selected = index;
            for (int i = 0; i < _segments.Length; i++) _segments[i].Visual.Selected = i == index;
            if (notify) Changed?.Invoke(index);
        }
    }
}
