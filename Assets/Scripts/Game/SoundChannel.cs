using UnityEngine;

namespace Tindahan.Game
{
    /// <summary>
    /// Makes one AudioSource follow the player's volume slider for its group.
    /// The real volume is always BaseVolume (what the game wants) times the player's setting, so code that
    /// fades a sound changes BaseVolume, never source.volume.
    /// </summary>
    public class SoundChannel : MonoBehaviour
    {
        private AudioSource source;
        private SoundGroup group;
        private float baseVolume;

        public float BaseVolume
        {
            get => baseVolume;
            set { baseVolume = value; Apply(); }
        }

        /// <summary>Call after setting source.volume: that value becomes the BaseVolume.</summary>
        public static SoundChannel Attach(AudioSource source, SoundGroup group)
        {
            var channel = source.gameObject.AddComponent<SoundChannel>();
            channel.source = source;
            channel.group = group;
            channel.BaseVolume = source.volume;
            return channel;
        }

        // Checked every frame so a slider moved in Settings is heard at once.
        private void LateUpdate() => Apply();

        private void Apply()
        {
            if (source != null) source.volume = baseVolume * GameSettings.GetVolume(group);
        }
    }
}
