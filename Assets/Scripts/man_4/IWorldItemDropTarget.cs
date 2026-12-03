using UnityEngine;

/// <summary>
/// Interface cho các vật thể ngoài phòng 2D nhận tương tác khi người chơi KÉO THẢ một vật phẩm từ Túi đồ vào.
/// </summary>
public interface IWorldItemDropTarget
{
    bool OnItemDroppedFromInventory(string itemID);
}
