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
        private const float PuffInterval = 0.05f; // seconds between puffs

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
            if (!player.IsSprinting || !player.IsGrounded || player.CurrentSpeed < 3f) return;

            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = PuffInterval;

            Vector3 forward = transform.forward;
            Vector3 position = transform.position - forward * 0.3f
                + new Vector3(Random.Range(-0.2f, 0.2f), 0.05f, Random.Range(-0.2f, 0.2f));

            ParticleSystem.EmitParams puff = new ParticleSystem.EmitParams();
            puff.position = position;
            puff.velocity = -forward * Random.Range(0.4f, 1.0f)
                + Vector3.up * Random.Range(0.3f, 0.7f)
                + new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f));
            puff.startSize = Random.Range(0.22f, 0.38f);
            puff.startLifetime = Random.Range(0.45f, 0.7f);
            puff.startColor = new Color(0.90f, 0.86f, 0.74f, 0.55f);

            dust.Emit(puff, 1);
        }
    }
}
