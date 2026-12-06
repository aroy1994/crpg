# Afflictions
Poisons, diseases and curses with stages (Player Core, Afflictions), one file per affliction (`affliction.*`). See `Code/Data/Schemas/AfflictionData.cs` for the fields.

- `kind`: poison, disease or curse. A second dose of a poison already at work raises its stage; a second exposure to a disease or curse does nothing.
- `save` and `dc`: the initial save and every later one. A `dc` of 0 means the caster's spell DC (afflictions only spells cause).
- `onset` (optional): time before stage 1 takes hold. `maximumDuration` (optional): it ends this long after the onset.
- `virulent`: two successful saves in a row to drop a stage; a critical success drops only one.
- `stages`: each has an `interval` ("1 round", "10 minutes", "1d4 hours", "1 day"), optional `damage` (+ `damageType`, default poison) and `conditions` ({ "id", "value" }), or `dead: true`. Conditions with no ending of their own (clumsy, off-guard, fatigued, sickened...) last as long as the stage; others keep their normal duration.

Items (`affliction` on a poison), creature Strikes (`strikes[].affliction`), traps (`affliction`) and spells (`effect.affliction`) point at these by ID. Numbers are checked against the Archives of Nethys (Remaster: Player Core, GM Core, Player Core 2, Monster Core); descriptions are our own words.
