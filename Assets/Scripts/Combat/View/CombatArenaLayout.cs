using TMPro; // Thư viện TextMeshPro dùng để căn chỉnh cỡ chữ, màu sắc và căn lề của các nhãn TMP_Text
using UnityEngine; // Thư viện lõi của Unity (Transform, RectTransform, GameObject, Vector2, Color, ...)
using UnityEngine.UI; // Thư viện hệ thống UI của Unity (Image, Button, Outline, ...)
using System.Collections.Generic; // Thư viện cung cấp List<T> cho danh sách các ô xúc xắc

/// <summary>
/// Lớp tiện ích tĩnh chuyên định dạng bố cục (layout) và thẩm mỹ cho toàn bộ sàn đấu chiến thuật:
/// thanh tiêu đề trên cùng, khu vực Hiệp Sĩ, khu vực Quái Vật, bệ bóng/vòng mục tiêu và khay xúc xắc đáy màn hình.
/// </summary>
internal static class CombatArenaLayout
{
    /// <summary>
    /// Định dạng phân khu đỉnh màn hình: làm dịu lớp phủ tối <c>DarkOverlay</c>, ẩn các chi tiết trang trí tĩnh cũ
    /// và căn chỉnh vị trí, màu nền, viền cho huy hiệu lượt (<c>TurnBadge</c>).
    /// </summary>
    /// <param name="canvasTr">Transform của Canvas gốc chứa giao diện chiến đấu.</param>
    internal static void StyleHeader(Transform canvasTr)
    {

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

    /// <summary>
    /// Định dạng khu vực đứng và cụm HUD (tên, khung máu, ruột thanh máu, nhãn chỉ số máu) của Hiệp Sĩ ở bên trái sàn đấu,
    /// đồng thời tạo bệ bóng đổ và vòng sáng chỉ định mục tiêu.
    /// </summary>
    /// <param name="canvasTr">Transform của Canvas gốc.</param>
    /// <param name="player">Transform vùng hiển thị nhân vật Hiệp Sĩ.</param>
    /// <param name="playerHPFill">Ảnh ruột thanh máu của Hiệp Sĩ.</param>
    /// <param name="playerHPLabel">Component nhãn hiển thị chỉ số máu của Hiệp Sĩ.</param>
    /// <returns>Thành phần <see cref="Image"/> của vòng sáng mục tiêu dưới chân Hiệp Sĩ.</returns>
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

            // Gỡ bỏ khung hộp vuông cũ và dựng bệ bóng + vòng sáng mục tiêu màu xanh lam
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

            TMP_Text tmp = heroLabelTr.GetComponent<TMP_Text>();
            if (tmp != null)
            {
                tmp.text = "HIỆP SĨ BẤT KHUẤT";
                tmp.fontSize = 19f;
                tmp.color = new Color(0.96f, 0.84f, 0.45f, 1f);
                tmp.alignment = TextAlignmentOptions.Center;
            }
        }

        // Định dạng nền và viền thanh máu Hiệp Sĩ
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

        // Đặt màu xanh lá cho ruột thanh máu Hiệp Sĩ
        if (playerHPFill != null)
        {
            playerHPFill.color = new Color(0.2f, 0.78f, 0.38f, 1f);
        }

