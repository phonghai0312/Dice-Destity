using System.Collections.Generic;
using UnityEngine;

internal sealed class AudioClipLibrary
{
    private readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();
    private static string[] GetResourceCandidates(string key)
    {
        switch (key)
        {
            case "bgm_menu":
            case "bgm_map":
                return new[] { "Audio/Coco_Begins_His_Journey", "Audio/" + key };
            case "bgm_combat":
                return new[] { "Audio/Strings_Attached", "Audio/bgm_combat" };
            case "bgm_boss":
                return new[] { "Audio/Conquer_The_Battle", "Audio/bgm_boss" };
            case "sfx_finish_him":
                return new[] { "Audio/Finish_Him", "Audio/sfx_finish_him" };
            case "sfx_ultimate_skill":
                return new[] { "Audio/Ultimate_Skill", "Audio/ultimateskill", "Audio/sfx_ultimate_skill" };
            default:
                return new[] { "Audio/" + key };
        }
    }

    internal AudioClip GetOrCreateClip(string key)
    {
        if (clipCache.TryGetValue(key, out AudioClip cached) && cached != null)
            return cached;

        // Ưu tiên load file âm thanh thật trong Assets/Resources/Audio/
        string[] candidates = GetResourceCandidates(key);
        for (int i = 0; i < candidates.Length; i++)
        {
            AudioClip resClip = Resources.Load<AudioClip>(candidates[i]);
            if (resClip != null)
            {
                clipCache[key] = resClip;
                return resClip;
            }
        }

        AudioClip generated = ProceduralAudio.Generate(key);
        if (generated != null)
            clipCache[key] = generated;
        return generated;
    }

}
