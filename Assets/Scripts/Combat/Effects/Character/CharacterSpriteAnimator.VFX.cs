using static CharacterEffectSprites; // Nhập trực tiếp các Sprite hiệu ứng sinh thủ tục (cachedSlashSprite, cachedShieldSprite, cachedRingSprite, ...)
using System.Collections; // Cung cấp giao diện IEnumerator cho các Coroutine diễn hoạt VFX
using UnityEngine; // Cung cấp Transform, GameObject, Vector2, Vector3, Color, Quaternion, Mathf, Time, RectTransform, Sprite
using UnityEngine.UI; // Cung cấp component Image để hiển thị lớp phủ VFX trên giao diện UI

/// <summary>
/// Phần mở rộng (partial class) của <see cref="CharacterSpriteAnimator"/> chuyên quản lý
/// việc khởi tạo, diễn hoạt và dọn dẹp các hiệu ứng hình ảnh sinh thủ tục (Procedural VFX) trên UI.
/// </summary>
public partial class CharacterSpriteAnimator
{
    // =========================================================================
    // HỆ THỐNG PROCEDURAL VFX (TỰ ĐỘNG VẼ HIỆU ỨNG KIẾM CHÉM, KHIÊN, HÀO QUANG)
    // =========================================================================

    /// <summary>
    /// Khởi chạy một Coroutine VFX và ghi nhận vào danh sách <see cref="activeVfxCoroutines"/>
    /// để có thể dừng an toàn khi nhân vật chuyển sang hành động khác hoặc bị vô hiệu hóa.
    /// </summary>
    /// <param name="routine">Coroutine VFX cần chạy.</param>
    private void StartTrackedVFX(IEnumerator routine)
    {
        if (routine == null || !isActiveAndEnabled) return;
        Coroutine co = StartCoroutine(routine);
        if (co != null) activeVfxCoroutines.Add(co);
    }

    /// <summary>
    /// Xác định dấu hướng ngang từ nhân vật đang di chuyển tới mục tiêu theo trục X trong không gian thế giới.
    /// </summary>
    /// <param name="mover">Transform của nhân vật đang thực hiện hành động.</param>
    /// <param name="target">Transform của mục tiêu.</param>
    /// <returns>Trả về <c>1f</c> nếu mục tiêu nằm bên phải (hoặc null), ngược lại trả về <c>-1f</c>.</returns>
    private float GetDirectionSignToTarget(Transform mover, Transform target)
    {
        if (target == null) return 1f;
        return (target.position.x >= mover.position.x) ? 1f : -1f;
    }

    /// <summary>
    /// Tạo và diễn hoạt hiệu ứng vệt chém hình lưỡi liềm (1 nét hoặc 2 nét cắt chéo chữ X cho Trọng Kích) trên mục tiêu.
    /// </summary>
    /// <param name="target">Transform mục tiêu nơi đặt lớp phủ vệt chém.</param>
    /// <param name="slashColor">Màu chủ đạo của vệt chém chính.</param>
    /// <param name="isDoubleCross">Nếu <c>true</c>, vẽ thêm vệt chém cắt chéo thứ hai với kích thước lớn hơn.</param>
    /// <param name="dirSign">Hướng chém (+1 sang phải, -1 sang trái) quyết định góc nghiêng vệt chém.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
    private IEnumerator SpawnSlashArcVFX(Transform target, Color slashColor, bool isDoubleCross, float dirSign)
    {
        if (target == null) yield break;

        // Tạo lớp phủ vệt chém chính tại tâm mục tiêu
        GameObject slashGo = CreateVFXOverlayObject(target, "SlashArcVFX", new Vector2(210f, 210f), cachedSlashSprite, slashColor);
        if (slashGo == null) yield break;

        RectTransform rt = slashGo.GetComponent<RectTransform>();
        Image img = slashGo.GetComponent<Image>();
        // Xoay góc vệt chém theo hướng đánh
        float baseAngle = dirSign >= 0f ? -35f : 35f;
        rt.localRotation = Quaternion.Euler(0f, 0f, baseAngle);

        // Nếu là Trọng Kích (Double Cross), tạo thêm vệt chém thứ hai xoay ngược góc để tạo chữ X
        GameObject crossGo = null;
        RectTransform crossRt = null;
        Image crossImg = null;
        if (isDoubleCross)
        {
            crossGo = CreateVFXOverlayObject(target, "HeavyCrossSlashVFX", new Vector2(240f, 240f), cachedSlashSprite, new Color(1f, 0.95f, 0.7f, 1f));
            if (crossGo != null)
            {
                crossRt = crossGo.GetComponent<RectTransform>();
                crossImg = crossGo.GetComponent<Image>();
                crossRt.localRotation = Quaternion.Euler(0f, 0f, -baseAngle);
            }
        }

        // Phóng to và làm mờ dần vệt chém trong suốt thời lượng hiệu ứng
        float dur = isDoubleCross ? 0.26f : 0.18f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dur;
            if (rt != null)
            {
                float s = Mathf.Lerp(0.45f, isDoubleCross ? 1.45f : 1.18f, t);
                rt.localScale = new Vector3(s, s, 1f);
            }
            if (img != null)
            {
                Color c = slashColor;
                c.a = Mathf.Lerp(1f, 0f, t * t);
                img.color = c;
            }
            if (crossRt != null && crossImg != null)
            {
                float s2 = Mathf.Lerp(0.35f, 1.55f, t);
                crossRt.localScale = new Vector3(s2, s2, 1f);
                Color c2 = crossImg.color;
                c2.a = Mathf.Lerp(1f, 0f, t);
                crossImg.color = c2;
            }
            yield return null;
        }

