using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class CombatDiceSlotView
{
    public static void Render(GameObject slotObj, DiceFaceData face, Sprite sprite, Color baseColor, bool selected, bool used)
    {
        CanvasGroup cg = slotObj.GetComponent<CanvasGroup>();
        if (cg == null) cg = slotObj.AddComponent<CanvasGroup>();
        cg.alpha = used ? 0.32f : 1f;
        cg.blocksRaycasts = true;

        slotObj.transform.localScale = selected && !used
            ? new Vector3(1.07f, 1.07f, 1f)
            : Vector3.one;

        if (face != null)
        {
            string valDisplay = GetFaceValueSymbol(face);
            string targetTag = face.TargetsEnemy() ? "<size=11><color=#fca5a5>Địch</color></size>" : "<size=11><color=#86efac>Hiệp Sĩ</color></size>";
            string titleDisplay = used
                ? $"{face.faceName}\n<size=11><color=#94a3b8>(ĐÃ DÙNG)</color></size>"
                : $"{face.faceName}\n{targetTag}";
            SetText(slotObj, titleDisplay, valDisplay);
            SetIcon(slotObj, sprite);
        }

        Image img = slotObj.GetComponent<Image>();
        if (img != null)
        {
            if (used)
            {
                img.color = new Color(0.18f, 0.18f, 0.22f, 0.65f);
            }
            else if (selected)
            {
                img.color = face != null ? Color.Lerp(GetSkillTintColor(face.GetResolvedSkillKind(), baseColor), Color.white, 0.45f) : new Color(0.86f, 0.64f, 0.14f, 0.98f);
            }
            else if (face != null)
            {
                img.color = GetSkillTintColor(face.GetResolvedSkillKind(), baseColor);
            }
            else
            {
                img.color = baseColor;
            }
        }

        Outline outline = slotObj.GetComponent<Outline>();
        if (outline != null)
        {
            if (used)
            {
                outline.effectColor = new Color(0.28f, 0.28f, 0.32f, 0.4f);
            }
            else if (selected)
            {
                outline.effectColor = new Color(1f, 0.88f, 0.35f, 1f);
            }
            else if (face != null)
            {
                outline.effectColor = GetSkillOutlineColor(face.GetResolvedSkillKind());
            }
            else
            {
                outline.effectColor = new Color(0.55f, 0.45f, 0.22f, 0.65f);
            }
        }
    }

    private static string GetFaceValueSymbol(DiceFaceData face)
    {
        if (face == null) return "0";
        switch (face.GetResolvedSkillKind())
        {
            case DiceSkillKind.Strike:
            case DiceSkillKind.HeavySlash:
                return face.valueV.ToString();
            case DiceSkillKind.Vampiric:
                return face.valueV.ToString();
            case DiceSkillKind.Block:
            case DiceSkillKind.IronWall:
                return face.valueV.ToString();
            case DiceSkillKind.Regenerate:
                return face.valueV.ToString();
            case DiceSkillKind.Purify:
                return "0";
            case DiceSkillKind.PoisonSting:
                return face.valueV.ToString();
            case DiceSkillKind.ShockStun:
                return face.valueV.ToString();
            case DiceSkillKind.Ignite:
                return face.valueV.ToString();
            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
            case DiceSkillKind.Overcharge:
                return $"+{face.valueV}";
            case DiceSkillKind.Blank:
                return "✕";
            default:
                return face.valueV.ToString();
        }
    }

    /// <summary>
    /// Màu nền các ô xúc xắc khớp logic với màu file sprite xúc xắc theo yêu cầu:
    /// - Xanh lá - Hồi máu
    /// - Trắng - Giáp
    /// - Vàng - Choáng
    /// - Đỏ - Tấn công
    /// - Tím - Độc
    /// - Cam - Thiêu đốt
    /// - Xanh dương - Năng lượng
    /// </summary>
    private static Color GetSkillOutlineColor(DiceSkillKind kind)
    {
        switch (kind)
        {
            case DiceSkillKind.Strike:
            case DiceSkillKind.HeavySlash:
            case DiceSkillKind.Vampiric:
                return new Color(0.95f, 0.28f, 0.32f, 0.95f);
            case DiceSkillKind.Block:
            case DiceSkillKind.IronWall:
                return new Color(0.68f, 0.75f, 0.88f, 0.95f);
            case DiceSkillKind.Regenerate:
            case DiceSkillKind.Purify:
                return new Color(0.28f, 0.95f, 0.45f, 0.95f);
            case DiceSkillKind.PoisonSting:
                return new Color(0.78f, 0.35f, 0.98f, 0.95f);
            case DiceSkillKind.ShockStun:
                return new Color(0.98f, 0.85f, 0.22f, 0.95f);
            case DiceSkillKind.Ignite:
                return new Color(1f, 0.55f, 0.15f, 0.95f);
            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
            case DiceSkillKind.Overcharge:
                return new Color(0.35f, 0.78f, 1f, 0.95f);
            default:
                return new Color(0.55f, 0.45f, 0.22f, 0.65f);
        }
    }

    private static Color GetSkillTintColor(DiceSkillKind kind, Color fallback)
    {
        switch (kind)
        {
            case DiceSkillKind.Strike:
            case DiceSkillKind.HeavySlash:
            case DiceSkillKind.Vampiric:
                return new Color(0.70f, 0.14f, 0.16f, 0.96f);   // Đỏ - Tấn công

            case DiceSkillKind.Block:
            case DiceSkillKind.IronWall:
                return new Color(0.90f, 0.92f, 0.95f, 0.98f);   // Trắng - Giáp

            case DiceSkillKind.Regenerate:
            case DiceSkillKind.Purify:
                return new Color(0.12f, 0.58f, 0.26f, 0.96f);   // Xanh lá - Hồi máu

            case DiceSkillKind.PoisonSting:
                return new Color(0.54f, 0.18f, 0.74f, 0.96f);   // Tím - Độc

            case DiceSkillKind.ShockStun:
                return new Color(0.86f, 0.70f, 0.10f, 0.96f);   // Vàng - Choáng

            case DiceSkillKind.Ignite:
                return new Color(0.92f, 0.46f, 0.08f, 0.96f);   // Cam - Thiêu đốt

            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
            case DiceSkillKind.Overcharge:
                return new Color(0.12f, 0.46f, 0.88f, 0.96f);   // Xanh dương - Năng lượng

            case DiceSkillKind.Blank:
                return new Color(0.24f, 0.25f, 0.30f, 0.88f);   // Xám - Blank

            default:
                return fallback;
        }
    }
    private static void SetIcon(GameObject slot, Sprite sprite)
    {
        if (sprite == null) return;
        Transform icon = slot.transform.Find("DiceIcon") ?? slot.transform.Find("Icon");
        if (icon != null && icon.TryGetComponent<Image>(out var image)) image.sprite = sprite;
    }

    public static void SetText(GameObject slot, string title, string value)
    {
        if (slot == null) return;
        Transform name = slot.transform.Find("DiceName") ?? slot.transform.Find("Name");
        Transform number = slot.transform.Find("DiceVal") ?? slot.transform.Find("Val");
        if (name != null && name.TryGetComponent<TextMeshProUGUI>(out var label)) label.text = title;
        if (number != null && number.TryGetComponent<TextMeshProUGUI>(out var amount)) amount.text = value;
    }
}
