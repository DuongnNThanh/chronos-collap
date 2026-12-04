using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class MachineValveLock : MonoBehaviour
{
    [Header("Các bộ phận của cỗ máy cần khóa khi chưa xả hết 3 van")]
    [Tooltip("Kéo tất cả object tương tác trên cỗ máy ở phòng giữa vào đây (VD: Thap_Ha_Noi_Far, van xả dầu, nút bấm...)")]
    public List<GameObject> machineInteractables = new List<GameObject>();

    [Header("Phản hồi khi người chơi bấm vào máy lúc chưa xả van")]
    [Tooltip("Collider bao quanh thân máy để chặn click và báo quá nhiệt (tự tắt sau khi xả xong 3 van)")]
    public Collider2D warningBlockCollider;
    public Transform machineVisualToShake;
    public AudioClip lockedWarningSound;
    public AudioClip machineUnlockedSound;

    private Vector3 originalPos;
    private Coroutine shakeRoutine;
    public bool IsUnlocked { get; private set; } = false;

    private void Awake()
    {
        if (warningBlockCollider == null)
            warningBlockCollider = GetComponent<Collider2D>();

        if (machineVisualToShake != null)
            originalPos = machineVisualToShake.localPosition;

        SetMachineLocked(true);
    }

    private void OnMouseDown()
    {
        if (IsUnlocked) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        AudioManager.Play(lockedWarningSound);
        PlayWarningShake();
    }

    // Nối hàm này vào sự kiện On All Valves Drained () của ThreeValvesPuzzle bên phòng phải
    public void UnlockMachine()
    {
        if (IsUnlocked) return;
        IsUnlocked = true;

        SetMachineLocked(false);
        AudioManager.Play(machineUnlockedSound);
    }

    private void SetMachineLocked(bool locked)
    {
        if (warningBlockCollider != null)
            warningBlockCollider.enabled = locked;

        for (int i = 0; i < machineInteractables.Count; i++)
        {
            GameObject part = machineInteractables[i];
            if (part == null) continue;

            // EnergyCore tự quản lý ẩn/hiện theo phase nên chỉ cần mở khóa trạng thái van
            EnergyCore core = part.GetComponent<EnergyCore>();
            if (core != null)
            {
                if (!locked) core.MarkRightValvesDrained();
                continue;
            }

            Collider2D[] cols = part.GetComponentsInChildren<Collider2D>(true);
            for (int c = 0; c < cols.Length; c++)
                cols[c].enabled = !locked;

            ItemHoverGlow[] glows = part.GetComponentsInChildren<ItemHoverGlow>(true);
            for (int g = 0; g < glows.Length; g++)
            {
                if (locked) glows[g].HideGlow();
                glows[g].enabled = !locked;
            }
        }
    }

    private void PlayWarningShake()
    {
        if (machineVisualToShake == null) return;
        if (shakeRoutine != null)
            StopCoroutine(shakeRoutine);
        shakeRoutine = StartCoroutine(ShakeRoutine());
    }

    private IEnumerator ShakeRoutine()
    {
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            float damper = 1f - (t / 0.25f);
            Vector2 offset = Random.insideUnitCircle * (0.06f * damper);
            machineVisualToShake.localPosition = originalPos + new Vector3(offset.x, offset.y, 0f);
            yield return null;
        }
        machineVisualToShake.localPosition = originalPos;
        shakeRoutine = null;
    }
}