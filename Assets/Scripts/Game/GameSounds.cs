using UnityEngine;

namespace Tindahan.Game
{
    /// <summary>
    /// The sounds of the night:
    ///   ambience   wind with a faint music box under it, looping,
    ///   footsteps  walking or running, while a customer moves,
    ///   the dog    barks now and then from where the stray dog stands.
    /// Change the volumes in the Inspector (on the GameSounds object in the Game scene).
    /// </summary>
    public class GameSounds : MonoBehaviour
    {
        public static GameSounds Instance { get; private set; }

        [Header("Clips")]
        [SerializeField] private AudioClip wind;
        [SerializeField] private AudioClip music;
        [SerializeField] private AudioClip walk;
        [SerializeField] private AudioClip run;
        [SerializeField] private AudioClip dogBark;
        [SerializeField] private AudioClip lifeScream;     // jumpscare: a monster got Berto
        [SerializeField] private AudioClip revealScream;   // flashlight reveal: the monster lunges
        [SerializeField] private AudioClip growl;          // under the flashlight reveal
        [SerializeField] private AudioClip flashlightClick;
        [SerializeField] private AudioClip saltShake;

        [Header("Volumes")]
        [SerializeField, Range(0f, 1f)] private float windVolume = 0.4f;
        [SerializeField, Range(0f, 1f), Tooltip("Kept faint, under the wind.")] private float musicVolume = 0.12f;
        [SerializeField, Range(0f, 1f)] private float stepsVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] private float barkVolume = 0.5f;

        [Header("Dog")]
        [SerializeField] private Vector3 dogPosition = new Vector3(-1.5f, 0.5f, 3.2f);
        [SerializeField, Tooltip("Shortest and longest wait between barks, in seconds.")]
        private Vector2 barkEvery = new Vector2(75f, 160f);

        [Header("Music box (comes and goes, so it stays eerie instead of repetitive)")]
        [SerializeField, Tooltip("How long it plays each time, in seconds.")] private Vector2 musicPlays = new Vector2(25f, 45f);
        [SerializeField, Tooltip("How long the silence lasts between, in seconds.")] private Vector2 musicSilence = new Vector2(70f, 150f);

        [Header("The one-time sudden sound (a ball, a cross or a pan falls somewhere in the store)")]
        [SerializeField, Tooltip("It happens ONCE per playthrough, this many seconds of play after the game starts (random between the two).")]
        private Vector2 suddenAfter = new Vector2(120f, 420f);
        [SerializeField, Range(0f, 1f)] private float suddenVolume = 0.9f;
        private float suddenTimer;
        private static bool suddenDone;   // true once it has happened; lasts until the player returns to the main menu

        /// <summary>Call when a new game begins (the main menu does) so the one-time scare can happen again.</summary>
        public static void ResetOneTimeScare() => suddenDone = false;

        private AudioSource musicSource;
        private SoundChannel musicChannel;
        private float musicTimer;
        private bool musicOn;
        private AudioSource steps;
        private AudioSource dog;
        private float barkTimer;

        private void Awake()
        {
            Instance = this;
            NewSource(gameObject, wind, windVolume, loop: true, SoundGroup.Ambience).Play();
            musicSource = NewSource(gameObject, music, 0f, loop: true, SoundGroup.Music, out musicChannel);   // starts silent; fades in and out (see Update)
            musicTimer = Random.Range(30f, 60f);                           // the first swell comes a while after the night starts
            steps = NewSource(gameObject, null, stepsVolume, loop: true, SoundGroup.Effects);

            // The dog's sound comes from its side of the street.
            var dogObject = new GameObject("DogVoice");
            dogObject.transform.SetParent(transform, false);
            dogObject.transform.position = dogPosition;
            dog = NewSource(dogObject, dogBark, barkVolume, loop: false, SoundGroup.Ambience);
            dog.spatialBlend = 0.8f;
            barkTimer = Random.Range(barkEvery.x, barkEvery.y);
            suddenTimer = Random.Range(suddenAfter.x, suddenAfter.y);
        }

        private static AudioSource NewSource(GameObject host, AudioClip clip, float volume, bool loop, SoundGroup group) =>
            NewSource(host, clip, volume, loop, group, out _);

        private static AudioSource NewSource(GameObject host, AudioClip clip, float volume, bool loop, SoundGroup group, out SoundChannel channel)
        {
            var source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            source.volume = volume;
            source.loop = loop;
            channel = SoundChannel.Attach(source, group);
            return source;
        }

