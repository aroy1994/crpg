# Audio needs (U-6, checked in W-2, filled in BB-3)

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

## BB-3 (2026-12-14): every cue filled
Nothing is silent now. `Assets/_Project/Audio/silent-cues.json` is the list of cues that are silent on purpose (empty today); `SoundTests` fails if a cue has no clips and isn't on it.

All the new files are our own processed copies under `Assets/_Project/Audio/Processed/` (142 Ogg Vorbis files, 6.2 MB), built by `Tools/Audio/process_audio.py` from `Tools/Audio/manifest.json`. The sources are CC0 packs that stay outside the repository (`docs/third-party-assets.md` lists each one). **The sounds were chosen and layered without anyone listening to them** (the script can measure, not hear), so every cue below wants an ear in the game; change a cue by editing its manifest entry or its `clips`.

Effects with more than one clip play a random one (never the same twice running) at a pitch within 5 % of true (`pitchVariation` in the cue; one-off chimes such as level up are left at true pitch).

| Cue | Clips | Made from | Loudness measured, LUFS |
|---|---|---|---|
| `audio.ambience.breach` | 1 | script-made tones, script-made noise | -24.1 (target -24) |
| `audio.ambience.chapel` | 1 | script-made noise, yd-dungeon-ambience | -24.1 (target -24) |
| `audio.ambience.mine` | 1 | yd-dungeon-ambience, rubberduck-100-sfx, kenney-rpg-audio, kenney-impact-sounds | -24.1 (target -24) |
| `audio.ambience.road` | 1 | tinyworlds-forest-ambience, script-made noise, pro-sensory-river | -24.2 (target -24) |
| `audio.ambience.tavern` | 1 | pagdev-fireplace, rubberduck-100-sfx, kenney-rpg-audio | -24.3 (target -24) |
| `audio.ambience.town` | 1 | tinyworlds-forest-ambience, script-made noise, kenney-impact-sounds, kenney-rpg-audio | -24.2 (target -24) |
| `audio.music.breach` | 2 | paul-wortmann-dark-cavern-ambient, kindland-forgotten-tomb-ambience | -18 (target -18) |
| `audio.music.combat-severe` | 1 | Asset Store pack (unchanged) | |
| `audio.music.combat` | 1 | Asset Store pack (unchanged) | |
| `audio.music.dream` | 1 | kindland-forgotten-tomb-ambience, kenney-impact-sounds | -20.1 (target -18) |
| `audio.music.lucky-strike` | 2 | Asset Store pack (unchanged) | |
| `audio.music.mine` | 1 | Asset Store pack (unchanged) | |
| `audio.music.title` | 1 | Asset Store pack (unchanged) | |
| `audio.music.town-day` | 2 | Asset Store pack (unchanged) | |
| `audio.music.town-dusk` | 1 | Asset Store pack (unchanged) | |
| `audio.music.victory` | 1 | Asset Store pack (unchanged) | |
| `audio.place.fire` | 1 | pagdev-fireplace | -24.1 (target -24) |
| `audio.place.forge` | 1 | pagdev-fireplace, kenney-impact-sounds | -24.1 (target -24) |
| `audio.place.market` | 1 | kenney-rpg-audio, rubberduck-100-sfx, kenney-impact-sounds | -24.1 (target -24) |
| `audio.place.river` | 1 | pro-sensory-river | -24 (target -24) |
| `audio.place.tavern-door` | 1 | pagdev-fireplace, rubberduck-100-sfx, kenney-rpg-audio | -24.1 (target -24) |
| `audio.place.torch` | 1 | pagdev-fireplace | -30.2 (target -24) |
| `audio.place.ward-stone` | 1 | script-made tones, kenney-impact-sounds | -24 (target -24) |
| `audio.sfx.body-fall` | 3 | kenney-impact-sounds, artisticdude-rpg-sound-pack | -16.6 to -16.2 (target -16) |
| `audio.sfx.bow-shot` | 3 | kenney-interface-sounds, artisticdude-rpg-sound-pack | -16.5 to -16.3 (target -16) |
| `audio.sfx.chest` | 2 | rubberduck-100-sfx, kenney-rpg-audio | -16.8 to -16.1 (target -16) |
| `audio.sfx.coins` | 4 | artisticdude-rpg-sound-pack, kenney-rpg-audio | -24.8 to -16.1 (target -16) |
| `audio.sfx.creature-crawler` | 3 | artisticdude-rpg-sound-pack, kenney-impact-sounds | -23.9 to -19.5 (target -16) |
| `audio.sfx.creature-ghost` | 3 | rubberduck-creature-sfx, qubodup-ghost-breath | -20.2 (target -20) |
| `audio.sfx.creature-human` | 4 | rubberduck-creature-sfx | -20 to -19.9 (target -20) |
| `audio.sfx.creature-ooze` | 4 | artisticdude-rpg-sound-pack | -21.4 to -18.1 (target -16) |
| `audio.sfx.creature-rat` | 3 | kenney-rpg-audio, rubberduck-creature-sfx | -16.9 to -16.1 (target -16) |
| `audio.sfx.creature-touched` | 3 | kenney-impact-sounds | -17.3 to -16.3 (target -16) |
| `audio.sfx.door-open` | 3 | kenney-rpg-audio, rubberduck-100-sfx | -21.9 to -16.1 (target -16) |
| `audio.sfx.door` | 3 | artisticdude-rpg-sound-pack, kenney-rpg-audio | -19.5 to -16.9 (target -16) |
| `audio.sfx.footstep-dirt` | 5 | kenney-impact-sounds | -22.1 to -21.9 (target -22) |
| `audio.sfx.footstep-stone` | 5 | kenney-impact-sounds | -21.9 to -21.8 (target -22) |
| `audio.sfx.footstep-wood` | 5 | kenney-impact-sounds | -24 to -22.5 (target -22) |
| `audio.sfx.heal` | 2 | rubberduck-100-sfx | -18.7 to -16.4 (target -16) |
| `audio.sfx.hero-point` | 1 | rubberduck-100-sfx | -21.6 (target -18) |
| `audio.sfx.level-up` | 1 | rubberduck-100-sfx | -18.7 (target -18) |
| `audio.sfx.library-add` | 3 | kenney-rpg-audio | -27.6 to -18.6 (target -16) |
| `audio.sfx.lock` | 3 | kenney-rpg-audio, rubberduck-100-sfx | -23.4 to -16.4 (target -16) |
| `audio.sfx.loot` | 3 | kenney-rpg-audio, artisticdude-rpg-sound-pack | -21.7 to -16.8 (target -16) |
| `audio.sfx.mark-whisper` | 2 | qubodup-ghost-breath, rubberduck-creature-sfx | -20.2 to -20.1 (target -20) |
| `audio.sfx.morning` | 1 | tinyworlds-forest-ambience | -20.1 (target -20) |
| `audio.sfx.quest-done` | 1 | kenney-rpg-audio, rubberduck-100-sfx | -18 (target -18) |
| `audio.sfx.quest-updated` | 2 | kenney-rpg-audio, rubberduck-100-sfx | -24.4 to -21.5 (target -19) |
| `audio.sfx.rest` | 1 | kenney-rpg-audio, pagdev-fireplace | -20.1 (target -20) |
| `audio.sfx.shield-block` | 3 | kenney-impact-sounds | -19.7 to -17.1 (target -16) |
| `audio.sfx.spell-acid` | 2 | artisticdude-rpg-sound-pack, rubberduck-creature-sfx | -16.2 (target -16) |
| `audio.sfx.spell-cast` | 2 | artisticdude-rpg-sound-pack | -16.2 to -16.1 (target -16) |
| `audio.sfx.spell-cold` | 2 | kenney-impact-sounds | -20.9 to -20.5 (target -16) |
| `audio.sfx.spell-electricity` | 2 | rubberduck-100-sfx, kenney-impact-sounds | -17.2 to -16.5 (target -16) |
| `audio.sfx.spell-fire` | 2 | pagdev-fireplace, artisticdude-rpg-sound-pack | -18.7 to -16.6 (target -16) |
| `audio.sfx.spell-force` | 2 | kenney-impact-sounds, artisticdude-rpg-sound-pack | -17.8 to -16.9 (target -16) |
| `audio.sfx.spell-mental` | 2 | artisticdude-rpg-sound-pack, kenney-impact-sounds | -16.3 to -16.2 (target -16) |
| `audio.sfx.spell-poison` | 2 | artisticdude-rpg-sound-pack, rubberduck-creature-sfx | -16.4 to -16.2 (target -16) |
| `audio.sfx.spell-sonic` | 2 | kenney-impact-sounds, rubberduck-100-sfx | -17 to -16.3 (target -16) |
| `audio.sfx.spell-vitality` | 2 | rubberduck-100-sfx | -19.3 to -16 (target -16) |
| `audio.sfx.spell-void` | 2 | artisticdude-rpg-sound-pack | -16.2 to -16 (target -16) |
| `audio.sfx.trap-found` | 2 | rubberduck-100-sfx, kenney-rpg-audio | -22.3 to -16.8 (target -16) |
| `audio.sfx.ui-click` | 3 | kenney-impact-sounds | -23.8 to -21.8 (target -20) |
| `audio.sfx.ui-close` | 2 | kenney-rpg-audio | -20.7 to -20.5 (target -20) |
| `audio.sfx.ui-error` | 2 | kenney-interface-sounds | -20.4 to -19.9 (target -20) |
| `audio.sfx.ui-hover` | 2 | kenney-interface-sounds | -29.3 to -25.8 (target -26) |
| `audio.sfx.ui-open` | 2 | kenney-rpg-audio | -20.4 to -20.3 (target -20) |
| `audio.sfx.weapon-critical` | 3 | artisticdude-rpg-sound-pack, kenney-impact-sounds | -17.2 to -16.4 (target -16) |
| `audio.sfx.weapon-hit` | 4 | artisticdude-rpg-sound-pack, kenney-impact-sounds | -18.4 to -16.6 (target -16) |
| `audio.sfx.weapon-miss` | 3 | artisticdude-rpg-sound-pack | -20.2 to -16.7 (target -16) |
| `audio.voice.opening-track` | 1 | kokoro | -20.6 (target -18) |
| `audio.voice.rook-cold-burns` | 1 | kokoro | -19.1 (target -18) |
| `audio.voice.tobs-wall-that-sang` | 1 | kokoro | -18.2 (target -18) |
| `audio.voice.vance-touching-things` | 1 | kokoro | -17.9 (target -18) |
| `audio.voice.wren-forty-one-names` | 1 | kokoro | -18 (target -18) |

