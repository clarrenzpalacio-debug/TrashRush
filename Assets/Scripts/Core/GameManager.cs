using System;
using UnityEngine;
using TrashRush.Core;
using TrashRush.Trash;
using TrashRush.Objectives;
using TrashRush.Economy;
using TrashRush.Upgrade;
using TrashRush.Shop;
using TrashRush.Maps;

namespace TrashRush.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game State")]
        [SerializeField] private GameState currentState = GameState.Playing;
        [SerializeField] private float gameTime = 180f;
        private float timeRemaining;
        private int currentScore = 0;
        private int totalTrashCount = 0;
        private int sortedTrashCount = 0;

        public GameState CurrentState => currentState;
        public float TimeRemaining => timeRemaining;
        public int CurrentScore => currentScore;
        public int TotalTrashCount => totalTrashCount;
        public int SortedTrashCount => sortedTrashCount;

        public event Action<int> OnScoreChanged;
        public event Action<float> OnTimerTick;
        public event Action<GameState> OnStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            timeRemaining = gameTime;

            if (ObjectiveManager.Instance == null && FindObjectOfType<ObjectiveManager>() == null)
            {
                gameObject.AddComponent<ObjectiveManager>();
            }

            if (CoinManager.Instance == null && FindObjectOfType<CoinManager>() == null)
            {
                gameObject.AddComponent<CoinManager>();
            }

            if (FindObjectOfType<BagUpgradeManager>() == null)
            {
                gameObject.AddComponent<BagUpgradeManager>();
            }

            if (ShopManager.Instance == null && FindObjectOfType<ShopManager>() == null)
            {
                gameObject.AddComponent<ShopManager>();
            }

            if (MapProgressionManager.Instance == null && FindObjectOfType<MapProgressionManager>() == null)
            {
                gameObject.AddComponent<MapProgressionManager>();
            }
        }

        private void Start()
        {
            // Count total initial trash
            TrashItem[] allTrash = FindObjectsOfType<TrashItem>();
            totalTrashCount = allTrash.Length;

            if (ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.OnMissionCompleted += HandleMissionCompleted;
            }

            SetState(GameState.Playing);
        }

        private void OnDestroy()
        {
            if (ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.OnMissionCompleted -= HandleMissionCompleted;
            }
        }

        private void HandleMissionCompleted()
        {
            if (currentState != GameState.Playing) return;
            GameOver(true);
        }

        private void Update()
        {
            if (currentState == GameState.Playing)
            {
                timeRemaining -= Time.deltaTime;
                OnTimerTick?.Invoke(timeRemaining);

                if (timeRemaining <= 0)
                {
                    timeRemaining = 0;
                    GameOver(false);
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (UI.UIManager.Instance != null && UI.UIManager.Instance.HasActiveModalPanel())
                {
                    return;
                }

                if (currentState == GameState.Playing)
                    PauseGame();
                else if (currentState == GameState.Paused)
                    ResumeGame();
            }
        }

        public void SetState(GameState newState)
        {
            currentState = newState;
            OnStateChanged?.Invoke(currentState);
        }

        public void ProcessRecycle(bool isCorrect, TrashItem item, TrashCategory binCategory)
        {
            if (currentState != GameState.Playing) return;

            if (isCorrect)
            {
                sortedTrashCount++;
                currentScore += 10;
                if (CoinManager.Instance != null)
                {
                    CoinManager.Instance.RegisterRecycleReward(item);
                }
            }
            else
            {
                currentScore = Mathf.Max(0, currentScore - 5);
            }

            OnScoreChanged?.Invoke(currentScore);
        }

        public void PauseGame()
        {
            if (currentState == GameState.Won || currentState == GameState.Lost) return;
            SetState(GameState.Paused);
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void ResumeGame()
        {
            SetState(GameState.Playing);
            Time.timeScale = 1f;
        }

        public void GameOver(bool victory)
        {
            if (currentState == GameState.Won || currentState == GameState.Lost) return;

            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            SetState(victory ? GameState.Won : GameState.Lost);
            if (Audio.AudioManager.Instance != null)
            {
                Audio.AudioManager.Instance.PlaySFX(victory ? Audio.AudioManager.SFXType.Victory : Audio.AudioManager.SFXType.GameOver);
            }
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToMainMenu()
        {
            if (Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                Save.SaveManager.SaveAll();
                Time.timeScale = 1f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            }
            else
            {
                Debug.LogWarning("[GameManager] Main Menu scene does not exist in Build Settings yet.");
            }
        }
    }
}