        private void Update()
        {
            // A paused game has no footsteps and no barking; the ambience carries on.
            if (Time.timeScale == 0f) { steps.Pause(); return; }
            steps.UnPause();
            UpdateMusic();
            UpdateSudden();

            barkTimer -= Time.deltaTime;
            if (barkTimer > 0f) return;
            if (dog.clip != null) dog.Play();
            barkTimer = Random.Range(barkEvery.x, barkEvery.y);
        }

        // Once in the whole game, something falls or clangs somewhere in the store, out of sight.
        private void UpdateSudden()
        {
            if (suddenDone) return;
            suddenTimer -= Time.deltaTime;
            if (suddenTimer > 0f) return;
            if (Tindahan.Customers.ScareEffects.IsPlaying) return;   // wait for a quiet moment, never on top of a jumpscare
            suddenDone = true;

            AudioClip clip;
            switch (Random.Range(0, 3))
            {
                case 0: clip = Tindahan.Customers.ProceduralSounds.Clatter(); break;   // a cross falls
                case 1: clip = Tindahan.Customers.ProceduralSounds.Ball(); break;      // a ball rolls and bounces
                default: clip = Tindahan.Customers.ProceduralSounds.Clang(); break;    // a pan is knocked over
            }

            // Somewhere inside the store, behind or beside Berto, so it makes him want to look around.
            var go = new GameObject("SuddenSound");
            go.transform.position = new Vector3(Random.Range(-2.5f, 2.5f), 0.3f, Random.Range(-2.0f, -0.5f));
            var source = go.AddComponent<AudioSource>();
            source.clip = clip; source.volume = suddenVolume;
            source.spatialBlend = 0.85f; source.maxDistance = 12f;
            SoundChannel.Attach(source, SoundGroup.Jumpscare);   // a sudden bang counts as a scare
            source.Play();
            Destroy(go, clip.length + 0.2f);
        }

        // The music box fades in, plays for a while, fades out, then leaves a long silence (just wind).
        private void UpdateMusic()
        {
            if (music == null) return;
            musicTimer -= Time.deltaTime;
            if (musicTimer <= 0f)
            {
                musicOn = !musicOn;
                musicTimer = musicOn ? Random.Range(musicPlays.x, musicPlays.y) : Random.Range(musicSilence.x, musicSilence.y);
                if (musicOn && !musicSource.isPlaying) musicSource.Play();
            }
            float target = musicOn ? musicVolume : 0f;
            musicChannel.BaseVolume = Mathf.MoveTowards(musicChannel.BaseVolume, target, musicVolume * Time.deltaTime / 4f);   // 4 second fades
            if (!musicOn && musicChannel.BaseVolume <= 0f && musicSource.isPlaying) musicSource.Pause();
        }

        /// <summary>Start the walking or running loop.</summary>
        public void StartSteps(bool running)
        {
            steps.clip = running ? run : walk;
            if (steps.clip != null) steps.Play();
        }

        public void StopSteps() => steps.Stop();

        // Plays a clip once at the camera, but never longer than maxSeconds (it fades out at the end),
        // so a long scream does not carry over into the next customer.
        private static void PlayAtCamera(AudioClip clip, float volume, SoundGroup group, float maxSeconds = 4f)
        {
            if (clip == null) return;
            var go = new GameObject("OneShot");
            if (Camera.main != null) go.transform.position = Camera.main.transform.position;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip; source.volume = volume; source.spatialBlend = 0f;
            source.Play();
            go.AddComponent<FadeOutAndDie>().Begin(SoundChannel.Attach(source, group), Mathf.Min(maxSeconds, clip.length), volume);
        }

        private class FadeOutAndDie : MonoBehaviour
        {
            private SoundChannel channel; private float length, volume, time;
            public void Begin(SoundChannel c, float seconds, float vol) { channel = c; length = seconds; volume = vol; }
            private void Update()
            {
                time += Time.unscaledDeltaTime;
                if (time >= length) { Destroy(gameObject); return; }
                float left = length - time;
                if (left < 0.4f) channel.BaseVolume = volume * left / 0.4f;   // quick fade
            }
        }

        public void PlayFlashlightClick() => PlayAtCamera(flashlightClick, 0.7f, SoundGroup.Effects);
        public void PlaySaltShake() => PlayAtCamera(saltShake, 0.7f, SoundGroup.Effects);

        /// <summary>The jumpscare screams. life = a monster attacked Berto; otherwise the short flashlight reveal.</summary>
        public void PlayScream(bool life)
        {
            if (!life) PlayAtCamera(growl, 0.8f, SoundGroup.Jumpscare, 0.9f);
            AudioClip clip = life ? lifeScream : revealScream;
            PlayAtCamera(clip, life ? 0.9f : 0.6f, SoundGroup.Jumpscare, life ? 1.8f : 0.9f);
        }
    }
}
