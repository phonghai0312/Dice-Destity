using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

internal static class CombatArenaLayout
{
    private static Sprite cachedSoftOvalSprite;
    private static readonly System.Type tmpType = typeof(TMPro.TextMeshProUGUI);

    internal static void StyleHeader(Transform canvasTr)
    {
        EnsureSoftOvalSprite();

        // 1. Làm dịu lớp phủ tối (DarkOverlay) để hình nền hầm ngục sắc nét và có chiều sâu hơn
        Transform darkOverlayTr = canvasTr.Find("DarkOverlay");
        if (darkOverlayTr != null)
        {
            Image darkImg = darkOverlayTr.GetComponent<Image>();
            if (darkImg != null)
            {
                darkImg.color = new Color(0.04f, 0.05f, 0.09f, 0.24f);
                darkImg.raycastTarget = false;
            }
        }

        // Ẩn các phần tử trang trí tĩnh cũ gây rối bố cục
        DeactivateIfFound(canvasTr, "CandleL");
        DeactivateIfFound(canvasTr, "CandleR");
        DeactivateIfFound(canvasTr, "VS");
        DeactivateIfFound(canvasTr, "HeroTagGuard");
        DeactivateIfFound(canvasTr, "HeroTagBurn");
        DeactivateIfFound(canvasTr, "EnemyTagEnraged");
        DeactivateIfFound(canvasTr, "Hero_HP_Tag");
        DeactivateIfFound(canvasTr, "Enemy_HP_Tag");

        // 2. PHÂN KHU 1: TOP HEADER BAR (TurnBadge + Tiến trình Ải + Nút về Menu)
        Transform turnBadgeTr = canvasTr.Find("TurnBadge");
        if (turnBadgeTr != null)
        {
            RectTransform tbRt = turnBadgeTr.GetComponent<RectTransform>();
            if (tbRt != null)
            {
                tbRt.anchorMin = new Vector2(0.5f, 1f);
                tbRt.anchorMax = new Vector2(0.5f, 1f);
                tbRt.pivot = new Vector2(0.5f, 1f);
                tbRt.anchoredPosition = new Vector2(0f, -18f);
                tbRt.sizeDelta = new Vector2(540f, 46f);
            }
            Image tbImg = turnBadgeTr.GetComponent<Image>();
            if (tbImg != null)
            {
                tbImg.color = new Color(0.07f, 0.08f, 0.14f, 0.94f);
            }
            EnsureOutline(turnBadgeTr.gameObject, new Color(0.85f, 0.65f, 0.18f, 0.85f), 1.5f);
        }

    }

