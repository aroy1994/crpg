# Unity
MonoBehaviours, scene glue, camera, input. Connects Unity to the plain C# systems; keep game logic out of here.
Assembly: `Crpg.Unity` (uses Crpg.Rules, Crpg.Data, Crpg.Game, Input System).

- `Session/GameSession`: the party for this play session, kept across scene loads (saves replace it later).
- `Characters/`: appearance presets on the placeholder figure, and portraits (placeholders and player image files).
- `Interface/UiPointer`: lets each UI say when the mouse is over it.
- `World/Interactable`: clickable world objects (stash chest, merchant).
