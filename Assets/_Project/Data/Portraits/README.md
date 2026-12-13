# Portraits (`portrait.*`)

V-2. One file per person with a painted portrait: the speaker names they use in dialogue, their individual or
companion ID, a background color (their faction's, from `docs/world/heraldry-and-symbols.md`) and the figure to
render (a Polytope outfit or exact parts, cloth/trim/metal/hair/skin colors, and scale).

**CRPG > Art > Render Portraits** builds each figure in a small studio scene and writes
`Art/Portraits/Resources/Portraits/<id>.png` (head and shoulders, three-quarter view, painted shader, a warm key
light). Run it again after changing a figure. The game finds a portrait by its ID (companion builds name theirs in
`portrait`) or, in dialogue, by the speaker's name.
