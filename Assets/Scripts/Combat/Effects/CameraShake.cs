using UnityEngine; // Cung cấp các kiểu cơ bản của Unity như MonoBehaviour, Vector3, Coroutine, Random, Time
using System.Collections; // Cung cấp giao diện IEnumerator để xây dựng các Coroutine chạy theo từng khung hình

/// <summary>
/// Quản lý hiệu ứng rung lắc màn hình (Camera Shake) cho các đòn đánh mạnh hoặc kỹ năng đặc biệt.
/// Sử dụng mẫu Singleton để các hệ thống chiến đấu khác có thể kích hoạt rung camera dễ dàng.
/// </summary>
public class CameraShake : MonoBehaviour
{
    /// <summary>
    /// Thể hiện duy nhất (Singleton) của <see cref="CameraShake"/> trong scene hiện tại.
    /// </summary>
    public static CameraShake Instance { get; private set; }

    /// <summary>
    /// Tham chiếu tới Coroutine rung camera đang chạy (nếu có) để có thể dừng hoặc ghi đè khi cần.
    /// </summary>
    private Coroutine shakeCoroutine;

    /// <summary>
    /// Vị trí cục bộ (localPosition) gốc của camera trước khi bắt đầu rung, dùng để khôi phục sau khi rung xong.
    /// </summary>
    private Vector3 baseLocalPos;

    /// <summary>
    /// Cờ đánh dấu camera hiện có đang trong trạng thái rung hay không.
    /// </summary>
    private bool isShaking;

    /// <summary>
    /// Khởi tạo Singleton và lưu lại vị trí cục bộ ban đầu của camera khi đối tượng thức dậy.
    /// </summary>
    private void Awake()
    {
        // Đảm bảo chỉ tồn tại một instance CameraShake duy nhất
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        baseLocalPos = transform.localPosition;
    }

    /// <summary>
    /// Dừng hiệu ứng rung và đưa camera về vị trí gốc khi component bị vô hiệu hóa.
    /// </summary>
    private void OnDisable()
    {
        StopAndRestore();
    }

    /// <summary>
    /// Dừng hiệu ứng rung, khôi phục vị trí gốc và xóa tham chiếu Singleton khi đối tượng bị hủy.
    /// </summary>
    private void OnDestroy()
    {
        StopAndRestore();
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// Kích hoạt hiệu ứng rung camera với thời lượng và cường độ chỉ định.
    /// Tự động bỏ qua nếu người chơi đã tắt tùy chọn rung màn hình trong cài đặt.
    /// </summary>
    /// <param name="duration">Thời lượng rung tính bằng giây.</param>
    /// <param name="magnitude">Biên độ rung tối đa theo trục X và Y.</param>
    public void Shake(float duration, float magnitude)
    {
        // Kiểm tra cài đặt người dùng trước khi rung
        if (!PlayerSettings.IsScreenShakeEnabled) return;

        // Chỉ cập nhật lại vị trí gốc nếu hiện tại camera chưa rung để tránh lệch tâm
        if (!isShaking)
        {
            baseLocalPos = transform.localPosition;
        }

        // Hủy coroutine rung cũ (nếu đang chạy) để bắt đầu đợt rung mới
        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
        }
        shakeCoroutine = StartCoroutine(DoShake(duration, magnitude));
    }

    /// <summary>
    /// Dừng coroutine rung hiện tại và khôi phục ngay lập tức vị trí cục bộ ban đầu của camera.
    /// </summary>
    private void StopAndRestore()
    {
        // Dừng coroutine nếu đang hoạt động
        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
            shakeCoroutine = null;
        }

        // Đưa camera về đúng vị trí gốc nếu đang rung dở
        if (isShaking)
        {
            transform.localPosition = baseLocalPos;
            isShaking = false;
        }
    }

    /// <summary>
    /// Coroutine thực hiện dịch chuyển ngẫu nhiên vị trí camera mỗi khung hình trong suốt thời lượng rung.
    /// </summary>
    /// <param name="duration">Tổng thời gian thực hiện hiệu ứng rung (giây).</param>
    /// <param name="magnitude">Độ lệch ngẫu nhiên tối đa theo từng trục X, Y.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
    private IEnumerator DoShake(float duration, float magnitude)
    {
        isShaking = true;
        // Thời gian đã trôi qua kể từ lúc bắt đầu rung
        float elapsed = 0f;

        while (elapsed < duration)
        {
            // Sinh độ lệch ngẫu nhiên theo hai trục X và Y trong khoảng [-magnitude, magnitude]
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;

            // Áp dụng vị trí rung mới dựa trên vị trí gốc (giữ nguyên trục Z)
            transform.localPosition = new Vector3(baseLocalPos.x + x, baseLocalPos.y + y, baseLocalPos.z);
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Khôi phục camera về chính xác vị trí gốc và đặt lại trạng thái
        transform.localPosition = baseLocalPos;
        isShaking = false;
        shakeCoroutine = null;
    }
}
