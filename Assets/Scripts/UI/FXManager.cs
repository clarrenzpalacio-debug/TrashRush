using UnityEngine;
using UnityEngine.UI;
using TrashRush.Core;
using TrashRush.Economy;
using TrashRush.Player;
using TrashRush.Recycling;
using TrashRush.Trash;

namespace TrashRush.UI
{
    /// <summary>Starts the effects system automatically (no scene setup needed).</summary>
    public static class FXBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (UnityEngine.Object.FindObjectOfType<FXManager>() != null) return;

            GameObject go = new GameObject("TrashRushFX");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<FXManager>();
        }
    }

    /// <summary>
    /// Game-feel effects, added from the outside by listening to events that already exist:
    ///  - markers over every trash item (arrow + ground ring)
    ///  - sparkles when trash is picked up
    ///  - burst and "+10" when trash is deposited correctly
    ///  - "WRONG BIN" feedback
    ///  - score / coin panels bump, and "+N" next to the coins
    ///  - confetti when you win
    /// It does not edit any existing script.
    /// </summary>
    public class FXManager : MonoBehaviour
    {
        private Canvas fxCanvas;
        private Transform hud; // the GameCanvas

        private PlayerInteraction player;
        private GameManager gm;
        private CoinManager coins;

        private int lastScore;
        private int lastBalance;
        private float nextScan;

        private float lastDepositTime;
        private int depositStack;

        private void Awake()
        {
            GameObject cgo = new GameObject("FXCanvas");
            cgo.transform.SetParent(transform, false);

            fxCanvas = cgo.AddComponent<Canvas>();
            fxCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            fxCanvas.sortingOrder = 70;

            CanvasScaler scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void OnDestroy()
        {
            if (player != null)
            {
                player.OnItemPickedUp -= HandlePickup;
                player.OnItemDeposited -= HandleDeposit;
            }
            if (gm != null)
            {
                gm.OnScoreChanged -= HandleScore;
                gm.OnStateChanged -= HandleState;
            }
            if (coins != null) coins.OnCoinsChanged -= HandleCoins;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 0.4f;

            Hook();
            AttachMarkers();
        }

        // ── Connect to the game's events (re-connects after a scene reload) ──
        private void Hook()
        {
            if (hud == null)
            {
                GameObject g = GameObject.Find("GameCanvas");
                hud = g != null ? g.transform : null;
            }

            PlayerInteraction p = FindObjectOfType<PlayerInteraction>();
            if (p != player)
            {
                if (player != null)
                {
                    player.OnItemPickedUp -= HandlePickup;
                    player.OnItemDeposited -= HandleDeposit;
                }
                player = p;
                if (player != null)
                {
                    player.OnItemPickedUp += HandlePickup;
                    player.OnItemDeposited += HandleDeposit;
                }
            }

            GameManager g2 = GameManager.Instance;
            if (g2 != gm)
            {
                if (gm != null)
                {
                    gm.OnScoreChanged -= HandleScore;
                    gm.OnStateChanged -= HandleState;
                }
                gm = g2;
                if (gm != null)
                {
                    lastScore = gm.CurrentScore;
                    gm.OnScoreChanged += HandleScore;
                    gm.OnStateChanged += HandleState;
                }
            }

            CoinManager c = CoinManager.Instance;
            if (c != coins)
            {
                if (coins != null) coins.OnCoinsChanged -= HandleCoins;
                coins = c;
                if (coins != null)
                {
                    lastBalance = coins.Balance;
                    coins.OnCoinsChanged += HandleCoins;
                }
            }
        }

        private void AttachMarkers()
        {
            TrashItem[] items = FindObjectsOfType<TrashItem>();
            for (int i = 0; i < items.Length; i++)
            {
                TrashMarker.Attach(items[i]);
            }
        }

        // ── Events ──────────────────────────────────────────────────────
        private void HandlePickup(TrashItem item)
        {
            if (item == null) return;
            GameFX.Burst(item.transform.position + Vector3.up * 0.3f, new Color(1f, 0.9f, 0.35f), 14, 2.4f, 0.14f, 0.6f, 0.3f);
        }

        private void HandleDeposit(bool correct, TrashItem item, RecyclingBin bin)
        {
            if (bin == null) return;

            // Several items deposited at once pop up one after another.
            float now = Time.unscaledTime;
            if (now - lastDepositTime > 0.25f) depositStack = 0;
            lastDepositTime = now;

            if (correct)
            {
                Vector3 pos = bin.transform.position + Vector3.up * 1.3f;
                if (depositStack == 0)
                {
                    GameFX.Burst(pos, new Color(0.35f, 1f, 0.5f), 26, 3.4f, 0.17f, 0.95f, 0.7f);
                }

                int points = item != null ? item.PointValue : 10;
                SpawnTextAtWorld(pos, "+" + points, new Color(0.45f, 1f, 0.55f), 56, depositStack * 0.14f, 120f);
            }

            depositStack++;
        }

        private void HandleScore(int score)
        {
            int old = lastScore;
            lastScore = score;

            if (score > old)
            {
                if (hud != null) UIPunch.PunchOn(hud.Find("Backdrop_Score"), 0.12f);
            }
            else if (score < old)
            {
                // The score went down: a wrong bin was used.
                RecyclingBin bin = NearestBin();
                Vector3 pos;
                if (bin != null) pos = bin.transform.position + Vector3.up * 1.3f;
                else if (player != null) pos = player.transform.position + Vector3.up * 2f;
                else pos = Vector3.zero;

                GameFX.Burst(pos, new Color(1f, 0.3f, 0.3f), 18, 2.6f, 0.15f, 0.8f, 0.8f);
                SpawnTextAtWorld(pos, "WRONG BIN  " + (score - old), new Color(1f, 0.4f, 0.4f), 48, 0f, 90f);
            }
        }

        private void HandleCoins(int balance)
        {
            int delta = balance - lastBalance;
            lastBalance = balance;
            if (delta <= 0 || hud == null) return;

            Transform pill = hud.Find("Backdrop_Coins");
            if (pill == null) return;

            UIPunch.PunchOn(pill, 0.14f);

            RectTransform prt = pill as RectTransform;
            float halfWidth = prt != null ? prt.rect.width * 0.5f * pill.lossyScale.x : 80f;
            Vector3 pos = pill.position + new Vector3(halfWidth + 70f * (Screen.height / 1080f), 0f, 0f);
            FloatingText.Spawn(fxCanvas.transform, pos, "+" + delta, new Color(1f, 0.85f, 0.2f), 44, 0.25f, 60f);
        }

        private void HandleState(GameState state)
        {
            if (state != GameState.Won || player == null) return;

            // Confetti above the player.
            Vector3 pos = player.transform.position + Vector3.up * 2.2f;
            GameFX.Burst(pos, new Color(1f, 0.85f, 0.2f), 40, 5f, 0.2f, 1.6f, 0.9f);
            GameFX.Burst(pos, new Color(0.35f, 1f, 0.5f), 40, 5f, 0.2f, 1.6f, 0.9f);
            GameFX.Burst(pos, new Color(0.4f, 0.7f, 1f), 40, 5f, 0.2f, 1.6f, 0.9f);
            GameFX.Burst(pos, new Color(1f, 0.45f, 0.7f), 40, 5f, 0.2f, 1.6f, 0.9f);
        }

        // ── Helpers ─────────────────────────────────────────────────────
        private void SpawnTextAtWorld(Vector3 world, string content, Color color, int size, float delay, float rise)
        {
            Camera cam = Camera.main;
            Vector3 screen;
            if (cam != null)
            {
                screen = cam.WorldToScreenPoint(world);
                if (screen.z <= 0f) screen = new Vector3(Screen.width * 0.5f, Screen.height * 0.6f, 0f);
            }
            else
            {
                screen = new Vector3(Screen.width * 0.5f, Screen.height * 0.6f, 0f);
            }

            screen.z = 0f;
            FloatingText.Spawn(fxCanvas.transform, screen, content, color, size, delay, rise);
        }

        private RecyclingBin NearestBin()
        {
            if (player == null) return null;

            RecyclingBin best = null;
            float bestDist = float.MaxValue;
            RecyclingBin[] bins = FindObjectsOfType<RecyclingBin>();
            for (int i = 0; i < bins.Length; i++)
            {
                float d = (bins[i].transform.position - player.transform.position).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = bins[i];
                }
            }
            return best;
        }
    }
}
