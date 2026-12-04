using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class button_animation : MonoBehaviour
{
    public Image targetImage; // Kéo cái Image của BTN_Cabinet vào đây
    public float blinkDuration = 0.5f; // Thời gian nhấp nháy
    public int blinkCount = 3; // Số lần nhấp nháy
    public Color blinkColor = Color.red; // Màu lúc nhấp nháy (có thể chỉnh trong Unity)

    private bool isBlinking = false;

    // Hàm này sẽ được gọi khi bấm nút
    public void StartBlink()
    {
        if (!isBlinking)
        {
            StartCoroutine(BlinkRoutine());
        }
    }

    IEnumerator BlinkRoutine()
    {
        isBlinking = true;
        Color originalColor = targetImage.color;

        for (int i = 0; i < blinkCount; i++)
        {
            // Đổi sang màu nhấp nháy (Alpha 0.5 để nhìn xuyên qua được)
            targetImage.color = new Color(blinkColor.r, blinkColor.g, blinkColor.b, 0.5f);
            yield return new WaitForSeconds(blinkDuration / 2);

            // Trả về trong suốt hoàn toàn
            targetImage.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0f);
            yield return new WaitForSeconds(blinkDuration / 2);
        }

        // Đảm bảo trả về trạng thái ban đầu
        targetImage.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0f);
        isBlinking = false;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
