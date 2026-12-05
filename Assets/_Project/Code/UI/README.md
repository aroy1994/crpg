# UI
User interface code.
Assembly: `Crpg.UI` (uses Crpg.Rules, Crpg.Data, Crpg.Game, Crpg.Unity, Input System).

- `Combat/`: the M2 combat HUD (IMGUI).
- `Common/`: UI Toolkit helpers (`UiKit`, `Names`, `HoverTip`) and the compact character sheet used in several places.
- `Menu/`, `Creation/`: the main menu and character creation scenes. `CreationView` is also the respec screen.
- `Party/`: the play-scene windows: character sheet (C), inventory (I), stash, merchant, loot, level-up; drag and drop.

UI Toolkit screens build their layout in code; styles live in `Assets/_Project/UI/Styles/crpg.uss`, which the theme
`UI/Settings/CrpgRuntimeTheme.tss` imports, so every panel using `CrpgPanelSettings` gets them. Runtime UI Toolkit has
no tooltips of its own: use `HoverTip`. Register a "pointer over UI" check with `UiPointer` so clicks on panels don't
reach the map.
