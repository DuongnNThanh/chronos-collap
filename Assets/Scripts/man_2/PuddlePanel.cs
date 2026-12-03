using UnityEngine;
using UnityEngine.UI;

/// <summary>Panel phóng to vũng máu của người vợ (Phase 2): hiện bốn chữ số mật khẩu tủ ngăn kéo (1918) viết bằng máu.
/// Ảnh vung_mau_so (Python hoặc Gemini, thay file cùng tên là được) được vẽ vừa khít màn hình, giữ tỉ lệ. Không có chữ hướng dẫn.</summary>
public class PuddlePanel : MonoBehaviour
{
    public Sprite puddleSprite;
    private bool built;

    public void Open()
    {
        Build();
        Man2Ui.Front(transform);
        gameObject.SetActive(true);
    }

    private void Build()
    {
        if (built) return;
        built = true;
        var img = Man2Ui.Img(transform, "Puddle", puddleSprite, Color.white, false);
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(70f, 70f); rt.offsetMax = new Vector2(-70f, -70f);
        img.preserveAspect = true;
        Man2Ui.KeepCloseOnTop(transform);
    }
}
