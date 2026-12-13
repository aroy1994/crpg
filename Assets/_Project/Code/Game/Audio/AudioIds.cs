namespace Crpg.Game.Audio
{
    /// <summary>U-6: the audio cues the game asks for itself (areas name their own music and ambience in data).</summary>
    public static class AudioIds
    {
        // Music by situation.
        public const string MusicTownDay = "audio.music.town-day";
        public const string MusicTownDusk = "audio.music.town-dusk";
        public const string MusicTavern = "audio.music.lucky-strike";
        public const string MusicMine = "audio.music.mine";
        public const string MusicBreach = "audio.music.breach";
        public const string MusicCombat = "audio.music.combat";
        public const string MusicSevereCombat = "audio.music.combat-severe";
        public const string MusicDream = "audio.music.dream";
        public const string MusicTitle = "audio.music.title";
        public const string MusicVictory = "audio.music.victory";

        // Effects.
        public const string WeaponHit = "audio.sfx.weapon-hit";
        public const string WeaponCriticalHit = "audio.sfx.weapon-critical";
        public const string WeaponMiss = "audio.sfx.weapon-miss";
        public const string ShieldBlock = "audio.sfx.shield-block";
        public const string BowShot = "audio.sfx.bow-shot";
        public const string SpellCast = "audio.sfx.spell-cast";
        public const string Heal = "audio.sfx.heal";
        public const string Fall = "audio.sfx.body-fall";
        public const string Coins = "audio.sfx.coins";
        public const string UiClick = "audio.sfx.ui-click";
        public const string Door = "audio.sfx.door";
        public const string MarkWhisper = "audio.sfx.mark-whisper";

        /// <summary>A spell's impact sound by damage type: "audio.sfx.spell-fire", "audio.sfx.spell-cold"…</summary>
        /// Types without a cue of their own (physical damage, bleed) use force's.
        public static string SpellImpact(string damageType) => "audio.sfx.spell-" + (damageType != null && SpellImpactTypes.Contains(damageType) ? damageType : "force");

        /// <summary>The damage types with their own spell impact cue.</summary>
        public static readonly System.Collections.Generic.HashSet<string> SpellImpactTypes = new System.Collections.Generic.HashSet<string>
        {
            "acid", "cold", "electricity", "fire", "force", "mental", "poison", "sonic", "vitality", "void",
        };
    }
}