        // Dọn dẹp các đối tượng VFX tạm sau khi kết thúc
        RemoveAndDestroyVFX(slashGo);
        if (crossGo != null) RemoveAndDestroyVFX(crossGo);
    }

    /// <summary>
    /// Tạo và diễn hoạt hiệu ứng lá chắn phòng thủ kèm vòng xung kích lan rộng phía trước nhân vật.
    /// </summary>
    /// <param name="holder">Transform của nhân vật dựng khiên.</param>
    /// <param name="shieldColor">Màu của lá chắn và vòng năng lượng (xanh băng hoặc vàng kim).</param>
    /// <param name="facingSign">Hướng mặt nhân vật (+1 sang phải, -1 sang trái) để đặt khiên lệch về phía trước.</param>
    /// <param name="isIronWall">Nếu <c>true</c> (Bất Khuất), hiệu ứng tồn tại lâu hơn.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
    private IEnumerator SpawnShieldBarrierVFX(Transform holder, Color shieldColor, float facingSign, bool isIronWall)
    {
        if (holder == null) yield break;

        // Tạo biểu tượng lá chắn nằm lệch về phía trước mặt nhân vật
        GameObject shieldGo = CreateVFXOverlayObject(holder, "ShieldBarrierVFX", new Vector2(180f, 220f), cachedShieldSprite, shieldColor);
        if (shieldGo == null) yield break;

        RectTransform rt = shieldGo.GetComponent<RectTransform>();
        Image img = shieldGo.GetComponent<Image>();
        rt.anchoredPosition = new Vector2(facingSign * 55f, 5f);

        // Tạo vòng sóng năng lượng lan tỏa đồng thời quanh người
        GameObject ringGo = CreateVFXOverlayObject(holder, "ShieldRingVFX", new Vector2(210f, 210f), cachedRingSprite, shieldColor);
        RectTransform ringRt = ringGo != null ? ringGo.GetComponent<RectTransform>() : null;
        Image ringImg = ringGo != null ? ringGo.GetComponent<Image>() : null;

        float dur = isIronWall ? 0.42f : 0.34f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dur;
            if (rt != null)
            {
                // Lá chắn bật nảy phóng to nhanh trong 25% thời gian đầu rồi ổn định về kích thước chuẩn
                float scalePop = t < 0.25f ? Mathf.Lerp(0.5f, 1.15f, t / 0.25f) : Mathf.Lerp(1.15f, 1.0f, (t - 0.25f) / 0.75f);
                rt.localScale = new Vector3(scalePop, scalePop, 1f);
            }
            if (img != null)
            {
                Color c = shieldColor;
                c.a = Mathf.Sin(t * Mathf.PI) * 0.9f;
                img.color = c;
            }
            if (ringRt != null && ringImg != null)
            {
                float rs = Mathf.Lerp(0.6f, 1.55f, t);
                ringRt.localScale = new Vector3(rs, rs, 1f);
                Color rc = shieldColor;
                rc.a = Mathf.Lerp(0.85f, 0f, t);
                ringImg.color = rc;
            }
            yield return null;
        }

        RemoveAndDestroyVFX(shieldGo);
        if (ringGo != null) RemoveAndDestroyVFX(ringGo);
    }

    /// <summary>
    /// Tạo và diễn hoạt hiệu ứng vòng hào quang dâng lên từ chân lên đỉnh đầu kèm quầng sáng tròn lan rộng
    /// (dùng cho Hồi Máu, Thanh Tẩy, Hút Máu và Gồng Cuồng Nộ).
    /// </summary>
    /// <param name="holder">Transform của nhân vật nhận hào quang.</param>
    /// <param name="auraColor">Màu chủ đạo của vòng hào quang.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
    private IEnumerator SpawnHealOrBuffAuraVFX(Transform holder, Color auraColor)
    {
        if (holder == null) yield break;

        // Vòng elip dẹt trượt dọc từ dưới lên trên và quầng tròn mềm nở rộng ở tâm
        GameObject ring1 = CreateVFXOverlayObject(holder, "AuraRing1", new Vector2(220f, 90f), cachedRingSprite, auraColor);
        GameObject ring2 = CreateVFXOverlayObject(holder, "AuraRing2", new Vector2(180f, 180f), cachedCircleSprite, new Color(auraColor.r, auraColor.g, auraColor.b, 0.35f));

        RectTransform rt1 = ring1 != null ? ring1.GetComponent<RectTransform>() : null;
        Image img1 = ring1 != null ? ring1.GetComponent<Image>() : null;
        RectTransform rt2 = ring2 != null ? ring2.GetComponent<RectTransform>() : null;
        Image img2 = ring2 != null ? ring2.GetComponent<Image>() : null;

        float dur = 0.42f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dur;

            if (rt1 != null && img1 != null)
            {
                // Đẩy vòng hào quang bay lên theo trục Y kết hợp phình nhẹ ở giữa hành trình
                rt1.anchoredPosition = new Vector2(0f, Mathf.Lerp(-95f, 95f, t));
                float s1 = Mathf.Lerp(0.75f, 1.35f, Mathf.Sin(t * Mathf.PI));
                rt1.localScale = new Vector3(s1, s1, 1f);
                Color c1 = auraColor;
                c1.a = Mathf.Lerp(0.95f, 0f, t);
                img1.color = c1;
            }

            if (rt2 != null && img2 != null)
            {
                // Quầng sáng tròn nền nở rộng đều và mờ dần
                float s2 = Mathf.Lerp(0.6f, 1.5f, t);
                rt2.localScale = new Vector3(s2, s2, 1f);
                Color c2 = auraColor;
                c2.a = Mathf.Lerp(0.45f, 0f, t);
                img2.color = c2;
            }

            yield return null;
        }

        if (ring1 != null) RemoveAndDestroyVFX(ring1);
        if (ring2 != null) RemoveAndDestroyVFX(ring2);
    }

    /// <summary>
    /// Tạo và diễn hoạt hiệu ứng vụ nổ độc tím kết hợp lõi axit xanh xoay tròn tại mục tiêu.
    /// </summary>
    /// <param name="target">Transform của mục tiêu trúng đòn độc.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
    private IEnumerator SpawnPoisonBurstVFX(Transform target)
    {
        if (target == null) yield break;

        // Bảng màu độc tím (vòng ngoài) và axit xanh lục (lõi xoay bên trong)
        Color venomColor = new Color(0.68f, 0.25f, 0.95f, 0.9f);
        Color acidColor = new Color(0.45f, 0.95f, 0.35f, 0.85f);

        GameObject splash = CreateVFXOverlayObject(target, "VenomBurstVFX", new Vector2(190f, 190f), cachedRingSprite, venomColor);
        GameObject core = CreateVFXOverlayObject(target, "VenomCoreVFX", new Vector2(140f, 140f), cachedSlashSprite, acidColor);

        RectTransform rt1 = splash != null ? splash.GetComponent<RectTransform>() : null;
        Image img1 = splash != null ? splash.GetComponent<Image>() : null;
        RectTransform rt2 = core != null ? core.GetComponent<RectTransform>() : null;
        Image img2 = core != null ? core.GetComponent<Image>() : null;

        float dur = 0.32f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dur;
            if (rt1 != null && img1 != null)
            {
                float s = Mathf.Lerp(0.4f, 1.45f, t);
                rt1.localScale = new Vector3(s, s, 1f);
                Color c = venomColor;
                c.a = Mathf.Lerp(0.95f, 0f, t);
                img1.color = c;
            }
            if (rt2 != null && img2 != null)
            {
                // Xoay lõi axit 120 độ trong lúc phóng to và mờ dần
                rt2.localRotation = Quaternion.Euler(0f, 0f, t * 120f);
                float s2 = Mathf.Lerp(0.5f, 1.25f, t);
                rt2.localScale = new Vector3(s2, s2, 1f);
                Color c2 = acidColor;
                c2.a = Mathf.Lerp(0.9f, 0f, t);
                img2.color = c2;
            }
            yield return null;
        }

        if (splash != null) RemoveAndDestroyVFX(splash);
        if (core != null) RemoveAndDestroyVFX(core);
    }

    /// <summary>
    /// Tạo và diễn hoạt hiệu ứng tia sét giật nhấp nháy kèm vòng điện xanh lam gây choáng tại mục tiêu.
    /// </summary>
    /// <param name="target">Transform của mục tiêu trúng đòn giáng sấm.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
    private IEnumerator SpawnThunderShockVFX(Transform target)
    {
        if (target == null) yield break;

        // Tia sét vàng đặt dựng đứng phía trên mục tiêu + vòng xung điện xanh lam
        Color boltColor = new Color(1f, 0.94f, 0.28f, 1f);
        GameObject bolt = CreateVFXOverlayObject(target, "ThunderBoltVFX", new Vector2(90f, 280f), cachedSlashSprite, boltColor);
        GameObject ring = CreateVFXOverlayObject(target, "ShockRingVFX", new Vector2(210f, 210f), cachedRingSprite, new Color(0.55f, 0.9f, 1f, 0.95f));

        RectTransform boltRt = bolt != null ? bolt.GetComponent<RectTransform>() : null;
        Image boltImg = bolt != null ? bolt.GetComponent<Image>() : null;
        if (boltRt != null)
        {
            boltRt.localRotation = Quaternion.Euler(0f, 0f, 75f);
            boltRt.anchoredPosition = new Vector2(0f, 35f);
        }

        RectTransform ringRt = ring != null ? ring.GetComponent<RectTransform>() : null;
        Image ringImg = ring != null ? ring.GetComponent<Image>() : null;

        float dur = 0.28f;
        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dur;
            if (boltRt != null && boltImg != null)
            {
                // Hiệu ứng nhấp nháy điện giật tần số cao (90 rad/s)
                float flicker = Mathf.Sin(elapsed * 90f) > 0f ? 1f : 0.45f;
                Color c = boltColor;
                c.a = (1f - t) * flicker;
                boltImg.color = c;
            }
            if (ringRt != null && ringImg != null)
            {
                float s = Mathf.Lerp(0.4f, 1.6f, t);
                ringRt.localScale = new Vector3(s, s, 1f);
                Color rc = ringImg.color;
                rc.a = Mathf.Lerp(0.95f, 0f, t);
                ringImg.color = rc;
            }
            yield return null;
        }

        if (bolt != null) RemoveAndDestroyVFX(bolt);
        if (ring != null) RemoveAndDestroyVFX(ring);
    }

    /// <summary>
    /// Tạo một đối tượng UI <see cref="Image"/> tạm thời làm con của <paramref name="target"/>
    /// để hiển thị hiệu ứng VFX chồng lên nhân vật, đồng thời đăng ký vào <see cref="activeTempVFX"/> để quản lý vòng đời.
    /// </summary>
    /// <param name="target">Transform cha (phải có RectTransform) để gắn đối tượng VFX.</param>
    /// <param name="name">Tên GameObject hiệu ứng.</param>
    /// <param name="size">Kích thước UI (width, height) tính bằng pixel.</param>
    /// <param name="sprite">Sprite hiệu ứng cần hiển thị (rơi về <c>cachedWhiteSprite</c> nếu null).</param>
    /// <param name="color">Màu khởi tạo của hiệu ứng.</param>
    /// <returns>GameObject VFX vừa tạo, hoặc <c>null</c> nếu mục tiêu không phải phần tử UI.</returns>
    private GameObject CreateVFXOverlayObject(Transform target, string name, Vector2 size, Sprite sprite, Color color)
    {
        Transform parent = target;
        // Chỉ tạo lớp phủ UI nếu target là RectTransform hợp lệ
        RectTransform targetRt = target as RectTransform;
        if (targetRt == null && target != null)
        {
            targetRt = target.GetComponent<RectTransform>();
        }
        if (targetRt == null) return null;

        // Khởi tạo GameObject con và đưa lên trên cùng (vẽ đè lên sprite nhân vật)
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetAsLastSibling();

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        Image img = go.AddComponent<Image>();
        img.sprite = sprite != null ? sprite : cachedWhiteSprite;
        img.color = color;
        // Tắt raycastTarget để hiệu ứng không chặn thao tác nhấn chuột của người chơi
        img.raycastTarget = false;

        activeTempVFX.Add(go);
        return go;
    }

    /// <summary>
    /// Gỡ đối tượng VFX tạm khỏi danh sách theo dõi <see cref="activeTempVFX"/> và hủy nó khỏi scene.
    /// </summary>
    /// <param name="vfxObj">GameObject VFX cần dọn dẹp.</param>
    private void RemoveAndDestroyVFX(GameObject vfxObj)
    {
        if (vfxObj == null) return;
        activeTempVFX.Remove(vfxObj);
        Destroy(vfxObj);
    }
}
