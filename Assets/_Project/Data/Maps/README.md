# Maps

One file per scene (`map.*`): the map the M key shows there, and where quest objectives are (BB-6).

**Hand-written:** `scene`, `style`, `objectives`, and optionally `image`, `noMapText` and `fixedBounds`.

- `style`: `render` (a top-down picture of the scene, drawn as ink on parchment), `plan` (a floor plan from the NavMesh: mine levels) or `none` (no picture; the map screen shows `noMapText`, or "There is no map of this place.").
- `objectives`: which spot each quest objective is at: `quest`, `objective` (its ID in the quest file), optionally `stage`, and `target`, the ID of a place, point or exit **in this file**. An objective can have several links (any of them will do), and can be linked in another scene's map: the marker then points at the way out that leads there.
- `fixedBounds`: true keeps `bounds` as written instead of measuring the scene.

**Baked (don't edit by hand):** `bounds`, `places`, `points`, `exits`. Run **CRPG > Bake Maps** after a scene is rebuilt (batch mode: `-executeMethod Crpg.Editor.MapBaker.BakeAllFromCommandLine`, with a graphics device). The bake also writes each picture to `Assets/_Project/Art/Maps/Resources/Maps/<id>.png` and a report to `Logs/map-bake.txt`, which lists any `UNRESOLVED` objective link.

- `places` are the scene's hover names (`place.thorne-manor`); they are written on the map.
- `points` are not drawn, only pointed at: people and other things to click (`person.captain-hale`, `merchant.…`, `camp.…`), encounters (their own `encounter.*` ID), story triggers (`trigger.` plus the Yarn node in lower case), arrival points (`spawn.…`) and stage markers (`marker.…`).
- `exits` are the ways to other scenes (`exit.chapel-door`) with the scene each leads to.

IDs come from the names in the scene, so renaming a place or person in a scene builder changes its ID here: bake, then fix any link the report lists.

The look of the pictures is set in one place: `MapInkStyle` in `Code/Game/Maps/MapInk.cs`.
