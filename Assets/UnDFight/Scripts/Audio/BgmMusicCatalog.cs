using UnityEngine;

namespace UnDFight
{
    /// <summary>
    /// Catalog of custom BGM AudioClips per BgmTheme loaded from Resources ("Audio/BgmMusicCatalog").
    /// Allows swapping individual menu/arena tracks in the Inspector without touching code while
    /// keeping ProceduralAudioFactory as a safe fallback for any unassigned slot.
    /// </summary>
    [CreateAssetMenu(fileName = "BgmMusicCatalog", menuName = "UnDFight/Audio/BGM Music Catalog")]
    public class BgmMusicCatalog : ScriptableObject
    {
        public const string ResourcesLoadPath = "Audio/BgmMusicCatalog";

        [Header("Default Fallback Track")]
        public AudioClip defaultTrack;

        [Header("Per-Theme Overrides")]
        public AudioClip menuTrack;
        public AudioClip arenaFavelaTrack;
        public AudioClip arenaUnDFTrack;
        public AudioClip arenaCadeiaBossTrack;
        public AudioClip trainingTrack;

        [Header("Playback Behavior")]
        public bool preserveOriginalPitchOnCustomTracks = true;
        public bool restartOnMatchAndReturnToMenu = true;

        /// <summary>
        /// Returns the theme-specific custom AudioClip when assigned, otherwise falls back to defaultTrack
        /// (or null if neither is assigned, signaling FightAudioManager to use its procedural clip).
        /// </summary>
        public AudioClip GetClipForTheme(BgmTheme theme)
        {
            AudioClip specific = theme switch
            {
                BgmTheme.Menu => menuTrack,
                BgmTheme.ArenaFavela => arenaFavelaTrack,
                BgmTheme.ArenaUnDF => arenaUnDFTrack,
                BgmTheme.ArenaCadeiaBoss => arenaCadeiaBossTrack,
                BgmTheme.Training => trainingTrack,
                _ => null
            };

            return specific != null ? specific : defaultTrack;
        }
    }
}
