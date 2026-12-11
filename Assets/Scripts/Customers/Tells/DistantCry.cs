using System.Collections;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// The Tiyanak's clue: a baby crying somewhere far off. It is muffled, echoes a little, and only
    /// comes in short snatches with silence between them, so the player has to listen for it.
    /// Change the numbers below to make it easier or harder to notice.
    /// </summary>
    public class DistantCry : MonoBehaviour
    {
        private const float Volume = 0.55f;       // before the player's Effects volume setting
        private const float Muffle = 1800f;       // sounds above this pitch (Hz) are cut away; lower = farther
        private const float FirstDelay = 2.5f;    // the customer is at the grille for a moment first
        private const float CrySeconds = 5f;
        private const float FadeSeconds = 1.2f;
        private const float MinSilence = 4f;
        private const float MaxSilence = 8f;

        private AudioSource source;
        private Game.SoundChannel channel;

        public void Play(AudioClip clip)
        {
            source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;   // the same loudness wherever the customer stands: it comes from "somewhere"
            source.volume = 0f;
            channel = Game.SoundChannel.Attach(source, Game.SoundGroup.Effects);

            gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = Muffle;
            var echo = gameObject.AddComponent<AudioEchoFilter>();
            echo.delay = 280f;          // milliseconds
            echo.decayRatio = 0.3f;
            echo.wetMix = 0.3f;

            StartCoroutine(CryNowAndThen());
        }

        // Fade in, cry, fade out, wait. Pausing keeps its place, so each snatch is a new part of the recording.
        private IEnumerator CryNowAndThen()
        {
            yield return new WaitForSeconds(FirstDelay);
            source.Play();
            while (true)
            {
                yield return Fade(0f, Volume);
                yield return new WaitForSeconds(CrySeconds);
                yield return Fade(Volume, 0f);
                source.Pause();
                yield return new WaitForSeconds(Random.Range(MinSilence, MaxSilence));
                source.UnPause();
            }
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < FadeSeconds; t += Time.deltaTime)
            {
                channel.BaseVolume = Mathf.Lerp(from, to, t / FadeSeconds);
                yield return null;
            }
            channel.BaseVolume = to;
        }
    }
}
