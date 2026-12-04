using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// MainMenuController — Điều phối Màn Hình Chính (MainMenu):
/// - Tự tìm và gắn sự kiện duy nhất (chống trùng lặp persistent + runtime listener) cho 4 nút chính.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip buttonClickSound;

    [Header("Panels / Modals (Optional)")]
    [SerializeField] private GameObject settingsPanel;

    private Canvas rootCanvas;

    private void Start()
    {
        rootCanvas = FindRootCanvas();

        // 1. Tự tìm nút StartRunButton / NewGameButton và wire up sạch
        GameObject startGo = FindFirstButtonObject("StartRunButton", "NewGameButton");
        if (startGo != null)
        {
            BindButtonSingleListener(startGo.GetComponent<Button>(), OnNewGameClicked);
        }

        // 2. Tự tìm CONTINUE
        GameObject contGo = FindFirstButtonObject("ContinueButton");
        if (contGo != null)
        {
            BindButtonSingleListener(contGo.GetComponent<Button>(), OnContinueClicked);
        }

        // 3. Tự tìm SETTINGS
        GameObject settingGo = FindFirstButtonObject("SettingButton", "SettingsButton", "CodexButton");
        if (settingGo != null)
        {
            BindButtonSingleListener(settingGo.GetComponent<Button>(), OnSettingClicked);
        }

        // 4. Tự tìm QUIT / EXIT
        GameObject exitGo = FindFirstButtonObject("ExitButton", "Exitbutton", "QuitButton");
        if (exitGo != null)
        {
            BindButtonSingleListener(exitGo.GetComponent<Button>(), OnExitClicked);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (SettingsModalUI.WasEscapeConsumedThisFrame || SettingsModalUI.IsAnyModalOpen)
            {
                return;
            }
            OnSettingClicked();
        }
    }

    /// <summary>
    /// Tắt toàn bộ persistent listeners có sẵn trong Inspector trước khi đăng ký runtime listener
    /// để ngăn lỗi gọi hàm 2 lần trong cùng 1 lần nhấp chuột.
    /// </summary>
    private static void BindButtonSingleListener(Button btn, UnityAction action)
    {
        if (btn == null || action == null) return;

        int persistentCount = btn.onClick.GetPersistentEventCount();
        for (int i = 0; i < persistentCount; i++)
        {
            btn.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
        }

        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    private static Canvas FindRootCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>();
        Canvas fallback = null;
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas c = canvases[i];
            if (c == null || !c.isActiveAndEnabled) continue;
            if (c.isRootCanvas) return c;
            if (fallback == null) fallback = c;
        }
        return fallback;
    }

    private static GameObject FindFirstButtonObject(params string[] names)
    {
        for (int i = 0; i < names.Length; i++)
        {
            GameObject found = GameObject.Find(names[i]);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    private void PlayClickSound()
    {
        if (audioSource != null && buttonClickSound != null)
        {
            audioSource.PlayOneShot(buttonClickSound);
        }
        else
        {
            AudioManager.ResolveInstance().PlayButtonClick();
        }
    }

    // 1. New Game
    public void OnNewGameClicked()
    {
        PlayClickSound();
        Debug.Log("[MainMenu] Starting New Game / Run...");

        GameManager gameManager = GameManager.ResolveInstance();
        if (gameManager == null)
        {
            Debug.LogError("[MainMenu] No GameManager found in the active scene. Add the configured GameManager from MainMenu.unity.");
            return;
        }

        gameManager.StartNewRun();
    }

    // Backward compatibility for existing OnStartRunClicked hookup
    public void OnStartRunClicked() => OnNewGameClicked();

    // 2. Continue
    public void OnContinueClicked()
    {
        PlayClickSound();
        GameManager gameManager = GameManager.ResolveInstance();
        if (gameManager != null && gameManager.playerCurrentHP > 0 && gameManager.currentStageIndex > 0)
        {
            if (gameManager.lastClearedStageIndex > 0 && !gameManager.isRunVictory)
            {
                Debug.Log($"[MainMenu] Continuing current run at StageMap (Next Stage {gameManager.currentStageIndex}, HP: {gameManager.playerCurrentHP}/{gameManager.playerMaxHP})...");
                gameManager.LoadStageMapScene();
            }
            else
            {
                Debug.Log($"[MainMenu] Continuing current run at Stage {gameManager.currentStageIndex} (HP: {gameManager.playerCurrentHP}/{gameManager.playerMaxHP})...");
                gameManager.LoadCombatScene();
            }
        }
        else if (gameManager != null)
        {
            Debug.Log("[MainMenu] Starting / Resuming Run at Stage 1...");
            gameManager.StartNewRun();
        }
    }

    // 3. Settings
    public void OnSettingClicked()
    {
        PlayClickSound();
        Debug.Log("[MainMenu] Settings button clicked!");
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(!settingsPanel.activeSelf);
            return;
        }

        if (rootCanvas == null) rootCanvas = FindRootCanvas();
        SettingsModalUI.ToggleOrCreate(
            rootCanvas != null ? rootCanvas.transform : null,
            SettingsModalUI.SettingsContext.MainMenu);
    }

    // Backward compatibility for existing OnSettingsClicked
    public void OnSettingsClicked() => OnSettingClicked();

    // 4. Exit
    public void OnExitClicked()
    {
        PlayClickSound();
        Debug.Log("[MainMenu] Quit game requested.");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Backward compatibility for existing OnQuitClicked
    public void OnQuitClicked() => OnExitClicked();
}
