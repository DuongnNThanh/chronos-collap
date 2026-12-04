using UnityEngine;

public class CrazyClock : MonoBehaviour
{
    [Header("Kéo 2 object Kim từ Hierarchy vào đây")]
    public Transform hourHand;
    public Transform minuteHand;

    [Header("Cấu hình quay loạn")]
    public bool isSpinningWildly = true;
    public float minMinuteSpeed = 260f;   // Tốc độ tối thiểu (độ/giây)
    public float maxMinuteSpeed = 950f;   // Tốc độ tối đa lúc giật mạnh
    public float hourSpeedRatio = 0.35f;  // Tỷ lệ tốc độ kim giờ so với kim phút
    public float minBurstInterval = 0.25f;// Khoảng thời gian ngắn nhất trước khi đổi nhịp
    public float maxBurstInterval = 1.1f; // Khoảng thời gian dài nhất trước khi đổi nhịp
    [Range(0f, 1f)]
    public float reverseDirectionChance = 0.45f; // Xác suất kim đột ngột quay ngược chiều

    [Header("Mốc giờ dừng lại khi ổn định (Tùy chọn)")]
    [Range(1, 12)] public int targetHour = 3;
    [Range(0, 59)] public int targetMinute = 15;
    public float settleSmoothSpeed = 6f;

    private float currentMinuteVelocity;
    private float currentHourVelocity;
    private float nextChangeTimer;
    private bool isSettling = false;

    private void Start()
    {
        if (isSpinningWildly)
            PickNextErraticBurst();
    }

    private void Update()
    {
        if (hourHand == null || minuteHand == null) return;

        if (isSpinningWildly)
        {
            nextChangeTimer -= Time.deltaTime;
            if (nextChangeTimer <= 0f)
            {
                PickNextErraticBurst();
            }

            // Rung nhẹ biên độ ngẫu nhiên tạo cảm giác trục đồng hồ bị kẹt/nhiễu loạn
            float jitter = Random.Range(-35f, 35f) * Time.deltaTime;
            minuteHand.Rotate(0f, 0f, currentMinuteVelocity * Time.deltaTime + jitter);
            hourHand.Rotate(0f, 0f, currentHourVelocity * Time.deltaTime - jitter * 0.5f);
        }
        else if (isSettling)
        {
            float targetMinAngle = -(targetMinute / 60f) * 360f;
            float targetHourAngle = -(((targetHour % 12) + targetMinute / 60f) / 12f) * 360f;

            Quaternion minRot = Quaternion.Euler(0f, 0f, targetMinAngle);
            Quaternion hourRot = Quaternion.Euler(0f, 0f, targetHourAngle);

            minuteHand.localRotation = Quaternion.Slerp(minuteHand.localRotation, minRot, Time.deltaTime * settleSmoothSpeed);
            hourHand.localRotation = Quaternion.Slerp(hourHand.localRotation, hourRot, Time.deltaTime * settleSmoothSpeed);
        }
    }

    private void PickNextErraticBurst()
    {
        nextChangeTimer = Random.Range(minBurstInterval, maxBurstInterval);

        float minDir = Random.value < reverseDirectionChance ? 1f : -1f; // -1 là thuận chiều kim đồng hồ
        float hourDir = Random.value < 0.5f ? -minDir : minDir;         // Kim giờ có thể quay ngược với kim phút

        float speed = Random.Range(minMinuteSpeed, maxMinuteSpeed);
        currentMinuteVelocity = minDir * speed;
        currentHourVelocity = hourDir * speed * Random.Range(hourSpeedRatio * 0.6f, hourSpeedRatio * 1.5f);
    }

    // Gọi hàm này từ UnityEvent (VD: sau khi xả 3 van) nếu muốn đồng hồ ngừng quay loạn và chỉ vào giờ gợi ý
    public void StopWildSpinAndSettle()
    {
        isSpinningWildly = false;
        isSettling = true;
    }

    public void ResumeWildSpin()
    {
        isSettling = false;
        isSpinningWildly = true;
        PickNextErraticBurst();
    }
}