using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tindahan.Game
{
    /// <summary>The kinds of sound that each have their own volume slider.</summary>
    public enum SoundGroup { Music, Ambience, Effects, Jumpscare }

    /// <summary>
    /// The player's sound and graphics choices. They belong to this device, not to a save file, so they are
    /// kept in PlayerPrefs. Setting a value saves it and applies it at once.
    /// To make a sound follow its slider: SoundChannel.Attach(source, SoundGroup.Effects).
    /// </summary>
    public static class GameSettings
    {
        public const int QualityLow = 0, QualityMedium = 1, QualityHigh = 2;
        public const float MinBrightness = 0.7f, MaxBrightness = 1.5f;

        // ---------------------------------------------------------------- sound

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat("set_master", 1f);
            set { PlayerPrefs.SetFloat("set_master", Mathf.Clamp01(value)); ApplySound(); }
        }

        public static float GetVolume(SoundGroup group) => PlayerPrefs.GetFloat("set_vol_" + group, 1f);

        public static void SetVolume(SoundGroup group, float value) =>
            PlayerPrefs.SetFloat("set_vol_" + group, Mathf.Clamp01(value));

        // ---------------------------------------------------------------- graphics

        public static int Quality
        {
            get => PlayerPrefs.GetInt("set_quality", QualityMedium);
            set { PlayerPrefs.SetInt("set_quality", Mathf.Clamp(value, QualityLow, QualityHigh)); ApplyGraphics(); }
        }

        /// <summary>30 or 60 pictures per second. Phones start at 30 to save battery.</summary>
        public static int FrameRate
        {
            get => PlayerPrefs.GetInt("set_fps", Application.isMobilePlatform ? 30 : 60);
            set { PlayerPrefs.SetInt("set_fps", value <= 30 ? 30 : 60); ApplyGraphics(); }
        }

        /// <summary>The old-tape look (grain, scanlines, glitches).</summary>
        public static bool VhsFilter
        {
            get => PlayerPrefs.GetInt("set_vhs", 1) == 1;
            set => PlayerPrefs.SetInt("set_vhs", value ? 1 : 0);
        }

        /// <summary>1 = as designed. Lower is darker, higher is brighter.</summary>
        public static float Brightness
        {
            get => PlayerPrefs.GetFloat("set_brightness", 1f);
            set => PlayerPrefs.SetFloat("set_brightness", Mathf.Clamp(value, MinBrightness, MaxBrightness));
        }

        /// <summary>
        /// How sharp the 3D picture is drawn. Medium keeps what the platform was set up with (phones draw
        /// a bit smaller to run smoothly), Low is cheaper, High is full size.
        /// </summary>
        public static float RenderScaleFor(int quality, float platformScale)
        {
            if (quality == QualityLow) return platformScale * 0.75f;
            if (quality == QualityHigh) return 1f;
            return platformScale;
        }

        // ---------------------------------------------------------------- applying

        // The render pipeline asset's own values, remembered so they can be put back when the game closes
        // (in the Editor, changes to the asset would otherwise stay in the project).
        private static readonly Dictionary<UniversalRenderPipelineAsset, (float scale, int msaa)> originals =
            new Dictionary<UniversalRenderPipelineAsset, (float, int)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyAtStartup()
        {
            Application.quitting -= RestorePipeline;
            Application.quitting += RestorePipeline;
            ApplySound();
            ApplyGraphics();
        }

        private static void ApplySound()
        {
            if (Application.isPlaying) AudioListener.volume = MasterVolume;
        }

        private static void ApplyGraphics()
        {
            if (!Application.isPlaying) return;
            Application.targetFrameRate = FrameRate;

            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null) return;
            if (!originals.ContainsKey(pipeline)) originals[pipeline] = (pipeline.renderScale, pipeline.msaaSampleCount);

            // Shadows are never turned off: the bulb-shadow check needs them.
            (float scale, int msaa) = originals[pipeline];
            pipeline.renderScale = RenderScaleFor(Quality, scale);
            pipeline.msaaSampleCount = Quality == QualityHigh ? 4 : msaa;
        }

        private static void RestorePipeline()
        {
            foreach (var pair in originals)
            {
                if (pair.Key == null) continue;
                pair.Key.renderScale = pair.Value.scale;
                pair.Key.msaaSampleCount = pair.Value.msaa;
            }
            originals.Clear();
            AudioListener.volume = 1f;
        }
    }
}