        // Căn chỉnh nhãn số máu nằm chồng chính giữa thanh máu và nổi lên trên cùng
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
            if (playerHPLabel is TMP_Text hpTmp)
            {
                hpTmp.fontSize = 16.5f;
                hpTmp.color = Color.white;
                hpTmp.alignment = TextAlignmentOptions.Center;
            }
        }

        return playerTargetRing;
    }

    /// <summary>
    /// Định dạng khu vực đứng và cụm HUD của Quái Vật ở bên phải sàn đấu (đối xứng với Hiệp Sĩ),
    /// bao gồm bệ bóng, vòng sáng mục tiêu, banner Ý định Quái Vật, tên và thanh máu.
    /// </summary>
    /// <param name="canvasTr">Transform của Canvas gốc.</param>
    /// <param name="enemy">Transform vùng hiển thị Quái Vật.</param>
    /// <param name="enemyHPFill">Ảnh ruột thanh máu Quái Vật.</param>
    /// <param name="enemyHPLabel">Component nhãn số máu Quái Vật.</param>
    /// <param name="enemyNameLabel">Component nhãn tên Quái Vật.</param>
    /// <param name="enemyTargetRing">Trả ra Image vòng sáng mục tiêu dưới chân Quái Vật.</param>
    /// <param name="enemyIntentBgImage">Trả ra Image nền của banner Ý định Quái Vật (nếu tìm thấy).</param>
    /// <param name="enemyIntentOutline">Trả ra Outline viền của banner Ý định Quái Vật (nếu tìm thấy).</param>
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

            // Gỡ khung vuông cũ và tạo bệ bóng + vòng sáng mục tiêu màu đỏ cam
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
            if (enemyNameLabel is TMP_Text enemyNameTmp)
            {
                enemyNameTmp.fontSize = 19f;
                enemyNameTmp.color = new Color(1f, 0.75f, 0.45f, 1f);
                enemyNameTmp.alignment = TextAlignmentOptions.Center;
            }
        }

        // Định dạng nền và viền đỏ cho khung thanh máu Quái Vật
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

        // Đặt màu đỏ cho ruột thanh máu Quái Vật
        if (enemyHPFill != null)
        {
            enemyHPFill.color = new Color(0.86f, 0.22f, 0.22f, 1f);
        }

        // Căn chỉnh nhãn chỉ số máu Quái Vật nằm chính giữa và trên cùng thanh máu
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
            if (enemyHPLabel is TMP_Text enemyHpTmp)
            {
                enemyHpTmp.fontSize = 16.5f;
                enemyHpTmp.color = Color.white;
                enemyHpTmp.alignment = TextAlignmentOptions.Center;
            }
        }

    }

    /// <summary>
    /// Định dạng phân khu Khay Xúc Xắc (<c>DiceTray</c>) ở đáy màn hình:
    /// cột trái chứa tiêu đề, cột giữa căn 3 thẻ xúc xắc và cột phải bố trí các nút Re-roll, Undo, End Turn.
    /// </summary>
    /// <param name="canvasTr">Transform của Canvas gốc.</param>
    /// <param name="diceSlots">Danh sách các GameObject thẻ xúc xắc cần sắp xếp.</param>
    /// <param name="rerollButton">Nút Gieo lại (Re-roll).</param>
    /// <param name="undoButton">Nút Hoàn tác (Undo).</param>
    /// <param name="endTurnButton">Nút Kết thúc lượt (End Turn).</param>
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

                TMP_Text tmp = trayLabelTr.GetComponent<TMP_Text>();
                if (tmp != null)
                {
                    tmp.text = "KHAY XÚC XẮC CHIẾN THUẬT";
                    tmp.fontSize = 18f;
                    tmp.color = new Color(0.95f, 0.78f, 0.32f, 1f);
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

    /// <summary>
    /// Căn chỉnh các phần tử con bên trong một thẻ xúc xắc: ẩn Vignette cũ,
    /// định vị tên mặt (<c>DiceName</c>) ở trên, icon (<c>DiceIcon</c>) ở giữa và giá trị (<c>DiceVal</c>) ở dưới.
    /// </summary>
    /// <param name="slotTr">Transform của thẻ xúc xắc.</param>
    private static void StyleDiceCardChildren(Transform slotTr)
    {
        if (slotTr == null) return;

        // Ẩn lớp phủ Vignette tối bên trong thẻ xúc xắc nếu có
        Transform vig = slotTr.Find("Vignette");
        if (vig != null) vig.gameObject.SetActive(false);

        // Định vị nhãn tên mặt xúc xắc ở mép trên thẻ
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
            TMP_Text tmp = nameTr.GetComponent<TMP_Text>();
            if (tmp != null)
            {
                tmp.fontSize = 15.5f;
                tmp.alignment = TextAlignmentOptions.Center;
                EnsureOutline(nameTr.gameObject, new Color(0.04f, 0.05f, 0.08f, 0.95f), 1.2f);
            }
        }

        // Định vị biểu tượng kỹ năng ở chính giữa thẻ và giữ nguyên tỷ lệ khung hình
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

        // Định vị chỉ số giá trị lớn ở mép dưới thẻ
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
            TMP_Text tmp = valTr.GetComponent<TMP_Text>();
            if (tmp != null)
            {
                tmp.fontSize = 28f;
                tmp.alignment = TextAlignmentOptions.Center;
                EnsureOutline(valTr.gameObject, new Color(0.04f, 0.05f, 0.08f, 0.95f), 1.5f);
            }
        }
    }

    /// <summary>
    /// Ẩn hộp tối Vignette và các vạch khung góc vuông cũ bao quanh khu vực nhân vật/quái vật
    /// để nhân vật đứng hòa hợp tự nhiên trên nền sàn đấu.
    /// </summary>
    /// <param name="areaTransform">Transform khu vực đứng của nhân vật hoặc quái vật.</param>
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

    /// <summary>
    /// Tạo (nếu chưa có) bệ bóng đổ hình bầu dục và vòng sáng chỉ định mục tiêu ngay dưới chân nhân vật/quái vật.
    /// </summary>
    /// <param name="areaTransform">Transform khu vực đứng của thực thể.</param>
    /// <param name="initialHighlightColor">Màu khởi tạo của vòng sáng mục tiêu (thường có alpha = 0 lúc ẩn).</param>
    /// <param name="highlightRingImage">Trả ra thành phần <see cref="Image"/> của vòng sáng mục tiêu.</param>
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
            // Đưa bóng xuống lớp dưới cùng để không che nhân vật
            shadowGo.transform.SetAsFirstSibling();

            RectTransform sRt = shadowGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0f);
            sRt.anchorMax = new Vector2(0.5f, 0f);
            sRt.pivot = new Vector2(0.5f, 0.5f);
            sRt.anchoredPosition = new Vector2(0f, 14f);
            sRt.sizeDelta = new Vector2(230f, 44f);

            Image sImg = shadowGo.AddComponent<Image>();
            sImg.sprite = ProceduralUISprites.GetSoftOvalSprite();
            sImg.color = new Color(0f, 0f, 0f, 0.62f);
            sImg.raycastTarget = false;
        }

        // 2. Vòng sáng chỉ định mục tiêu khi kéo xúc xắc (Target Highlight Ring)
        Transform existingRing = areaTransform.Find("TargetHighlightRing");
        if (existingRing == null)
        {
            GameObject ringGo = new GameObject("TargetHighlightRing");
            ringGo.transform.SetParent(areaTransform, false);
            // Đặt ngay phía trên bóng đổ nhưng vẫn dưới sprite nhân vật
            ringGo.transform.SetSiblingIndex(1);

            RectTransform rRt = ringGo.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.5f, 0f);
            rRt.anchorMax = new Vector2(0.5f, 0f);
            rRt.pivot = new Vector2(0.5f, 0.5f);
            rRt.anchoredPosition = new Vector2(0f, 16f);
            rRt.sizeDelta = new Vector2(260f, 56f);

            highlightRingImage = ringGo.AddComponent<Image>();
            highlightRingImage.sprite = ProceduralUISprites.GetSoftOvalSprite();
            highlightRingImage.color = initialHighlightColor;
            highlightRingImage.raycastTarget = false;
        }
        else
        {
            // Tái sử dụng vòng sáng nếu đã tồn tại từ trước
            highlightRingImage = existingRing.GetComponent<Image>();
        }
    }

    /// <summary>
    /// Tìm đối tượng con theo tên dưới <paramref name="parent"/> và tắt kích hoạt (<c>SetActive(false)</c>) nếu tìm thấy.
    /// </summary>
    /// <param name="parent">Transform cha cần tìm kiếm.</param>
    /// <param name="childName">Tên đối tượng con cần ẩn.</param>
    private static void DeactivateIfFound(Transform parent, string childName)
    {
        Transform t = parent.Find(childName);
        if (t != null) t.gameObject.SetActive(false);
    }

    /// <summary>
    /// Đảm bảo GameObject có thành phần <see cref="Outline"/> với màu sắc và độ dày viền đối xứng <c>(dist, -dist)</c>.
    /// </summary>
    /// <param name="go">GameObject cần gắn hoặc cập nhật viền.</param>
    /// <param name="color">Màu viền.</param>
    /// <param name="dist">Độ lệch viền theo trục X và -Y.</param>
    /// <returns>Thành phần <see cref="Outline"/> đã được cấu hình.</returns>
    internal static Outline EnsureOutline(GameObject go, Color color, float dist)
    {
        return UIBuilder.EnsureOutline(go, color, new Vector2(dist, -dist));
    }

}
