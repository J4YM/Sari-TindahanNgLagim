using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// A sound the customer makes (tik-tik, hoof steps, baby cry). Plays TellSO.audioClip in a loop.
    /// Does nothing until an AudioClip is assigned on the TellSO. The Aswang's "tik-tik" uses an
    /// inverted rolloff: it gets LOUDER the farther the sound is, and quieter when close.
    /// </summary>
    public class AudioTell : TellEffect
    {
        public override void ApplyPassive(int subtlety)
        {
            if (Tell.audioClip == null) return;

            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = Tell.audioClip;
            source.loop = true;
            source.spatialBlend = 1f;   // 3D sound
            source.maxDistance = 10f;
            // Harder-to-notice tells (higher subtlety) are quieter.
            source.volume = Mathf.Lerp(1f, 0.3f, (Tell.subtlety - 1) / 4f);

            if (Tell.name.Contains("TikTik"))
            {
                source.rolloffMode = AudioRolloffMode.Custom;
                // 0 at distance 0 (silent when near) up to 1 at max distance (loud when far).
                source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, AnimationCurve.Linear(0f, 0f, 1f, 1f));
            }
            source.Play();
        }
    }
}
