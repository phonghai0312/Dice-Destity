using System.Collections.Generic; // Thư viện cấu trúc dữ liệu tổng quát của .NET (Dictionary, List)
using UnityEngine; // Thư viện lõi của Unity (AudioClip, Resources, Object)

/// <summary>
/// Thư viện nội bộ chịu trách nhiệm nạp, lưu trữ bộ nhớ đệm (cache) và giải phóng các AudioClip.
/// Ưu tiên nạp file âm thanh thật từ thư mục Resources/Audio; nếu không tồn tại sẽ tự động tổng hợp bằng ProceduralAudio.
/// </summary>
internal sealed class AudioClipLibrary
{
    /// <summary>Từ điển lưu đệm ánh xạ từ khóa âm thanh (string) sang AudioClip đã nạp hoặc tạo.</summary>
    private readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();

    /// <summary>Danh sách theo dõi riêng các AudioClip được sinh bằng thuật toán để chủ động hủy giải phóng RAM khi kết thúc.</summary>
    private readonly List<AudioClip> proceduralClips = new List<AudioClip>();

    /// <summary>
    /// Trả về danh sách các đường dẫn ứng viên trong thư mục Resources tương ứng với một khóa âm thanh.
    /// Hỗ trợ ánh xạ nhiều tên file thực tế sang cùng một khóa logic.
    /// </summary>
    /// <param name="key">Khóa định danh âm thanh (ví dụ: bgm_menu, bgm_combat, sfx_ultimate_skill).</param>
    /// <returns>Mảng đường dẫn tương đối trong Resources sắp xếp theo thứ tự ưu tiên giảm dần.</returns>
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

    /// <summary>
    /// Lấy AudioClip theo khóa: kiểm tra cache trước, sau đó thử nạp từ Resources/Audio,
    /// và cuối cùng dùng ProceduralAudio để tổng hợp clip dự phòng nếu chưa có file thật.
    /// </summary>
    /// <param name="key">Khóa định danh âm thanh cần lấy.</param>
    /// <returns>AudioClip tương ứng, hoặc null nếu không thể nạp lẫn tạo mới.</returns>
    internal AudioClip GetOrCreateClip(string key)
    {
        // Trả về ngay nếu clip đã tồn tại trong bộ nhớ đệm và còn hợp lệ
        if (clipCache.TryGetValue(key, out AudioClip cached) && cached != null)
            return cached;

        // Ưu tiên load file âm thanh thật trong Assets/Resources/Audio/
        string[] candidates = GetResourceCandidates(key);
        for (int i = 0; i < candidates.Length; i++)
        {
            AudioClip resClip = Resources.Load<AudioClip>(candidates[i]);
            if (resClip != null)
            {
                // Lưu vào cache và trả về clip nạp từ Resources
                clipCache[key] = resClip;
                return resClip;
            }
        }

        // Dự phòng: tạo âm thanh bằng thuật toán ProceduralAudio và ghi nhận để giải phóng sau
        AudioClip generated = ProceduralAudio.Generate(key);
        if (generated != null)
        {
            clipCache[key] = generated;
            proceduralClips.Add(generated);
        }
        return generated;
    }

    /// <summary>
    /// Giải phóng toàn bộ các AudioClip được sinh bằng thuật toán và dọn sạch bộ nhớ đệm.
    /// </summary>
    internal void Dispose()
    {
        // Hủy từng AudioClip procedural đã tạo bằng runtime để tránh rò rỉ bộ nhớ
        for (int i = 0; i < proceduralClips.Count; i++)
        {
            if (proceduralClips[i] != null)
                Object.Destroy(proceduralClips[i]);
        }
        proceduralClips.Clear();
        clipCache.Clear();
    }

}
