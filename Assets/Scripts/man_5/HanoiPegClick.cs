using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider2D))]
public class HanoiPegClick : MonoBehaviour
{
    public HanoiGearPuzzle puzzle;

    [Tooltip("Gán 0, 1, 2 nếu gắn trên Cọc; để -1 nếu gắn trực tiếp trên Bánh răng")]
    public int fixedPegIndex = -1;

    private void OnMouseDown()
    {
        if (puzzle == null) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (fixedPegIndex >= 0)
        {
            puzzle.OnPegClicked(fixedPegIndex);
            return;
        }

        // Nếu bấm trực tiếp vào bánh răng -> tự tìm cọc gần nhất theo trục X
        int nearestPeg = 0;
        float minDist = float.MaxValue;
        for (int i = 0; i < puzzle.pegs.Length; i++)
        {
            float d = Mathf.Abs(transform.localPosition.x - puzzle.pegs[i].localPosition.x);
            if (d < minDist)
            {
                minDist = d;
                nearestPeg = i;
            }
        }
        puzzle.OnPegClicked(nearestPeg);
    }
}