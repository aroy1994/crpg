# Areas

Places the party explores (`area.*`), placed in a scene with an AreaZone (M7).

- `light`: bright, dim or darkness where no LightZone says otherwise. The mine is dark.
- `restAllowed` / `restInterruptChance` (0 to 1) / `interruptEncounters`: one roll per rest. On an interruption, one of the listed encounters (a dormant EncounterMarker in the scene) attacks, and the rest does not complete.
- `minLevel` / `maxLevel`: the level range of side content, for the 4-8 danger warning.
- `restRefusal` (optional, Z-4): the line shown when resting isn't allowed here, for a place where "It isn't safe to rest in…" would read oddly (the chapel infirmary).
- `outdoors` (Z-4): under the open sky. An outdoor area that is bright by day counts as dim light at night (a moonlit night), unless `nightIsDim` is off in `settings.exploration`; lamps and fires (LightZones) still say their own light.
