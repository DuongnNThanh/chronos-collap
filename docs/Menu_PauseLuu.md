# Menu chính, pause và lưu tiến độ (2026-12-04)

**Dựng:** menu `Chronos > Menu > Build Main Menu` (tạo `Assets/Scenes/MainMenu.unity`, đặt làm scene đầu tiên trong Build Settings). Giao diện do code dựng lúc chạy, scene chỉ có camera + EventSystem + `MainMenuController`.

| Thành phần | File | Việc |
|---|---|---|
| Menu chính | `Assets/Scripts/menu/MainMenuController.cs` | Tiếp tục / Chọn màn (5 thẻ, khóa, "Sắp ra mắt" cho Màn 5) / Cài đặt (âm lượng, chế độ thử mở mọi màn, xóa tiến độ) / Thoát |
| Pause | `Assets/Scripts/core/PauseMenu.cs` | Tự tạo ở mọi scene `Man_*`; phím Esc hoặc nút hai vạch góc trên-phải (bên trái túi đồ); dừng game (`Time.timeScale = 0`) |
| Lưu | `Assets/Scripts/core/SaveManager.cs` | PlayerPrefs: scene + phase lần cuối. Vào scene `Man_*` thì tự lưu phase 1 |
| Giao diện chung | `Assets/Scripts/core/MenuUi.cs` | Nút, thanh trượt, canvas dựng bằng code |
| Màn 2 | `Man2Manager.Save.cs` | Mốc phase 2 (vợ được cứu), 3 (vợ chết); resume dựng lại cờ + hình + cấp dao, lọ tro cốt |

**Ảnh:** `Assets/Resources/Menu/menu_nen.png` (nền, đã xóa logo Gemini), `thumb_1/2/4.png` (ảnh nhỏ thẻ màn). Màn 3 chưa có ảnh nhỏ (thẻ chỉ có nền tối).

**Màn mở khóa:** PlayerPrefs `UnlockedLevel` (Màn 1 ghi 2, Màn 2 ghi 3, Màn 3 ghi 4. Thẻ Màn 1 tải scene `Man_1_Chem` (chuỗi Màn 1: Man_1_Chem → Man_1_1914 → Man_2)). Menu cho vào lại màn đã qua.

**Mức đơn giản:** chỉ nhớ màn + phase; túi đồ không lưu. Các màn khác resume về đầu scene. Muốn màn nào có phase giữa scene thì làm như `Man2Manager.Save.cs` (gọi `SaveManager.Mark(scene, phase)` + `ConsumeResumePhase` ở Start).