    internal static Image StylePlayer(Transform canvasTr, Transform player, Image playerHPFill, Component playerHPLabel)
    {
        Image playerTargetRing = null;
        // 3. PHÂN KHU 2: SÀN ĐẤU ĐỐI KHÁNG (HIỆP SĨ BÊN TRÁI - QUÁI VẬT BÊN PHẢI)
        // --- 3A. HIỆP SĨ (PlayerArea) ---
        if (player != null)
        {
            RectTransform pAreaRt = player.GetComponent<RectTransform>();
            if (pAreaRt != null)
            {
                pAreaRt.anchorMin = new Vector2(0.5f, 0.5f);
                pAreaRt.anchorMax = new Vector2(0.5f, 0.5f);
                pAreaRt.pivot = new Vector2(0.5f, 0.5f);
                pAreaRt.anchoredPosition = new Vector2(-450f, 70f);
                pAreaRt.sizeDelta = new Vector2(290f, 340f);
            }

            CleanCharacterFrameBox(player);
            CreateCharacterPedestalAndHighlight(
                player,
                new Color(0.25f, 0.82f, 1f, 0f),
                out playerTargetRing);
        }

        // Cụm HUD Hiệp Sĩ đặt ngay dưới chân Hiệp Sĩ
        Transform heroLabelTr = canvasTr.Find("HeroLabel");
        if (heroLabelTr != null)
        {
            RectTransform hlRt = heroLabelTr.GetComponent<RectTransform>();
            hlRt.anchorMin = new Vector2(0.5f, 0.5f);
            hlRt.anchorMax = new Vector2(0.5f, 0.5f);
            hlRt.pivot = new Vector2(0.5f, 0.5f);
            hlRt.anchoredPosition = new Vector2(-450f, -124f);
            hlRt.sizeDelta = new Vector2(320f, 30f);

            if (tmpType != null)
            {
                Component tmp = heroLabelTr.GetComponent(tmpType);
                if (tmp != null) tmpType.GetProperty("text")?.SetValue(tmp, "HIỆP SĨ BẤT KHUẤT");
                tmpType.GetProperty("fontSize")?.SetValue(tmp, 19f);
                tmpType.GetProperty("color")?.SetValue(tmp, new Color(0.96f, 0.84f, 0.45f, 1f));
                tmpType.GetProperty("alignment")?.SetValue(tmp, 514);
            }
        }

        Transform heroHpBgTr = canvasTr.Find("Hero_HPBg");
        if (heroHpBgTr != null)
        {
            RectTransform hpBgRt = heroHpBgTr.GetComponent<RectTransform>();
            hpBgRt.anchorMin = new Vector2(0.5f, 0.5f);
            hpBgRt.anchorMax = new Vector2(0.5f, 0.5f);
            hpBgRt.pivot = new Vector2(0.5f, 0.5f);
            hpBgRt.anchoredPosition = new Vector2(-450f, -158f);
            hpBgRt.sizeDelta = new Vector2(300f, 26f);

            Image bgImg = heroHpBgTr.GetComponent<Image>();
            if (bgImg != null) bgImg.color = new Color(0.08f, 0.09f, 0.14f, 0.95f);
            EnsureOutline(heroHpBgTr.gameObject, new Color(0.75f, 0.58f, 0.18f, 0.8f), 1.5f);
        }

        if (playerHPFill != null)
        {
            playerHPFill.color = new Color(0.2f, 0.78f, 0.38f, 1f);
        }

        if (playerHPLabel != null)
        {
            RectTransform hpLblRt = playerHPLabel.GetComponent<RectTransform>();
            if (hpLblRt != null)
            {
                hpLblRt.anchorMin = new Vector2(0.5f, 0.5f);
                hpLblRt.anchorMax = new Vector2(0.5f, 0.5f);
                hpLblRt.pivot = new Vector2(0.5f, 0.5f);
                hpLblRt.anchoredPosition = new Vector2(-450f, -158f);
                hpLblRt.sizeDelta = new Vector2(300f, 26f);
                hpLblRt.SetAsLastSibling();
            }
            if (tmpType != null)
            {
                tmpType.GetProperty("fontSize")?.SetValue(playerHPLabel, 16.5f);
                tmpType.GetProperty("color")?.SetValue(playerHPLabel, Color.white);
                tmpType.GetProperty("alignment")?.SetValue(playerHPLabel, 514);
            }
        }

        return playerTargetRing;
    }

