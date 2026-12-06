# Traps

Simple hazards (GM Core), one file per trap (`trap.*`). See `Code/Data/Schemas/ExplorationData.cs` (TrapData) for the fields.

- `stealthDc` / `noticeProficiency`: the Perception DC to notice it, and the rank needed to notice it at all. Characters who are Searching get a secret check within range. Anyone may notice a trap with no minimum rank.
- `disableSkill` / `disableDc` / `disableProficiency`: Disable a Device. A critical failure sets the trap off.
- `triggerKind`: `enter` (stepping near it) or `interact` (working the lock it guards).
- `attackBonus` *or* `save` + `saveDc`, then `damage`, `damageType` and an optional `conditionId`.

Complex hazards (with their own turns) are not supported yet. Numbers are checked against the Archives of Nethys (GM Core).
