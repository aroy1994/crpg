# Audio needs (U-6, checked in W-2)

Every sound in the game is a data cue (`Assets/_Project/Data/Audio/audio.*.json`) with a list of clip paths. A cue with no clips is silent, never an error. To fill a gap, import a free pack and then do one of these:
- list its clips in the cue's `clips`;
- or ask Claude to wire it.

Then run **CRPG > Audio > Build Audio Library**. Volumes go through the mixer groups in `Assets/Resources/Audio/GameMixer.mixer` (Master, Music, Effects, Voice, Ambient), which the Options sliders drive.

## Filled (from the owner's imports)
| Cue | Clips |
|---|---|
| `audio.music.town-day` | Fantasy Tavern: The Journey Home, Traveler's Tale (they play in turn) |
| `audio.music.town-dusk` | Fantasy Tavern: Hymn of the Old War (also the chapel) |
| `audio.music.lucky-strike` | Fantasy Tavern: Reveler's Dance; FREE Adventure: tavern loop |
| `audio.music.title` | Fantasy Tavern: Song of Heroes |
| `audio.music.mine` | FREE Adventure: dungeon forest unsettling loop |
| `audio.music.combat` | FREE Adventure: heroic fight theme |
| `audio.music.combat-severe` | FREE Adventure: dramatic fight situation |
| `audio.music.victory` | FREE Adventure: heroic build up |

**W-2 check (2026-12-13):** all 10 tracks in the two packs were reviewed (the adventure pack has each one twice, as .ogg and .wav). Nothing else in them fits the Breach or the dreams. Both packs are warm tavern tunes or heroic adventure cues, and their only uneasy loop already plays in the mine. Reusing it for the Breach would lose the change of mood when the party goes deeper, so the Breach stays silent until a darker track arrives. `MusicSceneTests` (PlayMode) checks the music changes by place, time of day and fight, always through the mixer's Music group. It also checks that each Options slider moves only its own mixer volume.

## Still silent (needs a free pack)
| Cue | What it should sound like |
|---|---|
| `audio.music.breach` | Slow, cold, wordless: low drones, distant bells. The Elder Age under the mine. **Most needed:** the Breach, the first release's last place, is silent outside its fights. |
| `audio.music.dream` | Soft and unsettling: music box or glass harmonica, reversed swells. |
| `audio.ambience.town` | Market murmur, a smithy, carts and birds by day. |
| `audio.ambience.tavern` | Crowd chatter, mugs, a fire. |
| `audio.ambience.chapel` | Stone room tone, a faint choir or wind. |
| `audio.ambience.mine` | Drips, creaking timbers, far-off picks. |
| `audio.ambience.breach` | Deep hum, a cold wind with no source. |
| `audio.ambience.road` | Wind in grass, birds, a stream. |
| `audio.sfx.weapon-hit`, `audio.sfx.weapon-critical`, `audio.sfx.weapon-miss` | Sword and blunt impacts, a heavier crunch for criticals, swooshes for misses. |
| `audio.sfx.shield-block` | Metal on wood. |
| `audio.sfx.bow-shot` | A bow release and arrow whoosh. |
| `audio.sfx.spell-cast` | A short rising shimmer. |
| `audio.sfx.spell-*` (acid, cold, electricity, fire, force, mental, poison, sonic, vitality, void) | One impact each. |
| `audio.sfx.heal` | A soft warm chime. |
| `audio.sfx.body-fall` | A body and armor hitting the ground. |
| `audio.sfx.coins` | A coin purse jingle (plays when money changes). |
| `audio.sfx.ui-click` | A quiet wooden or paper click (every button). |
| `audio.sfx.door` | A heavy door (plays on every scene change). |
| `audio.sfx.mark-whisper` | A breathy, cold whisper with no words (when the Mark rises). |

Good free sources to try (check each licence allows shipping in a game): the Unity Asset Store free audio packs, Kenney's audio packs (CC0), and OpenGameArt (CC0 or CC-BY with credit).
