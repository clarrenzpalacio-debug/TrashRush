using UnityEngine;
using TrashRush.Audio;
using TrashRush.Core;
using TrashRush.Player;

namespace TrashRush.UI
{
    /// <summary>Creates the soundscape automatically (no scene setup needed).</summary>
    public static class SoundscapeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (UnityEngine.Object.FindObjectOfType<Soundscape>() != null) return;

            GameObject go = new GameObject("TrashRushSoundscape");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Soundscape>();
        }
    }

    /// <summary>
    /// Extra sounds for the game, all made in code (no audio files):
    ///  - footsteps on grass while walking, with a quicker and brighter step while sprinting
    ///  - a calm park ambience: soft wind, and a bird call every few seconds from the birds flying over the park
    ///  - a clearer wrong-bin sound (the original one was too low and soft to hear)
    ///  - a sprint layer on top of the background music: a light shaker and a gentle bell
    ///    arpeggio that follows the music's own chords (C - G - Am - F, 120 BPM), so it always
    ///    fits. It fades in when you start sprinting and fades out when you stop.
    /// It only reads the player and the music, so nothing in the game changes. Volumes follow the
    /// Master, Music and Sound Effects settings.
    /// </summary>
    public class Soundscape : MonoBehaviour
    {
        // ── Volumes (before the settings sliders are applied) ───────────
        private const float WalkStepVolume = 0.40f;
        private const float SprintStepVolume = 0.55f;
        private const float AmbientVolume = 0.10f;
        private const float BirdVolume = 0.18f;
        private const float BellVolume = 0.28f;
        private const float ShakerVolume = 0.10f;

        // The background music: 120 BPM, a new chord every 2 seconds.
        private const float BeatLength = 0.5f;
        private const float HalfBeatLength = 0.25f;

        // Chord roots of the music (C, G, Am, F) and the notes played over them (one octave up).
        private static readonly float[] ChordRoots = { 261.63f, 196.00f, 220.00f, 174.61f };
        private static readonly int[] MajorTones = { 0, 4, 7, 12 };
        private static readonly int[] MinorTones = { 0, 3, 7, 12 };

        private AudioSource stepSource;
        private AudioSource ambientSource;
        private AudioSource layerSource;

        private AudioClip[] walkSteps;
        private AudioClip[] sprintSteps;
        private AudioClip[] shakers;
        private AudioClip[][] bells;   // [chord][tone]
        private AudioClip[] birds;
        private AudioClip wind;
        private AudioClip wrongBin;

        private PlayerController player;
        private AudioSource music;
        private ParkBirds parkBirds;
        private float nextFind;

        private float stride;
        private float ambientLevel;
        private float layerLevel;
        private float nextBird;
        private int lastHalfBeat = -1;

        private void Awake()
        {
            BuildClips();

            stepSource = CreateSource("Steps", false);
            layerSource = CreateSource("SprintLayer", false);
            ambientSource = CreateSource("Ambient", true);
            ambientSource.clip = wind;

            nextBird = Random.Range(2f, 5f);
        }

        private AudioSource CreateSource(string sourceName, bool loop)
        {
            GameObject go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            return s;
        }

        private void BuildClips()
        {
            walkSteps = new AudioClip[4];
            sprintSteps = new AudioClip[4];
            for (int i = 0; i < 4; i++)
            {
                walkSteps[i] = ProceduralSounds.Footstep(100 + i, false);
                sprintSteps[i] = ProceduralSounds.Footstep(200 + i, true);
            }

            shakers = new AudioClip[2];
            for (int i = 0; i < shakers.Length; i++) shakers[i] = ProceduralSounds.Shaker(300 + i);

            bells = new AudioClip[ChordRoots.Length][];
            for (int c = 0; c < ChordRoots.Length; c++)
            {
                int[] tones = c == 2 ? MinorTones : MajorTones; // the third chord (Am) is minor
                bells[c] = new AudioClip[tones.Length];
                for (int t = 0; t < tones.Length; t++)
                {
                    float frequency = ChordRoots[c] * 2f * Mathf.Pow(2f, tones[t] / 12f);
                    bells[c][t] = ProceduralSounds.Bell(frequency);
                }
            }

            birds = new AudioClip[3];
            for (int i = 0; i < birds.Length; i++) birds[i] = ProceduralSounds.Bird(i);

            wind = ProceduralSounds.WindLoop();
            wrongBin = ProceduralSounds.WrongBin();
        }

        private void Update()
        {
            // Find the player and the background music (they change when the scene reloads).
            if (Time.unscaledTime >= nextFind)
            {
                nextFind = Time.unscaledTime + 0.5f;
                if (player == null) player = FindObjectOfType<PlayerController>();
                if (music == null && AudioManager.Instance != null) music = FindMusicSource();
                PatchWrongBinSound();
            }

            GameManager gm = GameManager.Instance;
            bool inGame = gm != null && player != null;
            bool playing = inGame && gm.CurrentState == GameState.Playing;
            float dt = Time.deltaTime;

            UpdateAmbient(inGame, playing, dt);
            UpdateFootsteps(playing, dt);
            UpdateSprintLayer(playing, dt);
        }

        // ── Ambience and birds ──────────────────────────────────────────
        private void UpdateAmbient(bool inGame, bool playing, float dt)
        {
            float target = inGame ? (playing ? 1f : 0.35f) : 0f; // quieter while paused
            ambientLevel = Mathf.MoveTowards(ambientLevel, target, Time.unscaledDeltaTime * 0.8f);
            ambientSource.volume = AmbientVolume * ambientLevel * GameSettings.Sfx;

            if (ambientLevel > 0.01f && !ambientSource.isPlaying) ambientSource.Play();
            else if (ambientLevel <= 0.01f && ambientSource.isPlaying) ambientSource.Stop();

            if (!playing) return;

            // Bird calls come from the birds flying over the park (no birds, no calls).
            nextBird -= dt;
            if (nextBird <= 0f)
            {
                nextBird = Random.Range(4f, 9f);
                if (parkBirds == null) parkBirds = FindObjectOfType<ParkBirds>();
                if (parkBirds != null) parkBirds.Call(birds[Random.Range(0, birds.Length)], BirdVolume * GameSettings.Sfx);
            }
        }

        // ── Footsteps ───────────────────────────────────────────────────
        private void UpdateFootsteps(bool playing, float dt)
        {
            bool moving = playing && player.IsGrounded && player.CurrentSpeed > 0.6f;
            if (!moving)
            {
                stride = 1.6f; // so the first step comes quickly when you start moving again
                return;
            }

            bool sprint = player.IsSprinting;
            float strideLength = sprint ? 2.9f : 2.4f;

            stride += player.CurrentSpeed * dt;
            if (stride < strideLength) return;
            stride -= strideLength;

            AudioClip[] set = sprint ? sprintSteps : walkSteps;
            stepSource.pitch = Random.Range(0.92f, 1.08f);
            stepSource.PlayOneShot(set[Random.Range(0, set.Length)], (sprint ? SprintStepVolume : WalkStepVolume) * GameSettings.Sfx);
        }

        // ── Sprint layer (follows the background music) ─────────────────
        private void UpdateSprintLayer(bool playing, float dt)
        {
            bool wantsLayer = playing && player.IsSprinting;
            float target = wantsLayer ? 1f : 0f;
            layerLevel = Mathf.MoveTowards(layerLevel, target, dt * (target > layerLevel ? 2.5f : 1.2f));

            if (music == null || !music.isPlaying || layerLevel < 0.05f) return;

            int halfBeat = Mathf.FloorToInt(music.time / HalfBeatLength);
            if (halfBeat == lastHalfBeat) return;
            lastHalfBeat = halfBeat;

            layerSource.pitch = 1f;
            if (halfBeat % 2 == 0)
            {
                // On the beat: one note of the current chord (root, third, fifth, octave, ...).
                int beat = halfBeat / 2;
                int chord = (beat / 4) % ChordRoots.Length; // a new chord every 4 beats
                int tone = beat % 4;
                layerSource.PlayOneShot(bells[chord][tone], BellVolume * layerLevel * GameSettings.Music);
            }
            else
            {
                // Between the beats: a soft shaker.
                layerSource.PlayOneShot(shakers[Random.Range(0, shakers.Length)], ShakerVolume * layerLevel * GameSettings.Sfx);
            }
        }

        /// <summary>
        /// The game's own wrong-bin sound is a very low, soft buzz (about 175 Hz) that small speakers
        /// can barely play, so nothing is heard. This swaps in a clearly audible one. The game still
        /// plays it itself, at the right moment and with the right volume settings.
        /// </summary>
        private void PatchWrongBinSound()
        {
            AudioManager am = AudioManager.Instance;
            if (am == null || wrongBin == null) return;

            System.Reflection.FieldInfo field = typeof(AudioManager).GetField("incorrectSortClip",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field == null) return;

            if ((AudioClip)field.GetValue(am) != wrongBin) field.SetValue(am, wrongBin);
        }

        private static AudioSource FindMusicSource()
        {
            AudioSource[] sources = AudioManager.Instance.GetComponents<AudioSource>();
            for (int i = 0; i < sources.Length; i++)
            {
                if (sources[i].loop) return sources[i];
            }
            return null;
        }
    }
}
