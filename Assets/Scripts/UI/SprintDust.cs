using UnityEngine;
using UnityEngine.SceneManagement;
using TrashRush.Player;

namespace TrashRush.UI
{
    /// <summary>Adds the sprint dust to the player automatically (no scene setup needed).</summary>
    public static class SprintDustBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Apply();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Apply();
        }

        private static void Apply()
        {
            PlayerController pc = Object.FindObjectOfType<PlayerController>();
            if (pc == null) return;
            if (pc.GetComponent<SprintDust>() != null) return;
            pc.gameObject.AddComponent<SprintDust>();
        }
    }

    /// <summary>
    /// Small dust puffs behind the character's feet while sprinting.
    /// It only reads the player's sprint state, so nothing in the game changes.
    /// </summary>
    public class SprintDust : MonoBehaviour
    {
        private const float PuffInterval = 0.035f; // seconds between puffs

        private PlayerController player;
        private ParticleSystem dust;
        private float timer;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            dust = GameFX.CreateDustSystem();
        }

        private void OnDestroy()
        {
            if (dust != null) Destroy(dust.gameObject);
        }

        private void Update()
        {
            if (player == null || dust == null) return;
            if (!player.IsSprinting || player.CurrentSpeed < 3f) return;

            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = PuffInterval;

            Vector3 forward = transform.forward;

            // Two puffs at a time, a little behind the feet.
            for (int i = 0; i < 2; i++)
            {
                Vector3 position = transform.position - forward * 0.35f
                    + new Vector3(Random.Range(-0.25f, 0.25f), 0.15f, Random.Range(-0.25f, 0.25f));

                ParticleSystem.EmitParams puff = new ParticleSystem.EmitParams();
                puff.position = position;
                puff.velocity = -forward * Random.Range(0.5f, 1.2f)
                    + Vector3.up * Random.Range(0.4f, 1.0f)
                    + new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f));
                puff.startSize = Random.Range(0.45f, 0.8f);
                puff.startLifetime = Random.Range(0.5f, 0.8f);
                puff.startColor = new Color(0.93f, 0.90f, 0.80f, 0.85f);

                dust.Emit(puff, 1);
            }
        }
    }
}
