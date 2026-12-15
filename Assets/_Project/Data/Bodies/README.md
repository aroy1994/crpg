# Hero bodies (`body.model.*`)

BB-5. One file per body the player can pick for their own character in creation. Each names the ancestry it fits,
the character model that plays it (`model`: the slug in `Art/Generated/Characters/meshy-characters.json`) and the
clothes tints on offer (`tints`: `id` is a tint name from that table's `tints`, `color` is what the swatch shows).

- The ID is saved in a build's appearance (`appearance.body`), so never change or reuse one.
- Only generic models belong here: nobody the story names.
- An ancestry with no file here keeps the stand-in presets (`body.slender`, `body.average`, `body.broad`), and so
  does a computer without the model files.
- These models are one painted texture each, with no hair or skin masks, so only the clothes can be tinted.
- After adding or changing a file: rebuild the story scenes and the menu scenes (the models are copied into each
  scene's "Party Figures" library).
- A painted portrait for a body: `Art/Portraits/Painted/portrait.<body id>.png` (`portrait.body.model.carter.png`).
  It replaces the "from your appearance" portrait of every hero in that body.
