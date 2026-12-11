using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Tindahan.Game
{
    /// <summary>
    /// The living main menu: a looping night video behind the buttons, with the music box and a fainter
    /// wind on top of it. Both stop by themselves when the Game scene loads.
    /// Change the two volumes in the Inspector (or in MenuSceneBuilder, then rebuild the menu).
    /// </summary>
    public class MenuAmbience : MonoBehaviour
    {
        [SerializeField] private VideoClip video;
        [SerializeField] private RawImage screen;   // where the video is shown
        [SerializeField] private AudioClip music;
        [SerializeField] private AudioClip wind;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] private float windVolume = 0.35f;

        private RenderTexture frames;

        private void Start()
        {
            PlayLoop(music, musicVolume, SoundGroup.Music);
            PlayLoop(wind, windVolume, SoundGroup.Ambience);
            PlayVideo();
        }

        private void PlayLoop(AudioClip clip, float volume, SoundGroup group)
        {
            if (clip == null) return;
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = volume;
            source.loop = true;
            source.spatialBlend = 0f;   // 2D: same loudness everywhere
            SoundChannel.Attach(source, group);
            source.Play();
        }

        private void PlayVideo()
        {
            if (video == null || screen == null) return;

            // The player draws each video frame into this texture, and the RawImage shows it.
            frames = new RenderTexture((int)video.width, (int)video.height, 0);
            var player = gameObject.AddComponent<VideoPlayer>();
            player.clip = video;
            player.isLooping = true;
            player.audioOutputMode = VideoAudioOutputMode.None;   // our own music and wind are used instead
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = frames;

            // Stay dark until the first frame is ready, instead of flashing white.
            screen.color = Color.black;
            player.prepareCompleted += p =>
            {
                screen.texture = frames;
                screen.color = Color.white;
                p.Play();
            };
            player.Prepare();
        }

        private void OnDestroy()
        {
            if (frames != null) frames.Release();
        }
    }
}