    internal static void StyleEnemy(Transform canvasTr, Transform enemy, Image enemyHPFill, Component enemyHPLabel,
        Component enemyNameLabel, out Image enemyTargetRing, out Image enemyIntentBgImage, out Outline enemyIntentOutline)
    {
        enemyTargetRing = null;
        enemyIntentBgImage = null;
        enemyIntentOutline = null;
        // --- 3B. QUÁI VẬT (EnemyArea) ---
        if (enemy != null)
        {
            RectTransform eAreaRt = enemy.GetComponent<RectTransform>();
            if (eAreaRt != null)
            {
                eAreaRt.anchorMin = new Vector2(0.5f, 0.5f);
                eAreaRt.anchorMax = new Vector2(0.5f, 0.5f);
                eAreaRt.pivot = new Vector2(0.5f, 0.5f);
                eAreaRt.anchoredPosition = new Vector2(450f, 70f);
                eAreaRt.sizeDelta = new Vector2(300f, 340f);
            }

            CleanCharacterFrameBox(enemy);
            CreateCharacterPedestalAndHighlight(
                enemy,
                new Color(1f, 0.35f, 0.25f, 0f),
                out enemyTargetRing);
        }

        // Đưa Banner Ý Định Quái Vật (IntentBadge) lên phía trên đỉnh đầu Quái Vật
        Transform intentBadgeTr = canvasTr.Find("IntentBadge");
        if (intentBadgeTr != null)
        {
            RectTransform ibRt = intentBadgeTr.GetComponent<RectTransform>();
            ibRt.anchorMin = new Vector2(0.5f, 0.5f);
            ibRt.anchorMax = new Vector2(0.5f, 0.5f);
            ibRt.pivot = new Vector2(0.5f, 0.5f);
            ibRt.anchoredPosition = new Vector2(450f, 262f);
            ibRt.sizeDelta = new Vector2(390f, 44f);

            enemyIntentBgImage = intentBadgeTr.GetComponent<Image>();
            if (enemyIntentBgImage != null)
            {
                enemyIntentBgImage.color = new Color(0.11f, 0.08f, 0.14f, 0.94f);
            }
            enemyIntentOutline = EnsureOutline(intentBadgeTr.gameObject, new Color(0.95f, 0.32f, 0.25f, 0.9f), 1.5f);
        }

        // Cụm HUD Quái Vật đặt ngay dưới chân Quái Vật (đối xứng với Hiệp Sĩ)
        if (enemyNameLabel != null)
        {
            RectTransform elRt = enemyNameLabel.GetComponent<RectTransform>();
            if (elRt != null)
            {
                elRt.anchorMin = new Vector2(0.5f, 0.5f);
                elRt.anchorMax = new Vector2(0.5f, 0.5f);
                elRt.pivot = new Vector2(0.5f, 0.5f);
                elRt.anchoredPosition = new Vector2(450f, -124f);
                elRt.sizeDelta = new Vector2(350f, 30f);
            }
            if (tmpType != null)
            {
                tmpType.GetProperty("fontSize")?.SetValue(enemyNameLabel, 19f);
                tmpType.GetProperty("color")?.SetValue(enemyNameLabel, new Color(1f, 0.75f, 0.45f, 1f));
                tmpType.GetProperty("alignment")?.SetValue(enemyNameLabel, 514);
            }
        }

        Transform enemyHpBgTr = canvasTr.Find("Enemy_HPBg");
        if (enemyHpBgTr != null)
        {
            RectTransform eHpBgRt = enemyHpBgTr.GetComponent<RectTransform>();
            eHpBgRt.anchorMin = new Vector2(0.5f, 0.5f);
            eHpBgRt.anchorMax = new Vector2(0.5f, 0.5f);
            eHpBgRt.pivot = new Vector2(0.5f, 0.5f);
            eHpBgRt.anchoredPosition = new Vector2(450f, -158f);
            eHpBgRt.sizeDelta = new Vector2(300f, 26f);

            Image bgImg = enemyHpBgTr.GetComponent<Image>();
            if (bgImg != null) bgImg.color = new Color(0.08f, 0.09f, 0.14f, 0.95f);
            EnsureOutline(enemyHpBgTr.gameObject, new Color(0.85f, 0.28f, 0.25f, 0.8f), 1.5f);
        }

        if (enemyHPFill != null)
        {
            enemyHPFill.color = new Color(0.86f, 0.22f, 0.22f, 1f);
        }

        if (enemyHPLabel != null)
        {
            RectTransform eHpLblRt = enemyHPLabel.GetComponent<RectTransform>();
            if (eHpLblRt != null)
            {
                eHpLblRt.anchorMin = new Vector2(0.5f, 0.5f);
                eHpLblRt.anchorMax = new Vector2(0.5f, 0.5f);
                eHpLblRt.pivot = new Vector2(0.5f, 0.5f);
                eHpLblRt.anchoredPosition = new Vector2(450f, -158f);
                eHpLblRt.sizeDelta = new Vector2(300f, 26f);
                eHpLblRt.SetAsLastSibling();
            }
            if (tmpType != null)
            {
                tmpType.GetProperty("fontSize")?.SetValue(enemyHPLabel, 16.5f);
                tmpType.GetProperty("color")?.SetValue(enemyHPLabel, Color.white);
                tmpType.GetProperty("alignment")?.SetValue(enemyHPLabel, 514);
            }
        }

    }

