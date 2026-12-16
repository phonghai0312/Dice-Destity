using UnityEngine;
using UnityEngine.SceneManagement;

public partial class GameManager
{
    /// <summary>Chuẩn bị tiến trình khi mở bản đồ, kể cả lúc chạy trực tiếp scene StageMap.</summary>
    public void PrepareStageMap()
    {
        EnsureDiceBagInitialized();

#if UNITY_EDITOR
        // Nếu người chơi mở trực tiếp scene StageMap trong Editor để test khi chưa đánh trận nào
        if (lastClearedStageIndex == 0 && currentStageIndex <= 1 && !isRunVictory)
        {
            lastClearedStageIndex = 1;
            heroMapStageIndex = 1;
            currentStageIndex = 2;
            highestUnlockedStageIndex = 2;
            pendingForgeUpgrades = Mathf.Max(1, pendingForgeUpgrades);
        }
#endif
    }

    public void SetMapPosition(int mapPosition)
    {
        heroMapStageIndex = mapPosition;
    }

    /// <summary>Ghi lại vị trí bản đồ và ải được chọn trước khi vào trận.</summary>
    public void EnterStage(int stageIndex, int mapPosition)
    {
        currentStageIndex = stageIndex;
        heroMapStageIndex = mapPosition;
        LoadCombatScene();
    }

    /// <summary>Chuyển sang màn chiến đấu; dữ liệu tiến trình quyết định quái của ải.</summary>
    public void LoadCombatScene()   => SceneManager.LoadScene(GameScenes.Combat);
    /// <summary>Mở bản đồ để người chơi tiếp tục hành trình sau trận.</summary>
    public void LoadStageMapScene() => SceneManager.LoadScene(GameScenes.StageMap);
    /// <summary>Mở xưởng rèn để người chơi điều chỉnh bộ xúc xắc.</summary>
    public void LoadForgeScene()    => SceneManager.LoadScene(GameScenes.Forge);
    /// <summary>Chuyển về màn hình menu chính.</summary>
    public void LoadMainMenu()      => SceneManager.LoadScene(GameScenes.MainMenu);

    /// <summary>Luồng dự phòng ghi nhận thắng ải hiện tại rồi mở bản đồ.</summary>
    public void OnEnemyDefeated()
    {
        CompleteStage(currentStageIndex, playerCurrentHP, out _);
        LoadStageMapScene();
    }

    /// <summary>Ghi nhận thắng ải một lần, giữ HP còn lại và mở ô xúc xắc nếu còn ải tiếp theo.</summary>
    public int CompleteStage(int clearedStage, int remainingHP, out int firstUnlockedSlot)
    {
        firstUnlockedSlot = -1;
        if (clearedStage <= lastClearedStageIndex) return 0;

        int totalStages = GetTotalStages();
        playerCurrentHP = remainingHP;
        lastClearedStageIndex = clearedStage;
        heroMapStageIndex = clearedStage;
        pendingForgeUpgrades = Mathf.Max(1, pendingForgeUpgrades + 1);
        cachedForgeRewards.Clear();
        isRunVictory = clearedStage >= totalStages;
        if (isRunVictory)
        {
            highestUnlockedStageIndex = totalStages;
            return 0;
        }

        currentStageIndex = clearedStage + 1;
        highestUnlockedStageIndex = Mathf.Max(highestUnlockedStageIndex, currentStageIndex);
        return UnlockOneSlotOnAllDice(out firstUnlockedSlot);
    }
}
