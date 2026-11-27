using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Danh sách tên Scene theo đúng thứ tự")]
    public string[] levelSceneNames = { "Man_1", "Man_2", "Man_3", "Man_4", "Man_5" };

    // GameManager nằm ở GỐC prefab core_system (cùng Canvas, túi đồ, EventSystem...), mỗi scene đã có core_system riêng.
    // KHÔNG dùng DontDestroyOnLoad: nếu giữ lại thì cả core_system của scene cũ (kể cả lớp trắng đang phủ kín màn hình)
    // bị mang sang scene mới, còn core_system của scene mới (Canvas + panel + túi đồ của nó) lại bị xóa -> màn hình trắng.
    // Tiến độ đã lưu bằng PlayerPrefs nên không cần giữ đối tượng này giữa các scene.
    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Đồng đội chỉ cần gọi hàm này ở sự kiện onPuzzleSolved của câu đố cuối màn
    public void CompleteCurrentLevel()
    {
        string currentScene = SceneManager.GetActiveScene().name;
        int currentIndex = System.Array.IndexOf(levelSceneNames, currentScene);

        if (currentIndex >= 0)
        {
            // Lưu tiến độ màn cao nhất đã mở khóa (mặc định mở sẵn màn 1)
            int nextLevelNumber = currentIndex + 2;
            int unlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 1);
            if (nextLevelNumber > unlockedLevel)
            {
                PlayerPrefs.SetInt("UnlockedLevel", nextLevelNumber);
                PlayerPrefs.Save();
            }

            // Chuyển sang màn tiếp theo hoặc quay về MainMenu nếu xong màn 5
            if (currentIndex + 1 < levelSceneNames.Length)
            {
                LoadLevel(levelSceneNames[currentIndex + 1]);
            }
            else
            {
                LoadLevel("MainMenu");
            }
        }
    }

    public void LoadLevel(string sceneName)
    {
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.ClearAllItems();
        }
        SceneManager.LoadScene(sceneName);
    }
}