    internal static void StyleTray(Transform canvasTr, List<GameObject> diceSlots, Button rerollButton, Button undoButton, Button endTurnButton)
    {
        // 4. PHÂN KHU 4: KHAY XÚC XẮC & BẢNG ĐIỀU KHIỂN ĐÁY MÀN HÌNH (DiceTray)
        Transform diceTrayTr = canvasTr.Find("DiceTray");
        if (diceTrayTr != null)
        {
            RectTransform trayRt = diceTrayTr.GetComponent<RectTransform>();
            if (trayRt != null)
            {
                trayRt.anchorMin = new Vector2(0f, 0f);
                trayRt.anchorMax = new Vector2(1f, 0f);
                trayRt.pivot = new Vector2(0.5f, 0f);
                trayRt.anchoredPosition = Vector2.zero;
                trayRt.sizeDelta = new Vector2(0f, 212f);
            }

            Image trayImg = diceTrayTr.GetComponent<Image>();
            if (trayImg != null)
            {
                trayImg.color = new Color(0.06f, 0.06f, 0.1f, 0.95f);
            }

            // Cột Trái: Tiêu đề Khay Xúc Xắc & Hướng dẫn thao tác
            Transform trayLabelTr = diceTrayTr.Find("DiceTrayLabel");
            if (trayLabelTr != null)
            {
                RectTransform tlRt = trayLabelTr.GetComponent<RectTransform>();
                tlRt.anchorMin = new Vector2(0f, 1f);
                tlRt.anchorMax = new Vector2(0f, 1f);
                tlRt.pivot = new Vector2(0f, 1f);
                tlRt.anchoredPosition = new Vector2(42f, -22f);
                tlRt.sizeDelta = new Vector2(380f, 32f);

                if (tmpType != null)
                {
                    Component tmp = trayLabelTr.GetComponent(tmpType);
                    if (tmp != null) tmpType.GetProperty("text")?.SetValue(tmp, "KHAY XÚC XẮC CHIẾN THUẬT");
                    tmpType.GetProperty("fontSize")?.SetValue(tmp, 18f);
                    tmpType.GetProperty("color")?.SetValue(tmp, new Color(0.95f, 0.78f, 0.32f, 1f));
                }
            }

            // Gỡ bỏ hoàn toàn dòng chữ hướng dẫn thao tác khỏi khay xúc xắc
            Transform oldGuide = diceTrayTr.Find("TrayControlGuide");
            if (oldGuide != null) oldGuide.gameObject.SetActive(false);
        }

        // Cột Giữa: Căn giữa 3 Ô Xúc Xắc (Slot 0, 1, 2) tại (-160, 0, +160)
        float[] slotXPositions = { -160f, 0f, 160f };
        for (int i = 0; i < diceSlots.Count; i++)
        {
            if (diceSlots[i] == null) continue;
            RectTransform slotRt = diceSlots[i].GetComponent<RectTransform>();
            if (slotRt != null)
            {
                slotRt.anchorMin = new Vector2(0.5f, 0f);
                slotRt.anchorMax = new Vector2(0.5f, 0f);
                slotRt.pivot = new Vector2(0.5f, 0.5f);
                float posX = i < slotXPositions.Length ? slotXPositions[i] : (-160f + i * 160f);
                slotRt.anchoredPosition = new Vector2(posX, 102f);
                slotRt.sizeDelta = new Vector2(146f, 175f);
            }

            EnsureOutline(diceSlots[i], new Color(0.55f, 0.45f, 0.22f, 0.65f), 1.8f);
            StyleDiceCardChildren(diceSlots[i].transform);
        }

        // Cột Phải: Cụm nút RE-ROLL, UNDO và END TURN gọn gàng trong lòng DiceTray
        if (rerollButton != null)
        {
            RectTransform rrRt = rerollButton.GetComponent<RectTransform>();
            if (rrRt != null)
            {
                rrRt.anchorMin = new Vector2(0.5f, 0f);
                rrRt.anchorMax = new Vector2(0.5f, 0f);
                rrRt.pivot = new Vector2(0.5f, 0.5f);
                rrRt.anchoredPosition = new Vector2(520f, 146f);
                rrRt.sizeDelta = new Vector2(178f, 48f);
            }
            EnsureOutline(rerollButton.gameObject, new Color(0.45f, 0.72f, 1f, 0.75f), 1.2f);
        }

        if (undoButton != null)
        {
            RectTransform unRt = undoButton.GetComponent<RectTransform>();
            if (unRt != null)
            {
                unRt.anchorMin = new Vector2(0.5f, 0f);
                unRt.anchorMax = new Vector2(0.5f, 0f);
                unRt.pivot = new Vector2(0.5f, 0.5f);
                unRt.anchoredPosition = new Vector2(710f, 146f);
                unRt.sizeDelta = new Vector2(178f, 48f);
            }
            EnsureOutline(undoButton.gameObject, new Color(0.85f, 0.65f, 0.25f, 0.75f), 1.2f);
        }

        if (endTurnButton != null)
        {
            RectTransform etRt = endTurnButton.GetComponent<RectTransform>();
            if (etRt != null)
            {
                etRt.anchorMin = new Vector2(0.5f, 0f);
                etRt.anchorMax = new Vector2(0.5f, 0f);
                etRt.pivot = new Vector2(0.5f, 0.5f);
                etRt.anchoredPosition = new Vector2(615f, 70f);
                etRt.sizeDelta = new Vector2(370f, 58f);
            }
            EnsureOutline(endTurnButton.gameObject, new Color(1f, 0.78f, 0.28f, 0.9f), 1.5f);
        }
    }

