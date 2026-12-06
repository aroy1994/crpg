# Encounters
Content data assets for Encounters (4-8): a fight's creatures, threat and whether it scales with the party. Every item has a permanent unique ID; never change or reuse one.

Each entry in `creatures` may set `side`: `enemy` (the default), `ally` (fights beside the party on its own AI turns) or `neutral` (stays out of the fight). Only enemies count toward the XP budget, are scaled, feel the difficulty setting, and give XP. An encounter needs at least one enemy.
