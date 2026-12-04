using UnityEngine;

internal static class ForgeCardStyle
{
    internal static Color GetRarityColor(DiceFaceRarity rarity)
    {
        switch (rarity)
        {
            case DiceFaceRarity.Epic: return new Color(0.85f, 0.45f, 1f, 1f);
            case DiceFaceRarity.Rare: return new Color(0.35f, 0.78f, 1f, 1f);
            default:                  return new Color(0.75f, 0.80f, 0.85f, 0.9f);
        }
    }

    internal static string GetRarityLabel(DiceFaceRarity rarity)
    {
        switch (rarity)
        {
            case DiceFaceRarity.Epic: return "SỬ THI";
            case DiceFaceRarity.Rare: return "HIẾM";
            default:                  return "THƯỜNG";
        }
    }

    internal static Color GetFaceTypeColor(DiceFaceType type)
    {
        switch (type)
        {
            case DiceFaceType.Attack: return new Color(0.96f, 0.32f, 0.32f, 1f);
            case DiceFaceType.Defend: return new Color(0.35f, 0.65f, 1f, 1f);
            case DiceFaceType.Heal:   return new Color(0.35f, 0.95f, 0.55f, 1f);
            case DiceFaceType.Energy: return new Color(1f, 0.84f, 0.25f, 1f);
            case DiceFaceType.Status: return new Color(0.85f, 0.45f, 1f, 1f);
            default:                  return Color.white;
        }
    }

    internal static string GetStatDisplayString(DiceFaceData face)
    {
        if (face == null) return "";
        switch (face.skillKind)
        {
            case DiceSkillKind.Strike:
            case DiceSkillKind.HeavySlash:
            case DiceSkillKind.Vampiric:
                return $"+{face.valueV} Sát Thương";
            case DiceSkillKind.Block:
            case DiceSkillKind.IronWall:
                return $"+{face.valueV} Giáp Ảo";
            case DiceSkillKind.Regenerate:
                return $"+{face.valueV} Hồi Máu";
            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
                return $"+{face.valueV} Năng Lượng";
            case DiceSkillKind.PoisonSting:
                return $"+{face.valueV} Độc Tố";
            case DiceSkillKind.Ignite:
                return $"+{face.valueV} Thiêu Đốt";
            case DiceSkillKind.ShockStun:
                return $"+{face.valueV} Choáng";
            default:
                return face.valueV > 0 ? $"+{face.valueV}" : "Mặt Trống";
        }
    }

    internal static string GetSkillDescription(DiceSkillKind kind, int val)
    {
        switch (kind)
        {
            case DiceSkillKind.Strike:      return $"Gây {val} ST vật lý trực tiếp.";
            case DiceSkillKind.Block:       return $"Tạo {val} điểm Giáp ảo.";
            case DiceSkillKind.Regenerate:  return $"Hồi phục {val} HP lập tức.";
            case DiceSkillKind.ManaSpark:   return $"Tích lũy {val} Năng Lượng.";
            case DiceSkillKind.HeavySlash:  return $"Chém mạnh gây {val} ST.";
            case DiceSkillKind.IronWall:    return $"Phòng thủ kiên cố: +{val} Giáp.";
            case DiceSkillKind.Vampiric:    return $"Gây {val} ST và hồi 50% HP.";
            case DiceSkillKind.PoisonSting: return $"Gây {val} ST và {val} tầng Độc.";
            case DiceSkillKind.Ignite:      return $"Gây {val} ST và {val} tầng Thiêu Đốt.";
            case DiceSkillKind.ShockStun:   return $"Gây {val} ST và làm choáng.";
            case DiceSkillKind.ArcaneSurge: return $"Bộc phá ma pháp: +{val} NL.";
            default:                        return "Mặt xúc xắc chiến thuật.";
        }
    }
}
