using UnityEngine;
using UnityEngine.UI;
using TrashRush.Core;
using TrashRush.Player;
using TrashRush.Recycling;
using TrashRush.Trash;

namespace TrashRush.UI
{
    /// <summary>Creates the how-to-play hints automatically (no scene setup needed).</summary>
    public static class HowToPlayBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (UnityEngine.Object.FindObjectOfType<HowToPlayHints>() != null) return;

            GameObject go = new GameObject("TrashRushHints");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<HowToPlayHints>();
        }
    }

    /// <summary>
    /// A small hint banner under the timer that teaches the game step by step:
    ///   1. controls + "follow the gold arrows"   (until you pick something up)
    ///   2. "take it to the matching bin"          (until you deposit correctly)
    ///   3. "nice work"                            (a few seconds, then it goes away)
    /// It can be switched off in Settings ("Show Hints"), for players who already know the game.
    /// It reads game events only, so no rules change.
    /// </summary>
    public class HowToPlayHints : MonoBehaviour
    {
        private enum Step { None, Move, Deposit, Done }

        private static readonly Color Gold = new Color(1f, 0.82f, 0.18f);

        // UI
        private CanvasGroup group;
        private RectTransform cardRt;
        private Text titleText;
        private Text messageText;
        private RectTransform keysRow;

        // State
        private GameManager gm;
        private PlayerInteraction player;
        private Step step = Step.None;
        private bool active;
        private float stepTime;
        private float alpha;
        private float nextScan;

        private void Awake()
        {
            BuildUI();
            group.alpha = 0f;
            cardRt.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            UnsubscribePlayer();
        }

        private void Update()
        {
            // New run (also after "Play Again"): decide if the hints should show.
            GameManager current = GameManager.Instance;
            if (current != gm)
            {
                gm = current;
                if (gm != null) StartRun();
                else active = false;
            }

            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + 0.5f;
                HookPlayer();
            }

            bool playing = gm != null && gm.CurrentState == GameState.Playing;
            if (active && playing) stepTime += Time.deltaTime; // stops while paused

            // Safety timeouts, so a hint never stays forever.
            if (active)
            {
                if (!GameSettings.ShowHints) Finish(); // switched off in Settings during the run

                if (step == Step.Move && stepTime > 40f) Finish();
                else if (step == Step.Deposit && stepTime > 60f) Finish();
                else if (step == Step.Done && stepTime > 5f) Finish();
            }

            float target = (active && playing && step != Step.None) ? 1f : 0f;
            alpha = Mathf.MoveTowards(alpha, target, Time.unscaledDeltaTime * 4f);
            group.alpha = alpha;

            bool visible = alpha > 0.01f;
            if (cardRt.gameObject.activeSelf != visible) cardRt.gameObject.SetActive(visible);
        }

        // ── Run and step handling ───────────────────────────────────────
        private void StartRun()
        {
            active = GameSettings.ShowHints;

            if (active)
            {
                GoToStep(Step.Move);
            }
            else
            {
                step = Step.None;
            }
        }

        private void Finish()
        {
            active = false;
            step = Step.None;
        }

        private void GoToStep(Step next)
        {
            step = next;
            stepTime = 0f;

            switch (next)
            {
                case Step.Move:
                    titleText.text = "HOW TO PLAY";
                    messageText.text = GameSettings.ShowTrashMarkers
                        ? "Follow the <color=#FFD52E>gold arrows</color> to find trash, walk up to it and press <b>E</b>."
                        : "Look around the park for trash, walk up to it and press <b>E</b>.";
                    keysRow.gameObject.SetActive(true);
                    SetCardHeight(176f, 43f, 44f);
                    break;

                case Step.Deposit:
                    titleText.text = "NEXT STEP";
                    messageText.text = "Take it to the bin that matches and press <b>E</b>:   " +
                        "<color=#4DA6FF>Blue</color> = Paper    <color=#FFD52E>Yellow</color> = Plastic    " +
                        "<color=#FF6060>Red</color> = Metal    <color=#55E070>Green</color> = Organic";
                    keysRow.gameObject.SetActive(false);
                    SetCardHeight(150f, 42f, 70f);
                    break;

                case Step.Done:
                    titleText.text = "NICE WORK!";
                    messageText.text = "Sort all the trash before the time runs out.";
                    keysRow.gameObject.SetActive(false);
                    SetCardHeight(112f, 30f, 44f);
                    break;
            }
        }

        private void SetCardHeight(float height, float messageY, float messageHeight)
        {
            cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, height);
            UITheme.Center(titleText.rectTransform, new Vector2(0f, height * 0.5f - 28f), new Vector2(900f, 34f));
            UITheme.Center(messageText.rectTransform, new Vector2(0f, -height * 0.5f + messageY), new Vector2(1100f, messageHeight));
        }

        // ── Game events ─────────────────────────────────────────────────
        private void HookPlayer()
        {
            PlayerInteraction p = FindObjectOfType<PlayerInteraction>();
            if (p == player) return;

            UnsubscribePlayer();
            player = p;
            if (player != null)
            {
                player.OnItemPickedUp += HandlePickup;
                player.OnItemDeposited += HandleDeposit;
            }
        }

        private void UnsubscribePlayer()
        {
            if (player == null) return;
            player.OnItemPickedUp -= HandlePickup;
            player.OnItemDeposited -= HandleDeposit;
        }

        private void HandlePickup(TrashItem item)
        {
            if (active && step == Step.Move) GoToStep(Step.Deposit);
        }

        private void HandleDeposit(bool correct, TrashItem item, RecyclingBin bin)
        {
            if (active && correct && (step == Step.Move || step == Step.Deposit)) GoToStep(Step.Done);
        }

        // ── UI construction ─────────────────────────────────────────────
        private void BuildUI()
        {
            GameObject cgo = new GameObject("HintsCanvas");
            cgo.transform.SetParent(transform, false);

            Canvas canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60; // above the HUD, below effects and menus

            CanvasScaler scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Card, hanging from the top of the screen, just under the timer.
            Image card = UITheme.MakeImage("HintCard", cgo.transform, new Color(0.04f, 0.07f, 0.11f, 0.86f), UITheme.Rounded(22));
            card.raycastTarget = false;
            cardRt = card.rectTransform;
            cardRt.anchorMin = new Vector2(0.5f, 1f);
            cardRt.anchorMax = new Vector2(0.5f, 1f);
            cardRt.pivot = new Vector2(0.5f, 1f);
            cardRt.anchoredPosition = new Vector2(0f, -125f);
            cardRt.sizeDelta = new Vector2(1180f, 176f);
            UITheme.AddShadow(card, new Color(0f, 0f, 0f, 0.5f), new Vector2(0f, -5f));
            Outline border = card.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.75f);
            border.effectDistance = new Vector2(2f, -2f);

            group = card.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            titleText = UITheme.MakeText(card.transform, "Title", "HOW TO PLAY", 22, Gold, FontStyle.Bold);
            titleText.raycastTarget = false;

            messageText = UITheme.MakeText(card.transform, "Message", "", 26, Color.white, FontStyle.Normal);
            messageText.raycastTarget = false;
            BuildKeysRow(card.transform);
            SetCardHeight(176f, 43f, 44f);
        }

        /// <summary>Key caps with labels:  [W][A][S][D] MOVE   [SHIFT] SPRINT   [E] PICK UP / DEPOSIT   [RIGHT MOUSE] LOOK</summary>
        private void BuildKeysRow(Transform parent)
        {
            GameObject rowGo = new GameObject("Keys", typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);
            keysRow = rowGo.GetComponent<RectTransform>();

            float x = 0f;
            x = AddKeyGroup(x, new[] { "W", "A", "S", "D" }, "MOVE");
            x += 40f;
            x = AddKeyGroup(x, new[] { "SHIFT" }, "SPRINT");
            x += 40f;
            x = AddKeyGroup(x, new[] { "E" }, "PICK UP / DEPOSIT");
            x += 40f;
            x = AddKeyGroup(x, new[] { "RIGHT MOUSE" }, "HOLD TO LOOK");

            // Center the row, and shrink it if it would be wider than the card.
            UITheme.Center(keysRow, new Vector2(0f, 12f), new Vector2(x, 56f));
            float fit = Mathf.Min(1f, 1120f / Mathf.Max(1f, x));
            keysRow.localScale = new Vector3(fit, fit, 1f);
        }

        private float AddKeyGroup(float startX, string[] keys, string label)
        {
            float x = startX;

            for (int i = 0; i < keys.Length; i++)
            {
                Image cap = UITheme.MakeImage("Key", keysRow, new Color(0.88f, 0.91f, 0.95f), UITheme.Rounded(10));
                cap.raycastTarget = false;
                UITheme.AddShadow(cap, new Color(0f, 0f, 0f, 0.55f), new Vector2(0f, -4f));

                Text keyText = UITheme.MakeText(cap.transform, "Label", keys[i], 20, new Color(0.10f, 0.14f, 0.20f), FontStyle.Bold);
                keyText.raycastTarget = false;
                Shadow textShadow = keyText.GetComponent<Shadow>();
                if (textShadow != null) textShadow.enabled = false; // dark text on a light cap needs no shadow

                float measured = Mathf.Max(keyText.preferredWidth, keys[i].Length * 13f); // fallback if the font is not measured yet
                float width = Mathf.Max(50f, measured + 28f);
                PlaceLeft(cap.rectTransform, x, width, 48f);
                UITheme.Stretch(keyText.rectTransform);

                x += width + 6f;
            }

            x += 8f;
            Text text = UITheme.MakeText(keysRow, label, label, 22, Color.white, FontStyle.Bold);
            text.raycastTarget = false;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            float labelWidth = Mathf.Max(text.preferredWidth, label.Length * 11f) + 6f; // fallback if the font is not measured yet
            PlaceLeft(text.rectTransform, x, labelWidth, 48f);

            return x + labelWidth;
        }

        private static void PlaceLeft(RectTransform rt, float x, float width, float height)
        {
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(x, 0f);
            rt.sizeDelta = new Vector2(width, height);
        }
    }
}
