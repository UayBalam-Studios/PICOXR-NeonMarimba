using System;
using UayBalam.NeonMarimba.Core;
using UayBalam.NeonMarimba.Scenarios.Common;
using UnityEngine;

namespace UayBalam.NeonMarimba.UI
{
    /// <summary>
    /// Choose a world (UI-04, mockup "World select"), opened from Pause › Choose world: one card per shipping world (built
    /// by the setup from the catalog; Selva Lacandona alone in v1) with a NOW tag and outline on the current world, and
    /// Close. Selecting a card switches worlds (GM-25) and closes the panel; selecting the current one just closes it.
    /// Worlds whose scenes aren't in the build are disabled. The instrument stays playable while it's open.
    /// </summary>
    public sealed class ScenarioSelectPanelView : PanelView
    {
        [Tooltip("One card per shipping world.")]
        [SerializeField] UiButton[] _tiles = Array.Empty<UiButton>();

        [Tooltip("Each card's ScenarioId.")]
        [SerializeField] int[] _worlds = Array.Empty<int>();

        [SerializeField] GameObject[] _nowTags = Array.Empty<GameObject>();
        [SerializeField] UiButton _close;

        ScenarioService _scenarios;
        PanelRouter _router;

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < _tiles.Length; i++)
            {
                var id = (ScenarioId)_worlds[i]; // listeners are added once, at boot
                _tiles[i].onClick.AddListener(() => OnTile(id));
            }

            _close.onClick.AddListener(OnClose);
        }

        void Start()
        {
            GameServices.Registry.TryGet(out _scenarios);
            GameServices.Registry.TryGet(out _router);
        }

        protected override void OnShown()
        {
            ScenarioDefinition current = _scenarios != null ? _scenarios.Current : null;
            for (int i = 0; i < _tiles.Length; i++)
            {
                var id = (ScenarioId)_worlds[i];
                bool now = current != null && current.Id == id;
                _nowTags[i].SetActive(now);
                _tiles[i].Visual.Selected = now;
                _tiles[i].interactable = _scenarios != null && _scenarios.IsAvailable(id);
            }
        }

        void OnTile(ScenarioId id)
        {
            ScenarioDefinition current = _scenarios != null ? _scenarios.Current : null;
            if (current == null || current.Id != id) _scenarios?.SwitchTo(id);
            _router?.CloseSelect();
        }

        void OnClose() => _router?.CloseSelect();
    }
}
