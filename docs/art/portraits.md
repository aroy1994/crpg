# Portraits: dropping in painted ones

X-2 (Batch 7). Every person who speaks has a portrait, rendered in the editor from their in-game figure
(**CRPG > Art > Render Portraits**, which also redraws the contact sheet `docs/screenshots/X-2-1.jpg`).

## Replacing one with a painted portrait

1. Paint or generate the picture: head and shoulders, three-quarter view, **3:4 portrait shape**. The rendered ones
   are 192 x 256; 768 x 1024 is a good size to paint at. Keep the hand-painted, moody look and the colours in the
   table below.
2. Save it as PNG or JPG, named **exactly** as in the "File name" column, in
   `Assets/_Project/Art/Portraits/Painted/`.
3. That's all: the game uses it everywhere instead of the rendered one (dialogue, the party bar, the sheet). The editor
   updates its list when the folder changes (or use **CRPG > Art > Refresh Painted Portraits**).

Delete the file to go back to the rendered portrait. Keep each under about 300 KB: Git LFS is nearly full
(`docs/storage.md`).

## Every portrait

| Person | File name | Speaker names in dialogue | Look (for the painter) |
|---|---|---|---|
| Baron Harwick | `portrait.harwick.png` (or `.jpg`) | Baron Harwick, Harwick | Baron Harwick in his boar's ochre and brown. Man, clothes #C89B3C, trim #5A3A22, hair #6A5A4A, skin #C49272. |
| Bishop Anselm | `portrait.anselm.png` (or `.jpg`) | Bishop Anselm, Anselm | The Bishop in undyed white with the gold Ray. Man, clothes #F2EFE6, trim #C9A227, hair #8C8780, skin #D8B09A. |
| Brother Kell | `portrait.brother-kell.png` (or `.jpg`) | Brother Kell, Kell | Brother Kell, Father Tobin's young assistant, in a novice's plain robe. Man, clothes #A89E8A, trim #C9A227, hair #B07A3A, skin #F0C8A8. |
| Brother Osgood | `portrait.brother-osgood.png` (or `.jpg`) | Brother Osgood, Osgood | Brother Osgood, the Bishop's steward, in undyed white with gold. Man, clothes #E8E2D0, trim #C9A227, hair #3A2E24, skin #E0B898. |
| Brunna Ironvein | `portrait.brunna-ironvein.png` (or `.jpg`) | Brunna, Brunna Ironvein | Brunna in Compact grey and black, her red hair tied back. Woman, dwarf (shorter, broader), clothes #4A4C4B, trim #1B1B1B, hair #8A3B1E, skin #D2A07E. |
| Captain Edwin Harrow | `portrait.edwin-harrow.png` (or `.jpg`) | Captain Harrow, Captain Edwin Harrow, Harrow | Harrow, grey now, in Blackwood black and red. Man, clothes #151515, trim #C0C4C8, hair #8A8580, skin #C8A08A. |
| Captain Hale | `portrait.captain-hale.png` (or `.jpg`) | Captain Hale, Hale | Captain Hale in Grey Company steel. Man, clothes #5E6166, trim #E8E4D8, hair #3A2A1C, skin #B98A6A. |
| Dace Hollin | `portrait.dace-hollin.png` (or `.jpg`) | Dace Hollin, Dace | Dace Hollin, a young miner of the deep crew. Man, clothes #4E4A44, trim #7D7F7D, hair #9A6A3A, skin #D8A884. |
| Elsa Reed | `portrait.elsa-reed.png` (or `.jpg`) | Elsa Reed, Elsa | Elsa Reed, old and white-haired, in hedge-witch green. Woman, clothes #4A5A2E, trim #6B4A2A, hair #DCD8D0, skin #E6C2A8. |
| Factor Lucan Teague | `portrait.lucan-teague.png` (or `.jpg`) | Factor Teague, Factor Lucan Teague, Teague | Factor Lucan Teague, an older, sober banker in dark Fennimore purple. Man, clothes #3A2540, trim #C9A227, hair #8A8580, skin #9C6E52. |
| Father Tobin | `portrait.father-tobin.png` (or `.jpg`) | Father Tobin, Tobin | Father Tobin in the Church's undyed white with a gold stole. Man, clothes #E8E2D0, trim #C9A227, hair #6E6A64, skin #D8AC90. |
| Foreman Jory Coombs | `portrait.jory-coombs.png` (or `.jpg`) | Foreman Jory Coombs, Foreman Coombs, Coombs | Foreman Jory Coombs in dusty work clothes. Man, clothes #5A4A36, trim #7D7F7D, hair #4A3A2C, skin #C08E6E. |
| Gerta Stone | `portrait.gerta-stone.png` (or `.jpg`) | Gerta Stone, Gerta | Gerta Stone, a grey-haired dwarf widow in mourning. Woman, dwarf (shorter, broader), clothes #3A3A3A, trim #7D7F7D, hair #8A8A86, skin #D0A080. |
| Gil Haddow | `portrait.gil-haddow.png` (or `.jpg`) | Gil Haddow, Gil | Gil Haddow, a miner who saw the powder carts. Man, clothes #5A5246, trim #3A3632, hair #2A2420, skin #A87858. |
| Goodwife Agna Pike | `portrait.agna-pike.png` (or `.jpg`) | Goodwife Agna Pike, Goodwife Pike, Agna Pike | Goodwife Agna Pike, herbalist and midwife, greying at the temples. Woman, clothes #4F5E3A, trim #8A6A3A, hair #7A7068, skin #D9A988. |
| Hester Coombs | `portrait.hester-coombs.png` (or `.jpg`) | Hester Coombs, Hester | Hester Coombs, the foreman's widow, in dark mourning. Woman, clothes #3A3A40, trim #5A5A60, hair #5A3A22, skin #E0B494. |
| Hettie Larch | `portrait.hettie-larch.png` (or `.jpg`) | Hettie Larch, Hettie | Hettie Larch, the laundress who hears everything. Woman, clothes #8A7A62, trim #5A4A3A, hair #6B4A2A, skin #E2B89A. |
| Inquisitor Rook | `portrait.matthias-rook.png` (or `.jpg`) | Inquisitor Rook, Rook | Inquisitor Rook in Ashen grey bordered in red. Man, clothes #6B6B70, trim #7A1414, hair #1E1A17, skin #C89A7E. |
| Jem Tarrow | `portrait.jem-tarrow.png` (or `.jpg`) | Jem Tarrow, Tarrow | Jem Tarrow, a Diggings pawnbroker with a fence's eye. Man, clothes #3A3430, trim #6B5A2A, hair #2A221C, skin #B8866A. |
| Lady Elinor Thorne | `portrait.elinor-thorne.png` (or `.jpg`) | Lady Thorne, Lady Elinor Thorne | Lady Thorne in Thorne green and white, brass at the collar. Woman, clothes #2F5233, trim #E8E4D8, hair #3B2716, skin #E0B496. |
| Magister Aurelian Vance | `portrait.aurelian-vance.png` (or `.jpg`) | Vance, Magister Aurelian Vance, Magister Vance | Vance in Collegium blue with a silver-trimmed cape. Man, clothes #1F2E4F, trim #C0C4C8, hair #2A1D14, skin #D6AA8A. |
| Master Ludo Brack | `portrait.ludo-brack.png` (or `.jpg`) | Master Brack, Master Ludo Brack, Ludo Brack | The assayer in a work apron, ink on his cuffs. Man, clothes #6B5A44, trim #3E342A, hair #4A3A2A, skin #DDB094. |
| Master Osric Penn | `portrait.osric-penn.png` (or `.jpg`) | Osric Penn, Master Penn, Master Osric Penn, Penn | Penn in House Fennimore's purple, a gold chain of office. Man, clothes #4B2A57, trim #C9A227, hair #2A1E16, skin #E2BA9C. |
| Nab Fletch | `portrait.nab-fletch.png` (or `.jpg`) | Fletch, Nab Fletch | Nab Fletch, a Hollow Banner man in a faded coat. Man, clothes #4B4136, trim #7A2E26, hair #6A3A1E, skin #C8987A. |
| Old Hamm | `portrait.old-hamm.png` (or `.jpg`) | Old Hamm, Hamm | Old Hamm, a retired miner with a white beard. Man, clothes #5A5246, trim #7D7F7D, hair #D8D4CC, skin #C49878. |
| Pip Coombs | `portrait.pip-coombs.png` (or `.jpg`) | Pip Coombs, Pip | Pip Coombs, the foreman's young son. Man, child, clothes #6A5A44, trim #4A3A2A, hair #5A3A22, skin #ECC4A4. |
| Pratt | `portrait.pratt.png` (or `.jpg`) | Pratt | Pratt of Pratt's Supply, a clean-shaven trader. Man, clothes #7A6A52, trim #4A3A2A, hair #8A6A4A, skin #D4A482. |
| Sergeant Ada Moss | `portrait.ada-moss.png` (or `.jpg`) | Sergeant Ada Moss, Sergeant Moss, Moss | Sergeant Ada Moss, captain of Lady Thorne's guard. Woman, clothes #2F5233, trim #E8E4D8, hair #3A2A1C, skin #C49474. |
| Sergeant Bea Holloway | `portrait.bea-holloway.png` (or `.jpg`) | Sergeant Bea Holloway, Holloway, Bea | Sergeant Bea Holloway in a Hollow Banner's faded coat. Woman, clothes #4B4136, trim #7A2E26, hair #8A5A2A, skin #D8A888. |
| Sergeant Mags Vettel | `portrait.mags-vettel.png` (or `.jpg`) | Sergeant Vettel, Mags Vettel, Sergeant Mags Vettel | Vettel in a Hollow Banner's faded coat over old mail. Woman, clothes #6E2A22, trim #4B4540, hair #2B211A, skin #C4967A. |
| Sir Garrick Vane | `portrait.garrick-vane.png` (or `.jpg`) | Sir Garrick, Sir Garrick Vane | Sir Garrick in Blackwood black with silver and a red border. Man, clothes #151515, trim #C0C4C8, hair #2A2522, skin #D0A286. |
| Tobs | `portrait.tobias-underhill.png` (or `.jpg`) | Tobs, Tobias Underhill | Tobs in a faded Hollow Banner coat he hasn't quite thrown away. Man, halfling height, clothes #5A4632, trim #6E2A22, hair #7A4A22, skin #D9AE8C. |
| Townsperson | `portrait.townsfolk.png` (or `.jpg`) | Townsperson, Runner, Compact Digger | A Silverdell townsperson (anyone without their own portrait). Man, clothes #6A6050, trim #4A4036, hair #4A3A2A, skin #C8A080. |
| Will Thatcher | `portrait.will-thatcher.png` (or `.jpg`) | Will Thatcher, Will | Will Thatcher, a Silverdell townsman. Man, clothes #6A5A3E, trim #4A3A2A, hair #7A5030, skin #D2A07E. |
| Wren Ashby | `portrait.wren-ashby.png` (or `.jpg`) | Wren, Wren Ashby | Wren in Grey Company grey with the white stripe, her old cape over her shoulders. Woman, clothes #5E6166, trim #E8E4D8, hair #6B2E17, skin #C99A7A. |

The player's own portrait comes from character creation (a chosen portrait, one rendered from their look, or their
own picture file), so it isn't in this list.
