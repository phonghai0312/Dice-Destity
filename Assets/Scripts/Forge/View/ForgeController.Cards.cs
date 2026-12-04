using static ForgeCardStyle;
using static ForgeWidgets;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public partial class ForgeController
{
    public void RefreshAllUI()
    {
        RefreshLeftPoolUI();
        RefreshRightDiceUI();
        RefreshSkillBarUI();
        RefreshCombineActionBar();
    }

    public void RefreshLeftPoolUI()
    {
        foreach (GameObject c in spawnedPoolCardGos)
        {
            if (c != null) Destroy(c);
        }
        spawnedPoolCardGos.Clear();

        GameManager gm = GameManager.ResolveInstance();
        List<DiceFaceData> pool = gm != null ? gm.playerFacePool : null;
        int count = pool != null ? pool.Count : 0;

        if (poolCountText != null)
        {
            poolCountText.text = $"Số lượng: <b><color=#fbbf24>{count} mặt</color></b>";
        }

        if (pool == null || poolGridContent == null) return;

        for (int i = 0; i < pool.Count; i++)
        {
            int poolIdx = i;
            DiceFaceData face = pool[i];
            if (face == null) continue;

            bool isSelectedA = (selectedPoolIndexA == poolIdx);
            bool isSelectedB = (selectedPoolIndexB == poolIdx);

            GameObject cardGo = CreatePoolCardItem(poolGridContent, poolIdx, face, isSelectedA, isSelectedB);
            spawnedPoolCardGos.Add(cardGo);
        }
    }

    private GameObject CreatePoolCardItem(Transform parent, int poolIdx, DiceFaceData face, bool isSelectedA, bool isSelectedB)
    {
        GameObject cardGo = new GameObject($"PoolCard_{poolIdx}", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button), typeof(ForgeDraggableCard));
        cardGo.transform.SetParent(parent, false);

        RectTransform rt = cardGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(150f, 185f);

        Image img = cardGo.GetComponent<Image>();
        img.color = (isSelectedA || isSelectedB) ? new Color(0.18f, 0.14f, 0.28f, 1f) : new Color(0.11f, 0.10f, 0.17f, 0.98f);
        img.raycastTarget = true;

        Color rarityColor = GetRarityColor(face.rarity);
        Outline ol = cardGo.GetComponent<Outline>();

        if (isSelectedA && isSelectedB)
        {
            ol.effectColor = new Color(0.85f, 0.45f, 1f, 1f);
            ol.effectDistance = new Vector2(3f, -3f);
        }
        else if (isSelectedA || isSelectedB)
        {
            ol.effectColor = new Color(1f, 0.88f, 0.25f, 1f);
            ol.effectDistance = new Vector2(3f, -3f);
        }
        else
        {
            ol.effectColor = rarityColor;
            ol.effectDistance = new Vector2(1.5f, -1.5f);
        }

        // Level Badge trên đầu
        GameObject badgeGo = new GameObject("Badge", typeof(RectTransform), typeof(Image));
        badgeGo.transform.SetParent(cardGo.transform, false);
        RectTransform bRt = badgeGo.GetComponent<RectTransform>();
        bRt.anchoredPosition = new Vector2(0f, 74f);
        bRt.sizeDelta = new Vector2(140f, 22f);
        Image bImg = badgeGo.GetComponent<Image>();
        bImg.color = (isSelectedA || isSelectedB) ? new Color(0.35f, 0.25f, 0.08f, 0.95f) : new Color(0.16f, 0.14f, 0.25f, 0.95f);
        bImg.raycastTarget = false;

        TextMeshProUGUI bTmp = CreateTMP(badgeGo.transform, "Text", Vector2.zero, new Vector2(136f, 20f), 11.5f,
            (isSelectedA || isSelectedB) ? new Color(1f, 0.88f, 0.25f, 1f) : rarityColor);

        if (selectedPoolIndexA >= 0 && selectedPoolIndexB >= 0 && (isSelectedA || isSelectedB))
        {
            bTmp.text = "[ GHÉP ĐÔI ]";
        }
        else if (isSelectedA)
        {
            bTmp.text = "[ ĐÃ CHỌN ]";
        }
        else
        {
            bTmp.text = $"{GetRarityLabel(face.rarity)} • CẤP {face.level}";
        }
        bTmp.fontStyle = FontStyles.Bold;

        // Face Name
        TextMeshProUGUI nameTmp = CreateTMP(cardGo.transform, "Name", new Vector2(0f, 44f), new Vector2(140f, 24f), 13.5f, Color.white);
        nameTmp.text = face.faceName;
        nameTmp.fontStyle = FontStyles.Bold;

        // Stat Badge (e.g. +3 Sát Thương, +3 Giáp Ảo)
        Color typeColor = GetFaceTypeColor(face.type);
        TextMeshProUGUI statTmp = CreateTMP(cardGo.transform, "Stat", new Vector2(0f, 16f), new Vector2(140f, 22f), 15f, typeColor);
        statTmp.text = GetStatDisplayString(face);
        statTmp.fontStyle = FontStyles.Bold;

        // Icon minh họa mặt
        Sprite s = GetSpriteForSkill(face.skillKind);
        if (s != null)
        {
            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(cardGo.transform, false);
            RectTransform iRt = iconGo.GetComponent<RectTransform>();
            iRt.anchoredPosition = new Vector2(0f, -16f);
            iRt.sizeDelta = new Vector2(36f, 36f);
            Image iImg = iconGo.GetComponent<Image>();
            iImg.sprite = s;
            iImg.color = typeColor;
            iImg.raycastTarget = false;
        }

        // Mô tả ngắn gọn
        TextMeshProUGUI descTmp = CreateTMP(cardGo.transform, "Desc", new Vector2(0f, -58f), new Vector2(140f, 40f), 10.5f, new Color(0.82f, 0.86f, 0.92f, 0.9f));
        descTmp.text = GetSkillDescription(face.skillKind, face.valueV);

        // Click Event: Bấm vào thẻ trong Pool
        Button btn = cardGo.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(() =>
        {
            OnPoolCardClicked(poolIdx);
        });

        // Draggable setup (vẫn hỗ trợ kéo thả nếu muốn)
        ForgeDraggableCard dragCard = cardGo.GetComponent<ForgeDraggableCard>();
        dragCard.location = ForgeDraggableCard.CardLocation.Pool;
        dragCard.poolIndex = poolIdx;
        dragCard.faceData = face;

        return cardGo;
    }

    private void RefreshCombineActionBar()
    {
        if (combineActionBarGo == null) return;

        GameManager gm = GameManager.ResolveInstance();
        List<DiceFaceData> pool = gm != null ? gm.playerFacePool : null;

        bool hasMatchingPair = false;
        DiceFaceData faceA = null;
        DiceFaceData faceB = null;

        if (pool != null && selectedPoolIndexA >= 0 && selectedPoolIndexA < pool.Count &&
            selectedPoolIndexB >= 0 && selectedPoolIndexB < pool.Count && selectedPoolIndexA != selectedPoolIndexB)
        {
            faceA = pool[selectedPoolIndexA];
            faceB = pool[selectedPoolIndexB];
            if (faceA != null && faceB != null && faceA.CanMergeWith(faceB))
            {
                hasMatchingPair = true;
            }
        }

        if (hasMatchingPair && combineExecuteBtn != null && combineExecuteBtnText != null)
        {
            combineExecuteBtn.gameObject.SetActive(true);
            if (combineGuideText != null) combineGuideText.gameObject.SetActive(false);
            combineExecuteBtnText.text = $"KẾT HỢP CƯỜNG HÓA ({faceA.faceName} Cấp {faceA.level} + Cấp {faceB.level} -> Cấp {faceA.level + 1})";
        }
        else
        {
            if (combineExecuteBtn != null) combineExecuteBtn.gameObject.SetActive(false);
            if (combineGuideText != null)
            {
                combineGuideText.gameObject.SetActive(true);
                if (selectedPoolIndexA >= 0 && pool != null && selectedPoolIndexA < pool.Count)
                {
                    DiceFaceData picked = pool[selectedPoolIndexA];
                    combineGuideText.text = $"Đang chọn: <b><color=#fbbf24>{picked.faceName} Cấp {picked.level}</color></b> • Nhấp Ô Xúc Xắc bên phải để gán, hoặc nhấp mặt giống nhau để Kết Hợp";
                }
                else
                {
                    combineGuideText.text = "<i>Nhấp 1 mặt để gán vào xúc xắc • Nhấp 2 mặt giống nhau để KẾT HỢP CƯỜNG HÓA</i>";
                }
            }
        }
    }

    public void RefreshRightDiceUI()
    {
        // 1. Cập nhật Tab highlight
        for (int i = 0; i < diceTabButtons.Count; i++)
        {
            bool isCurrent = (i == selectedDiceIndex);
            Image img = diceTabButtons[i].GetComponent<Image>();
            Outline ol = diceTabButtons[i].GetComponent<Outline>();
            if (img != null) img.color = isCurrent ? new Color(0.38f, 0.28f, 0.10f, 1f) : new Color(0.12f, 0.10f, 0.18f, 0.92f);
            if (ol != null) ol.effectColor = isCurrent ? new Color(1f, 0.88f, 0.25f, 1f) : new Color(0.45f, 0.40f, 0.30f, 0.6f);
            if (i < diceTabLabels.Count && diceTabLabels[i] != null)
            {
                diceTabLabels[i].color = isCurrent ? new Color(1f, 0.92f, 0.45f, 1f) : new Color(0.75f, 0.75f, 0.85f, 0.9f);
            }
        }

        // 2. Lấy DiceInstance tương ứng
        GameManager gm = GameManager.ResolveInstance();
        DiceInstance curDie = (gm != null && selectedDiceIndex >= 0 && selectedDiceIndex < gm.playerDiceBag.Count)
            ? gm.playerDiceBag[selectedDiceIndex]
            : null;

        // Xóa các ô cũ
        foreach (GameObject s in spawnedDieSlotGos)
        {
            if (s != null) Destroy(s);
        }
        spawnedDieSlotGos.Clear();

        if (curDie == null || dieSlotsContainer == null) return;

        int unlockedCount = curDie.GetUnlockedSlotCount();
        if (dieSummaryTitleText != null)
        {
            dieSummaryTitleText.text = $"<b>{curDie.diceName}</b> • <color=#4ade80>{unlockedCount}/6 Mặt khả dụng</color> ({(6 - unlockedCount)} Ô khóa)";
        }

        if (dieSummaryRuleText != null)
        {
            int cStrike = curDie.CountFaceKind(DiceSkillKind.Strike);
            int cBlock = curDie.CountFaceKind(DiceSkillKind.Block);
            int cHeal = curDie.CountFaceKind(DiceSkillKind.Regenerate);
            int cEnergy = curDie.CountFaceKind(DiceSkillKind.ManaSpark);

            int tStrike = gm != null ? gm.CountTotalFaceKindAcrossAllDice(DiceSkillKind.Strike) : 0;
            int tBlock = gm != null ? gm.CountTotalFaceKindAcrossAllDice(DiceSkillKind.Block) : 0;
            int tHeal = gm != null ? gm.CountTotalFaceKindAcrossAllDice(DiceSkillKind.Regenerate) : 0;
            int tEnergy = gm != null ? gm.CountTotalFaceKindAcrossAllDice(DiceSkillKind.ManaSpark) : 0;

            dieSummaryRuleText.text = $"Viên này (tối đa 2): Công {cStrike}/2 • Thủ {cBlock}/2 • Hồi {cHeal}/2 • NL {cEnergy}/2 | Toàn bộ (tối đa 4): Công {tStrike}/4 • Thủ {tBlock}/4 • Hồi {tHeal}/4 • NL {tEnergy}/4";
        }

        // 3. Tạo 6 Ô Mặt Xúc Xắc
        for (int s = 0; s < DiceInstance.FACES_COUNT; s++)
        {
            int slotIdx = s;
            bool isLocked = curDie.IsSlotLocked(s);
            DiceFaceData face = curDie.faces[s];

            GameObject slotGo = CreateDieSlotItem(dieSlotsContainer, selectedDiceIndex, slotIdx, isLocked, face);
            spawnedDieSlotGos.Add(slotGo);
        }
    }

    private GameObject CreateDieSlotItem(Transform parent, int dieIdx, int slotIdx, bool isLocked, DiceFaceData face)
    {
        GameObject slotGo = new GameObject($"DieSlot_{slotIdx}", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button), typeof(ForgeDraggableCard));
        slotGo.transform.SetParent(parent, false);

        RectTransform rt = slotGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(250f, 220f);

        Image img = slotGo.GetComponent<Image>();
        img.raycastTarget = true;
        Outline ol = slotGo.GetComponent<Outline>();

        ForgeDraggableCard dragCard = slotGo.GetComponent<ForgeDraggableCard>();
        dragCard.location = ForgeDraggableCard.CardLocation.DieSlot;
        dragCard.dieIndex = dieIdx;
        dragCard.slotIndex = slotIdx;
        dragCard.faceData = face;
        dragCard.isLockedSlot = isLocked;

        // Button click event: Bấm vào ô xúc xắc để gán
        Button btn = slotGo.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(() =>
        {
            OnDieSlotClicked(dieIdx, slotIdx);
        });

        // Header nhỏ hiển thị Ô #
        GameObject slotHeader = new GameObject("SlotHeader", typeof(RectTransform), typeof(Image));
        slotHeader.transform.SetParent(slotGo.transform, false);
        RectTransform shRt = slotHeader.GetComponent<RectTransform>();
        shRt.anchoredPosition = new Vector2(0f, 92f);
        shRt.sizeDelta = new Vector2(236f, 24f);
        Image shImg = slotHeader.GetComponent<Image>();
        shImg.raycastTarget = false;

        if (isLocked)
        {
            // CASE A: Ô ĐANG KHÓA
            img.color = new Color(0.05f, 0.05f, 0.07f, 0.95f);
            ol.effectColor = new Color(0.3f, 0.25f, 0.25f, 0.7f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            shImg.color = new Color(0.12f, 0.08f, 0.08f, 0.9f);
            TextMeshProUGUI shText = CreateTMP(slotHeader.transform, "Text", Vector2.zero, new Vector2(230f, 22f), 12f, new Color(0.9f, 0.4f, 0.4f, 1f));
            shText.text = $"Ô #{slotIdx + 1} • [ ĐANG KHÓA ]";
            shText.fontStyle = FontStyles.Bold;

            TextMeshProUGUI lockTitle = CreateTMP(slotGo.transform, "LockTitle", new Vector2(0f, 25f), new Vector2(230f, 36f), 20f, new Color(0.7f, 0.35f, 0.35f, 1f));
            lockTitle.text = "[ KHÓA ]";
            lockTitle.fontStyle = FontStyles.Bold;

            TextMeshProUGUI lockDesc = CreateTMP(slotGo.transform, "LockDesc", new Vector2(0f, -25f), new Vector2(220f, 50f), 12.5f, new Color(0.65f, 0.65f, 0.65f, 0.9f));
            lockDesc.text = "Đánh thắng thêm Ải trên Bản Đồ để mở khóa ô này!";
        }
        else if (face == null || face.skillKind == DiceSkillKind.Blank)
        {
            // CASE B: Ô MẶT TRỐNG ĐÃ MỞ KHÓA
            img.color = new Color(0.08f, 0.10f, 0.16f, 0.95f);
            ol.effectColor = new Color(0.35f, 0.85f, 0.6f, 0.85f);
            ol.effectDistance = new Vector2(2f, -2f);

            shImg.color = new Color(0.10f, 0.22f, 0.16f, 0.9f);
            TextMeshProUGUI shText = CreateTMP(slotHeader.transform, "Text", Vector2.zero, new Vector2(230f, 22f), 12f, new Color(0.45f, 1f, 0.65f, 1f));
            shText.text = $"Ô #{slotIdx + 1} • SẴN SÀNG";
            shText.fontStyle = FontStyles.Bold;

            TextMeshProUGUI blankTitle = CreateTMP(slotGo.transform, "BlankTitle", new Vector2(0f, 30f), new Vector2(230f, 32f), 17f, new Color(0.4f, 1f, 0.6f, 1f));
            blankTitle.text = "[ MẶT TRỐNG ]";
            blankTitle.fontStyle = FontStyles.Bold;

            TextMeshProUGUI blankDesc = CreateTMP(slotGo.transform, "BlankDesc", new Vector2(0f, -20f), new Vector2(220f, 50f), 12.5f, new Color(0.85f, 0.92f, 1f, 0.9f));
            blankDesc.text = "Nhấp chọn mặt trong Túi rồi nhấp vào đây để ghi đè!";
        }
        else
        {
            // CASE C: Ô ĐANG CÓ MẶT HOẠT ĐỘNG
            img.color = new Color(0.11f, 0.10f, 0.18f, 0.98f);
            Color rarityColor = GetRarityColor(face.rarity);
            ol.effectColor = rarityColor;
            ol.effectDistance = new Vector2(2f, -2f);

            shImg.color = new Color(0.16f, 0.14f, 0.25f, 0.95f);
            TextMeshProUGUI shText = CreateTMP(slotHeader.transform, "Text", Vector2.zero, new Vector2(230f, 22f), 12f, rarityColor);
            shText.text = $"Ô #{slotIdx + 1} • {GetRarityLabel(face.rarity)} • CẤP {face.level}";
            shText.fontStyle = FontStyles.Bold;

            // Tên mặt
            TextMeshProUGUI nameTmp = CreateTMP(slotGo.transform, "Name", new Vector2(0f, 55f), new Vector2(230f, 28f), 16f, Color.white);
            nameTmp.text = face.faceName;
            nameTmp.fontStyle = FontStyles.Bold;

            // Stat
            Color typeColor = GetFaceTypeColor(face.type);
            TextMeshProUGUI statTmp = CreateTMP(slotGo.transform, "Stat", new Vector2(0f, 24f), new Vector2(230f, 26f), 17f, typeColor);
            statTmp.text = GetStatDisplayString(face);
            statTmp.fontStyle = FontStyles.Bold;

            // Icon
            Sprite s = GetSpriteForSkill(face.skillKind);
            if (s != null)
            {
                GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(slotGo.transform, false);
                RectTransform iRt = iconGo.GetComponent<RectTransform>();
                iRt.anchoredPosition = new Vector2(0f, -14f);
                iRt.sizeDelta = new Vector2(40f, 40f);
                Image iImg = iconGo.GetComponent<Image>();
                iImg.sprite = s;
                iImg.color = typeColor;
                iImg.raycastTarget = false;
            }

            // Mô tả
            TextMeshProUGUI descTmp = CreateTMP(slotGo.transform, "Desc", new Vector2(0f, -62f), new Vector2(230f, 44f), 11.5f, new Color(0.82f, 0.86f, 0.92f, 0.9f));
            descTmp.text = GetSkillDescription(face.skillKind, face.valueV);
        }

        return slotGo;
    }

    private void RefreshSkillBarUI()
    {
        GameManager gm = GameManager.ResolveInstance();
        int pending = gm != null ? gm.pendingForgeUpgrades : 0;
        int normLvl = gm != null ? gm.normalSkillLevel : 1;
        int ultLvl = gm != null ? gm.ultimateSkillLevel : 1;
        int normDmg = gm != null ? gm.GetNormalSkillDamage() : 5;
        int ultDmg = gm != null ? gm.GetUltimateSkillDamage() : 14;
        int ultBurn = gm != null ? gm.GetUltimateSkillBurnStacks() : 4;

        if (pendingUpgradesBadgeText != null)
        {
            pendingUpgradesBadgeText.text = $"Lượt Rèn Kỹ Năng còn lại: <b><color=#fbbf24>{pending}</color></b>";
        }

        if (upgradeNormalSkillText != null)
        {
            upgradeNormalSkillText.text = $"Nâng Skill Thường (Lv.{normLvl} -> Lv.{normLvl + 1}: {normDmg + 3} ST)";
        }

        if (upgradeUltimateSkillText != null)
        {
            upgradeUltimateSkillText.text = $"Nâng Skill Tối Thượng (Lv.{ultLvl} -> Lv.{ultLvl + 1}: {ultDmg + 4} ST + {ultBurn + 2} Cháy)";
        }

        bool canUpgrade = pending > 0;
        if (upgradeNormalSkillBtn != null) upgradeNormalSkillBtn.interactable = canUpgrade;
        if (upgradeUltimateSkillBtn != null) upgradeUltimateSkillBtn.interactable = canUpgrade;
    }

    // =========================================================================
    // 7. XỬ LÝ CLICK: CHỌN MẶT TRONG POOL & GÁN LÊN XÚC XẮC
    // =========================================================================
}
