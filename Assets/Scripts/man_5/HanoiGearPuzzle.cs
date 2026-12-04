using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class HanoiGearPuzzle : MonoBehaviour
{
    [Header("Liên kết cụm nhìn từ xa trên nóc máy")]
    public HanoiFarTrigger farTrigger;

    [Header("3 điểm mốc trục cọc: 0 = Trái, 1 = Giữa, 2 = Phải (Đích)")]
    public Transform[] pegs = new Transform[3];

    [Header("4 bánh răng theo thứ tự: 0 = Lớn nhất -> 3 = Nhỏ nhất")]
    public Transform[] gears = new Transform[4];

    [Header("Thông số xếp tầng trong khung Zoom")]
    public float baseLocalY = 0.25f;
    public float layerStepY = 0.35f;
    public float selectedLiftY = 1.8f;
    public int baseSortingOrder = 52;

    [Header("Mở lõi cỗ máy sau khi giải xong")]
    public GameObject energyCore;
    public float closeZoomDelay = 0.6f;
    public AudioClip coreOpenSound;
    public UnityEvent onPuzzleSolved;

    private readonly Stack<int>[] pegStacks = new Stack<int>[3]
    {
        new Stack<int>(),
        new Stack<int>(),
        new Stack<int>()
    };

    private SpriteRenderer[] gearRenderers;
    private int selectedPeg = -1;
    public bool IsSolved { get; private set; } = false;

    private void Start()
    {
        gearRenderers = new SpriteRenderer[gears.Length];
        for (int i = 0; i < gears.Length; i++)
        {
            if (gears[i] != null)
                gearRenderers[i] = gears[i].GetComponent<SpriteRenderer>();
        }

        for (int i = 0; i < gears.Length; i++)
            pegStacks[0].Push(i);

        RefreshVisuals();

        if (energyCore != null)
            energyCore.SetActive(false);
    }

    public void OnPegClicked(int pegIndex)
    {
        if (IsSolved) return;

        if (selectedPeg == -1)
        {
            if (pegStacks[pegIndex].Count > 0)
            {
                selectedPeg = pegIndex;
                RefreshVisuals();
            }
            return;
        }

        if (selectedPeg == pegIndex)
        {
            selectedPeg = -1;
            RefreshVisuals();
            return;
        }

        int movingGear = pegStacks[selectedPeg].Peek();
        bool canPlace = pegStacks[pegIndex].Count == 0 || pegStacks[pegIndex].Peek() < movingGear;

        if (canPlace)
        {
            pegStacks[selectedPeg].Pop();
            pegStacks[pegIndex].Push(movingGear);
            selectedPeg = -1;
            RefreshVisuals();
            CheckSolved();
        }
        else
        {
            selectedPeg = -1;
            RefreshVisuals();
        }
    }

    private void RefreshVisuals()
    {
        for (int p = 0; p < 3; p++)
        {
            int[] stackArray = pegStacks[p].ToArray();
            int count = stackArray.Length;

            for (int idx = 0; idx < count; idx++)
            {
                int gearId = stackArray[idx];
                int levelFromBottom = count - 1 - idx;
                bool isLifted = (p == selectedPeg && idx == 0);

                Vector3 pos = pegs[p].localPosition;
                pos.y += isLifted ? selectedLiftY : (baseLocalY + levelFromBottom * layerStepY);
                gears[gearId].localPosition = pos;

                if (gearRenderers[gearId] != null)
                {
                    gearRenderers[gearId].sortingOrder = isLifted
                        ? baseSortingOrder + 10
                        : baseSortingOrder + levelFromBottom;
                }
            }
        }
    }

    private void CheckSolved()
    {
        if (pegStacks[2].Count == gears.Length)
        {
            IsSolved = true;
            StartCoroutine(CompleteSequenceRoutine());
        }
    }

    private IEnumerator CompleteSequenceRoutine()
    {
        yield return new WaitForSeconds(closeZoomDelay);

        // Đổi sprite trên nóc máy sang Thap_ha_noi_2 và đóng khung Zoom
        if (farTrigger != null)
        {
            farTrigger.MarkAsSolved();
            if (farTrigger.zoomViewPanel != null)
                farTrigger.zoomViewPanel.SetActive(false);
        }

        AudioManager.Play(coreOpenSound);

        // Lộ lõi cỗ máy ở chính giữa
        if (energyCore != null)
            energyCore.SetActive(true);

        onPuzzleSolved?.Invoke();
    }
}