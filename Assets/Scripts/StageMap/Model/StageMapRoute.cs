using System.Collections.Generic;
using UnityEngine;

internal static class StageMapRoute
{
    // Tọa độ các nút Ải trên Canvas 1920x1080 (khớp chính xác với đường đi trên World_Map_3Stages_Overworld.png)
    internal static readonly Vector2 Stage1Pos = new Vector2(-580f, 130f);
    internal static readonly Vector2 Stage2Pos = new Vector2(-25f, -35f);
    internal static readonly Vector2 Stage3Pos = new Vector2(590f, 25f);
    internal static readonly Vector2 CombatCheckpointPos = new Vector2(-475f, 285f);

    // Các điểm mốc (Waypoints) nối giữa Ải 1 -> Ải 2 và Ải 2 -> Ải 3
    internal static readonly Vector2[] Path1To2Waypoints = new Vector2[]
    {
        new Vector2(-580f, 130f),
        new Vector2(-525f, 185f),
        new Vector2(-495f, 235f),
        new Vector2(-460f, 265f),
        new Vector2(-415f, 250f),
        new Vector2(-365f, 220f),
        new Vector2(-315f, 185f),
        new Vector2(-260f, 145f),
        new Vector2(-205f, 100f),
        new Vector2(-155f, 55f),
        new Vector2(-105f, 12f),
        new Vector2(-60f, -18f),
        new Vector2(-25f, -35f)
    };

    internal static readonly Vector2[] Path2To3Waypoints = new Vector2[]
    {
        new Vector2(-25f, -35f),
        new Vector2(65f, -20f),
        new Vector2(155f, 10f),
        new Vector2(245f, -25f),
        new Vector2(330f, -70f),
        new Vector2(405f, -115f),
        new Vector2(470f, -80f),
        new Vector2(530f, -30f),
        new Vector2(590f, 25f)
    };

    internal static List<Vector2> GetWaypointsBetweenStages(int fromStage, int toStage)
    {
        List<Vector2> result = new List<Vector2>();
        if (fromStage == toStage)
        {
            result.Add(GetStageNodePosition(toStage));
            return result;
        }

        if (fromStage == 1 && toStage == 2)
        {
            result.AddRange(Path1To2Waypoints);
        }
        else if (fromStage == 2 && toStage == 3)
        {
            result.AddRange(Path2To3Waypoints);
        }
        else if (fromStage == 1 && toStage == 3)
        {
            result.AddRange(Path1To2Waypoints);
            for (int i = 1; i < Path2To3Waypoints.Length; i++)
                result.Add(Path2To3Waypoints[i]);
        }
        else if (fromStage == 2 && toStage == 1)
        {
            for (int i = Path1To2Waypoints.Length - 1; i >= 0; i--)
                result.Add(Path1To2Waypoints[i]);
        }
        else if (fromStage == 3 && toStage == 2)
        {
            for (int i = Path2To3Waypoints.Length - 1; i >= 0; i--)
                result.Add(Path2To3Waypoints[i]);
        }
        else
        {
            result.Add(GetStageNodePosition(fromStage));
            result.Add(GetStageNodePosition(toStage));
        }

        return result;
    }

    internal static Vector2 GetStageNodePosition(int stage)
    {
        switch (stage)
        {
            case 1: return Stage1Pos;
            case 2: return Stage2Pos;
            case 3: return Stage3Pos;
            default: return Stage1Pos;
        }
    }

    internal static Vector2 GetHeroTokenPosition(int stage)
    {
        switch (stage)
        {
            case 1: return Stage1Pos + new Vector2(-70f, 65f);
            case 2: return Stage2Pos + new Vector2(-65f, 65f);
            case 3: return Stage3Pos + new Vector2(-70f, 65f);
            default: return Stage1Pos + new Vector2(-70f, 65f);
        }
    }
}
