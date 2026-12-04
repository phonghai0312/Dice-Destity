using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public partial class SimpleCombatManager
{
    private void ApplyRedesignedCombatLayout()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        Transform root = canvas.transform;
        CombatArenaLayout.StyleHeader(root);
        playerTargetRing = CombatArenaLayout.StylePlayer(root, playerEntity != null ? playerEntity.transform : null, playerHPFill, playerHPLabel);
        CombatArenaLayout.StyleEnemy(root, enemyEntity != null ? enemyEntity.transform : null, enemyHPFill, enemyHPLabel,
            enemyNameLabel, out enemyTargetRing, out enemyIntentBgImage, out enemyIntentOutline);
        CombatArenaLayout.StyleTray(root, diceSlots, rerollButton, undoButton, endTurnButton);
    }

    private void EnsureRuntimeCombatOverlays()
    {
        Canvas rootCanvas = FindAnyObjectByType<Canvas>();
        if (rootCanvas == null) return;

        // 1. Nhãn trạng thái & Giáp của Player (đặt ngay dưới Thanh Máu Hiệp Sĩ, không đè lên tên)
        if (playerEntity != null && playerStatusLabel == null)
        {
            GameObject pBadgeBg = CreateStatusPillPanel(
                rootCanvas.transform,
                "PlayerStatusPanel",
                new Vector2(-450f, -195f),
                new Vector2(340f, 34f),
                new Color(0.08f, 0.09f, 0.14f, 0.95f));
            CombatArenaLayout.EnsureOutline(pBadgeBg, new Color(0.75f, 0.58f, 0.22f, 0.85f), 1.2f);

            playerStatusLabel = CreateOverlayLabel(
                pBadgeBg.transform,
                "PlayerStatusBadge",
                Vector2.zero,
                new Vector2(330f, 32f),
                16.5f,
                new Color(0.68f, 0.92f, 1f, 1f));
        }

        // 2. Nhãn trạng thái & Giáp của Enemy (đặt ngay dưới Thanh Máu Quái Vật)
        if (enemyEntity != null && enemyStatusLabel == null)
        {
            GameObject eBadgeBg = CreateStatusPillPanel(
                rootCanvas.transform,
                "EnemyStatusPanel",
                new Vector2(450f, -195f),
                new Vector2(340f, 34f),
                new Color(0.08f, 0.09f, 0.14f, 0.95f));
            CombatArenaLayout.EnsureOutline(eBadgeBg, new Color(0.75f, 0.58f, 0.22f, 0.85f), 1.2f);

            enemyStatusLabel = CreateOverlayLabel(
                eBadgeBg.transform,
                "EnemyStatusBadge",
                Vector2.zero,
                new Vector2(330f, 32f),
                16.5f,
                new Color(1f, 0.88f, 0.55f, 1f));
        }

        // 3. Banner Ý Định Quái Vật (Enemy Intent)
        GameObject sceneIntentTextGo = GameObject.Find("IntentText");
        if (sceneIntentTextGo != null && tmpType != null)
        {
            enemyIntentLabel = sceneIntentTextGo.GetComponent(tmpType);
            tmpType.GetProperty("fontSize")?.SetValue(enemyIntentLabel, 17.5f);
            tmpType.GetProperty("color")?.SetValue(enemyIntentLabel, new Color(1f, 0.94f, 0.78f, 1f));
        }
        else if (enemyEntity != null && enemyIntentLabel == null)
        {
            GameObject intentBg = new GameObject("EnemyIntentBanner");
            intentBg.transform.SetParent(rootCanvas.transform, false);
            RectTransform bgRt = intentBg.AddComponent<RectTransform>();
            bgRt.anchoredPosition = new Vector2(450f, 262f);
            bgRt.sizeDelta = new Vector2(390f, 44f);

            enemyIntentBgImage = intentBg.AddComponent<Image>();
            enemyIntentBgImage.color = new Color(0.09f, 0.09f, 0.14f, 0.92f);
            enemyIntentBgImage.raycastTarget = false;

            enemyIntentOutline = CombatArenaLayout.EnsureOutline(intentBg, new Color(0.95f, 0.35f, 0.25f, 0.9f), 1.5f);

            enemyIntentLabel = CreateOverlayLabel(
                intentBg.transform,
                "IntentText",
                Vector2.zero,
                new Vector2(376f, 40f),
                17.5f,
                new Color(1f, 0.94f, 0.78f, 1f));
        }

        // 4. Huy hiệu Tiến Trình Hành Trình 3 Ải ở Góc Trái Đỉnh
        if (stageProgressLabel == null)
        {
            GameObject progBg = CreateStatusPillPanel(
                rootCanvas.transform,
                "StageProgressBanner",
                new Vector2(-650f, 498f),
                new Vector2(460f, 38f),
                new Color(0.72f, 0.55f, 0.18f, 0.65f));

            stageProgressLabel = CreateOverlayLabel(
                progBg.transform,
                "StageProgressText",
                Vector2.zero,
                new Vector2(445f, 34f),
                15.5f,
                new Color(0.95f, 0.9f, 0.75f, 1f));

            progBg.SetActive(false);
        }

        // 5. Panel Tooltip Chiến Thuật nằm ngay trên Khay Xúc Xắc (DiceTray)
        if (tooltipPanel == null)
        {
            tooltipPanel = new GameObject("DiceTooltipBanner");
            tooltipPanel.transform.SetParent(rootCanvas.transform, false);
            RectTransform rt = tooltipPanel.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 218f);
            rt.sizeDelta = new Vector2(1020f, 42f);

            Image bg = tooltipPanel.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.14f, 0.93f);
            bg.raycastTarget = false;
            CombatArenaLayout.EnsureOutline(tooltipPanel, new Color(0.75f, 0.6f, 0.22f, 0.65f), 1.2f);

            tooltipLabel = CreateOverlayLabel(
                tooltipPanel.transform,
                "TooltipText",
                Vector2.zero,
                new Vector2(996f, 38f),
                16.5f,
                new Color(0.92f, 0.96f, 1f, 1f));

            SetDefaultHintText();
        }

        // 6. Tạo nút UNDO đặt ngang hàng với nút RE-ROLL trong Khay Xúc Xắc
        if (undoButton == null && rerollButton != null)
        {
            GameObject undoObj = Instantiate(rerollButton.gameObject, rerollButton.transform.parent);
            undoObj.name = "UndoButton";
            RectTransform undoRt = undoObj.GetComponent<RectTransform>();
            if (undoRt != null)
            {
                undoRt.anchorMin = new Vector2(0.5f, 0f);
                undoRt.anchorMax = new Vector2(0.5f, 0f);
                undoRt.pivot = new Vector2(0.5f, 0.5f);
                undoRt.anchoredPosition = new Vector2(710f, 146f);
                undoRt.sizeDelta = new Vector2(178f, 48f);
            }
            CombatArenaLayout.EnsureOutline(undoObj, new Color(0.85f, 0.65f, 0.25f, 0.75f), 1.2f);

            undoButton = undoObj.GetComponent<Button>();
            undoButton.onClick.RemoveAllListeners();
            UpdateButtonCaption(undoButton, "UNDO (0) [Z]");
        }

        // 7. Cụm Thanh Năng Lượng (10 vạch Energy Pips) & 2 Kỹ Năng Nhân Vật (Skill Thường & Skill Tối Thượng)
        if (characterSkillBarUI == null)
        {
            characterSkillBarUI = rootCanvas.GetComponentInChildren<CharacterSkillBarUI>(true);
            if (characterSkillBarUI == null)
            {
                characterSkillBarUI = gameObject.AddComponent<CharacterSkillBarUI>();
            }
            characterSkillBarUI.Initialize(this, playerEntity, rootCanvas.transform);
        }

        // 8. Nút Truy Cập Nhanh Bách Khoa Xúc Xắc (Codex) & Menu Tạm Dừng [ESC]
        PauseMenuUI.AttachToCanvas(rootCanvas.transform);
    }

    private Button CreateSkillButton(
        Transform parent,
        string name,
        Vector2 anchoredPos,
        Vector2 size,
        Color bgColor,
        Color outlineColor,
        UnityEngine.Events.UnityAction onClickAction)
    {
        GameObject btnGo = new GameObject(name);
        btnGo.transform.SetParent(parent, false);
        RectTransform rt = btnGo.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image img = btnGo.AddComponent<Image>();
        img.color = bgColor;
        CombatArenaLayout.EnsureOutline(btnGo, outlineColor, 1.4f);

        Button btn = btnGo.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClickAction);

        CreateOverlayLabel(
            btnGo.transform,
            "SkillCaption",
            Vector2.zero,
            size - new Vector2(10f, 4f),
            13.5f,
            Color.white);

        return btn;
    }

    private GameObject CreateStatusPillPanel(
        Transform parent,
        string name,
        Vector2 anchoredPos,
        Vector2 size,
        Color outlineColor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image bg = go.AddComponent<Image>();
        bg.color = new Color(0.06f, 0.07f, 0.12f, 0.88f);
        bg.raycastTarget = false;

        CombatArenaLayout.EnsureOutline(go, outlineColor, 1.2f);
        return go;
    }

    private Component CreateOverlayLabel(
        Transform parent,
        string name,
        Vector2 anchoredPos,
        Vector2 size,
        float fontSize,
        Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        if (tmpType != null)
        {
            Component tmp = go.AddComponent(tmpType);
            tmpType.GetProperty("fontSize")?.SetValue(tmp, fontSize);
            tmpType.GetProperty("color")?.SetValue(tmp, color);
            tmpType.GetProperty("alignment")?.SetValue(tmp, 514); // Center
            tmpType.GetProperty("raycastTarget")?.SetValue(tmp, false);
            return tmp;
        }

        return null;
    }
}