What each family is for:
- `audio.sfx.footstep-*`: footsteps by the ground of the area (`surface` in the area's data: stone, wood or dirt). The party is loudest, fighters shown as people a little quieter, townsfolk quietest; animals and oozes make none.
- `audio.place.*`: loops that sit at a spot in the world and fade with distance from what the camera looks at. The scene builders place them (`Code/Editor/GreyboxBuilder.Sounds.cs`), so **the scenes must be rebuilt** to hear them.
- `audio.sfx.creature-*`: what a creature sounds like when hit (`sound` in the creature's data). Party members grunt.
- `audio.voice.*`: the five-line voice test (`Tools/Voice/README.md`).

## Known gaps (stand-ins that a better source would improve)
| Cue | What is missing |
|---|---|
| `audio.ambience.town`, `audio.place.market`, `audio.ambience.tavern`, `audio.place.tavern-door` | No CC0 crowd murmur was found, so there are **no voices**: the town is wind, birds and work noises, the tavern is a fire and crockery. |
| `audio.sfx.bow-shot` | A stand-in built from a plucked interface sound and a sword swing. The Asset Store pack **Medieval Archery Combat** has real ones. |
| `audio.sfx.weapon-*`, `audio.sfx.shield-block` | Serviceable, but **FREE Fantasy Medieval Combat** (Asset Store) would be richer. |
| `audio.sfx.creature-rat` | No CC0 rat was found: a pitched-up creak and an insect chirp stand in. |
| `audio.place.torch`, some clicks | Quieter than their target (see `Tools/Audio/last-run.json`); balance with the cue's `volume`. |

The two Asset Store packs can only be added by the owner (sign in, **Window > Package Manager > My Assets**, import), then list their clips in the cues above and run **CRPG > Audio > Build Audio Library**.