    private static void StyleDiceCardChildren(Transform slotTr)
    {
        if (slotTr == null) return;

        // Ẩn lớp phủ Vignette tối bên trong thẻ xúc xắc nếu có
        Transform vig = slotTr.Find("Vignette");
        if (vig != null) vig.gameObject.SetActive(false);

        Transform nameTr = slotTr.Find("DiceName");
        if (nameTr != null)
        {
            RectTransform rt = nameTr.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -8f);
                rt.sizeDelta = new Vector2(-10f, 38f);
            }
            if (tmpType != null)
            {
                Component tmp = nameTr.GetComponent(tmpType);
                tmpType.GetProperty("fontSize")?.SetValue(tmp, 15.5f);
                tmpType.GetProperty("alignment")?.SetValue(tmp, 514);
                EnsureOutline(nameTr.gameObject, new Color(0.04f, 0.05f, 0.08f, 0.95f), 1.2f);
            }
        }

        Transform iconTr = slotTr.Find("DiceIcon");
        if (iconTr != null)
        {
            RectTransform rt = iconTr.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, 8f);
                rt.sizeDelta = new Vector2(60f, 60f);
            }
            Image iconImg = iconTr.GetComponent<Image>();
            if (iconImg != null) iconImg.preserveAspect = true;
        }

        Transform valTr = slotTr.Find("DiceVal");
        if (valTr != null)
        {
            RectTransform rt = valTr.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 8f);
                rt.sizeDelta = new Vector2(-10f, 44f);
            }
            if (tmpType != null)
            {
                Component tmp = valTr.GetComponent(tmpType);
                tmpType.GetProperty("fontSize")?.SetValue(tmp, 28f);
                tmpType.GetProperty("alignment")?.SetValue(tmp, 514);
                EnsureOutline(valTr.gameObject, new Color(0.04f, 0.05f, 0.08f, 0.95f), 1.5f);
            }
        }
    }

    private static void CleanCharacterFrameBox(Transform areaTransform)
    {
        if (areaTransform == null) return;
        // Tắt hộp đen Vignette và các vạch khung vuông cứng quanh nhân vật để nhân vật đứng tự nhiên trên sàn đấu
        string[] boxParts = { "Vignette", "TL_H", "TL_V", "TR_H", "TR_V", "BL_H", "BL_V", "BR_H", "BR_V" };
        foreach (string part in boxParts)
        {
            Transform child = areaTransform.Find(part);
            if (child != null) child.gameObject.SetActive(false);
        }
    }

    private static void CreateCharacterPedestalAndHighlight(
        Transform areaTransform,
        Color initialHighlightColor,
        out Image highlightRingImage)
    {
        highlightRingImage = null;
        if (areaTransform == null) return;

        // 1. Bóng đổ dưới chân nhân vật (Shadow Pedestal)
        Transform existingShadow = areaTransform.Find("CharacterShadowPedestal");
        if (existingShadow == null)
        {
            GameObject shadowGo = new GameObject("CharacterShadowPedestal");
            shadowGo.transform.SetParent(areaTransform, false);
            shadowGo.transform.SetAsFirstSibling();

            RectTransform sRt = shadowGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0f);
            sRt.anchorMax = new Vector2(0.5f, 0f);
            sRt.pivot = new Vector2(0.5f, 0.5f);
            sRt.anchoredPosition = new Vector2(0f, 14f);
            sRt.sizeDelta = new Vector2(230f, 44f);

            Image sImg = shadowGo.AddComponent<Image>();
            sImg.sprite = cachedSoftOvalSprite;
            sImg.color = new Color(0f, 0f, 0f, 0.62f);
            sImg.raycastTarget = false;
        }

        // 2. Vòng sáng chỉ định mục tiêu khi kéo xúc xắc (Target Highlight Ring)
        Transform existingRing = areaTransform.Find("TargetHighlightRing");
        if (existingRing == null)
        {
            GameObject ringGo = new GameObject("TargetHighlightRing");
            ringGo.transform.SetParent(areaTransform, false);
            ringGo.transform.SetSiblingIndex(1);

            RectTransform rRt = ringGo.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.5f, 0f);
            rRt.anchorMax = new Vector2(0.5f, 0f);
            rRt.pivot = new Vector2(0.5f, 0.5f);
            rRt.anchoredPosition = new Vector2(0f, 16f);
            rRt.sizeDelta = new Vector2(260f, 56f);

            highlightRingImage = ringGo.AddComponent<Image>();
            highlightRingImage.sprite = cachedSoftOvalSprite;
            highlightRingImage.color = initialHighlightColor;
            highlightRingImage.raycastTarget = false;
        }
        else
        {
            highlightRingImage = existingRing.GetComponent<Image>();
        }
    }

    private static void EnsureSoftOvalSprite()
    {
        if (cachedSoftOvalSprite != null) return;
        int w = 64, h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x / (float)(w - 1)) * 2f - 1f;
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }
        tex.Apply();
        cachedSoftOvalSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
    }

    private static void DeactivateIfFound(Transform parent, string childName)
    {
        Transform t = parent.Find(childName);
        if (t != null) t.gameObject.SetActive(false);
    }

    internal static Outline EnsureOutline(GameObject go, Color color, float dist)
    {
        if (go == null) return null;
        Outline outline = go.GetComponent<Outline>();
        if (outline == null) outline = go.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(dist, -dist);
        return outline;
    }

}
