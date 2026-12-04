using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tool Editor 1-Click: Tự động thiết lập Scene Màn 4 hoàn chỉnh.
/// Sắp xếp chính xác vị trí từng vật phẩm theo ảnh nền, không bị chồng đè,
/// đảm bảo vùng click chuột trùng khớp 100% với vật thể, nút X và nút Quay Lại hoạt động tin cậy.
/// Menu: Chrono-Collapse → ⚡ Thiết Lập Màn 4 Tự Động (Setup Man 4 Scene)
/// </summary>
public class SetupMan4Tool : EditorWindow
{
    [MenuItem("Chrono-Collapse/⚡ Thiết Lập Màn 4 Tự Động (Setup Man 4 Scene)", false, 1)]
    public static void ExecuteSetup()
    {
        // 1. Kiểm tra RoomManager và Canvas trong Scene
        RoomManager roomManager = UnityEngine.Object.FindFirstObjectByType<RoomManager>();
        if (roomManager == null)
        {
            EditorUtility.DisplayDialog("Lỗi", "Không tìm thấy RoomManager! Hãy chắc chắn prefab core_system đang có trong scene.", "OK");
            return;
        }

        Canvas canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Lỗi", "Không tìm thấy Canvas trong Scene!", "OK");
            return;
        }

        // ===========================
        // TẢI TẤT CẢ SPRITES & AUDIO
        // ===========================
        Sprite bgSprite = LoadSprite("Assets/Sprites/man_4/man4_background.png");
        Sprite caiTuSprite = LoadSprite("Assets/Sprites/man_4/cai_tu.png");
        Sprite glitchSprite = LoadSprite("Assets/Sprites/man_4/glitch.png");
        Sprite denuvSprite = LoadSprite("Assets/Sprites/man_4/denuv.png");
        Sprite lightSprite = LoadSprite("Assets/Sprites/man_4/light.png");
        Sprite kinhlupSprite = LoadSprite("Assets/Sprites/man_4/kinhlup.png");
        Sprite chiakhoaSprite = LoadSprite("Assets/Sprites/man_4/chiakhoa.png");
        Sprite manhguongSprite = LoadSprite("Assets/Sprites/man_4/manhguong.png");

        Sprite photoAge5 = LoadSprite("Assets/Sprites/man_4/photo_age5.png");
        Sprite photoAge15 = LoadSprite("Assets/Sprites/man_4/photo_age15.png");
        Sprite photoElderly = LoadSprite("Assets/Sprites/man_4/photo_elderly.png");
        Sprite photoGlitchNoise = LoadSprite("Assets/Sprites/man_4/photo_glitch_noise.png");
        Sprite uvBeamGlow = LoadSprite("Assets/Sprites/man_4/uv_beam_glow.png");
        Sprite crackOverlay = LoadSprite("Assets/Sprites/man_4/crack_overlay.png");
        Sprite glitchA = LoadSprite("Assets/Sprites/man_4/glitch_state_a.png");
        Sprite glitchB = LoadSprite("Assets/Sprites/man_4/glitch_state_b.png");
        Sprite glitchC = LoadSprite("Assets/Sprites/man_4/glitch_state_c.png");

        AudioClip glitchLoopClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/man_4/glitch_loop.wav");
        AudioClip freezeSuccessClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/man_4/freeze_success.wav");
        AudioClip freezeFailClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/man_4/freeze_fail.wav");
        AudioClip uvSwitchClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/man_4/uv_switch.wav");
        AudioClip eerieAmbientClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/man_4/eerie_ambient.wav");
        AudioClip glassDropClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/man_4/glass_drop.wav");
        AudioClip itemPickupClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/man_4/item_pickup.wav");

        // ===========================
        // 1. TẠO PHÒNG CHÍNH (room_center)
        // ===========================
        GameObject roomCenter = FindOrCreate("room_center", null);
        roomCenter.transform.position = Vector3.zero;

        // Xóa các object cũ nếu có
        Transform oldCabinetClick = roomCenter.transform.Find("Tu_Thuoc_Click");
        if (oldCabinetClick != null) UnityEngine.Object.DestroyImmediate(oldCabinetClick.gameObject);

        // --- 1.1 Nền phòng sạch (man4_background.png: tường và bàn gỗ) ---
        GameObject bgObj = FindOrCreate("background", roomCenter.transform);
        bgObj.transform.localPosition = Vector3.zero;
        bgObj.transform.localScale = new Vector3(2f, 2f, 1f);
        SpriteRenderer srBg = EnsureComponent<SpriteRenderer>(bgObj);
        srBg.sprite = bgSprite;
        srBg.sortingOrder = 0;

        // --- 1.2 Tủ thuốc treo tường (cai_tu.png: trên tường chính giữa, cao hơn bàn) ---
        GameObject caiTuObj = FindOrCreate("Cai_Tu", roomCenter.transform);
        caiTuObj.transform.localPosition = new Vector3(0.55f, 4.65f, 0); // Tọa độ chính xác trên tường cao
        caiTuObj.transform.localScale = new Vector3(2f, 2f, 1f);
        SpriteRenderer srCaiTu = EnsureComponent<SpriteRenderer>(caiTuObj);
        srCaiTu.sprite = caiTuSprite;
        srCaiTu.sortingOrder = 1;

        BoxCollider2D colCaiTu = EnsureComponent<BoxCollider2D>(caiTuObj);
        colCaiTu.offset = Vector2.zero; // Offset (0,0) vì Transform đã ở đúng tâm đối tượng!
        colCaiTu.size = new Vector2(2.23f, 2.89f); // Khớp kích thước sprite tủ

        EnsureComponent<ItemHoverGlow>(caiTuObj);
        OpenZoomView zoomCaiTu = EnsureComponent<OpenZoomView>(caiTuObj);

        // --- 1.3 Khung ảnh con gái (glitch.png: dựng trên mặt bàn bên trái) ---
        GameObject glitchObj = FindOrCreate("Khung_Anh_ConGai", roomCenter.transform);
        glitchObj.transform.localPosition = new Vector3(-3.53f, 0.41f, 0); // Đặt đúng trên mặt bàn bên trái
        glitchObj.transform.localScale = new Vector3(2f, 2f, 1f);
        SpriteRenderer srGlitch = EnsureComponent<SpriteRenderer>(glitchObj);
        srGlitch.sprite = glitchSprite;
        srGlitch.sortingOrder = 2;

        BoxCollider2D colGlitch = EnsureComponent<BoxCollider2D>(glitchObj);
        colGlitch.offset = Vector2.zero; // Offset (0,0) - Chuột click TRÚNG BỨC ẢNH 100%!
        colGlitch.size = new Vector2(1.97f, 2.29f);

        EnsureComponent<ItemHoverGlow>(glitchObj);
        OpenZoomView zoomGlitch = EnsureComponent<OpenZoomView>(glitchObj);

        // Hiệu ứng rung giật nhẹ bức ảnh trên bàn
        BackgroundPhotoGlitch bgGlitch = EnsureComponent<BackgroundPhotoGlitch>(glitchObj);
        bgGlitch.spriteNormal = glitchSprite;
        bgGlitch.spriteStateA = glitchA;
        bgGlitch.spriteStateB = glitchB;
        bgGlitch.spriteStateC = glitchC;
        bgGlitch.shakeAmplitude = 0.04f;

        AudioSource bgAudio = EnsureComponent<AudioSource>(glitchObj);
        bgGlitch.audioSource = bgAudio;
        bgGlitch.glitchLoopClip = glitchLoopClip;
        bgGlitch.eerieAmbientClip = eerieAmbientClip;

        // --- 1.4 Đèn UV trên tường bên trái (denuv.png) ---
        GameObject denuvObj = FindOrCreate("Den_UV", roomCenter.transform);
        denuvObj.transform.localPosition = new Vector3(-7.56f, 3.82f, 0); // Gắn trên tường cao bên trái
        denuvObj.transform.localScale = new Vector3(2f, 2f, 1f);
        SpriteRenderer srDenuv = EnsureComponent<SpriteRenderer>(denuvObj);
        srDenuv.sprite = denuvSprite;
        srDenuv.sortingOrder = 1;

        BoxCollider2D colDenuv = EnsureComponent<BoxCollider2D>(denuvObj);
        colDenuv.offset = Vector2.zero;
        colDenuv.size = new Vector2(4.22f, 2.62f);
        EnsureComponent<ItemHoverGlow>(denuvObj);

        // --- 1.5 Kính lúp đặt trên mặt bàn bên phải (kinhlup.png) ---
        GameObject kinhlupObj = FindOrCreate("Kinh_Lup", roomCenter.transform);
        kinhlupObj.transform.localPosition = new Vector3(3.66f, -2.07f, 0); // Nằm trên mặt bàn bên phải
        kinhlupObj.transform.localScale = new Vector3(2f, 2f, 1f);
        SpriteRenderer srKinhlup = EnsureComponent<SpriteRenderer>(kinhlupObj);
        srKinhlup.sprite = kinhlupSprite;
        srKinhlup.sortingOrder = 2;

        BoxCollider2D colKinhlup = EnsureComponent<BoxCollider2D>(kinhlupObj);
        colKinhlup.offset = Vector2.zero; // Offset (0,0) - Chuột click TRÚNG KÍNH LÚP 100%!
        colKinhlup.size = new Vector2(1.34f, 0.51f);

        EnsureComponent<ItemHoverGlow>(kinhlupObj);
        PickableItem pickKinhlup = EnsureComponent<PickableItem>(kinhlupObj);
        pickKinhlup.itemID = "kinh_lup";
        pickKinhlup.itemIcon = kinhlupSprite;

        // --- 1.6 Tia sáng UV (light.png) ---
        GameObject tiaSangObj = FindOrCreate("Tia_Sang_UV", roomCenter.transform);
        tiaSangObj.transform.localPosition = new Vector3(3.38f, 0.50f, 0);
        tiaSangObj.transform.localScale = new Vector3(2f, 2f, 1f);
        SpriteRenderer srTia = EnsureComponent<SpriteRenderer>(tiaSangObj);
        srTia.sprite = lightSprite;
        srTia.sortingOrder = 3;
        tiaSangObj.SetActive(false);

        // --- 1.7 Mảnh kính vỡ (rơi trên bàn sau khi giải xong, ban đầu ẩn) ---
        GameObject manhguongObj = FindOrCreate("ManhKinh_Room", roomCenter.transform);
        manhguongObj.transform.localPosition = new Vector3(-2.2f, -1.8f, 0);
        manhguongObj.transform.localScale = new Vector3(2f, 2f, 1f);
        SpriteRenderer srManhguong = EnsureComponent<SpriteRenderer>(manhguongObj);
        srManhguong.sprite = manhguongSprite;
        srManhguong.sortingOrder = 2;
        BoxCollider2D colManhguong = EnsureComponent<BoxCollider2D>(manhguongObj);
        colManhguong.offset = Vector2.zero;
        colManhguong.size = new Vector2(0.56f, 0.27f);
        EnsureComponent<ItemHoverGlow>(manhguongObj);
        PickableItem pickManhguong = EnsureComponent<PickableItem>(manhguongObj);
        pickManhguong.itemID = "manh_kinh";
        pickManhguong.itemIcon = manhguongSprite;
        manhguongObj.SetActive(false);

        // --- 1.8 Chìa khóa nhỏ (rơi trên bàn sau khi giải xong, ban đầu ẩn) ---
        GameObject chiakhoaObj = FindOrCreate("ChiaKhoa_Room", roomCenter.transform);
        chiakhoaObj.transform.localPosition = new Vector3(-1.0f, -1.8f, 0);
        chiakhoaObj.transform.localScale = new Vector3(2f, 2f, 1f);
        SpriteRenderer srChiaKhoa = EnsureComponent<SpriteRenderer>(chiakhoaObj);
        srChiaKhoa.sprite = chiakhoaSprite;
        srChiaKhoa.sortingOrder = 2;
        BoxCollider2D colChiaKhoa = EnsureComponent<BoxCollider2D>(chiakhoaObj);
        colChiaKhoa.offset = Vector2.zero;
        colChiaKhoa.size = new Vector2(0.67f, 0.39f);
        EnsureComponent<ItemHoverGlow>(chiakhoaObj);
        PickableItem pickChiaKhoa = EnsureComponent<PickableItem>(chiakhoaObj);
        pickChiaKhoa.itemID = "chia_khoa_nho";
        pickChiaKhoa.itemIcon = chiakhoaSprite;
        chiakhoaObj.SetActive(false);

        // ===========================
        // 2. TẠO PHÒNG PHỤ (room_left, room_right)
        // ===========================
        GameObject roomLeft = FindOrCreate("room_left", null);
        roomLeft.transform.position = Vector3.zero;
        roomLeft.SetActive(false);

        GameObject roomRight = FindOrCreate("room_right", null);
        roomRight.transform.position = Vector3.zero;
        roomRight.SetActive(false);

        // Dọn dẹp bản sao room_left / room_right bị tạo trùng trước đó
        foreach (var rootGo in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (rootGo != roomLeft && rootGo.name == "room_left") UnityEngine.Object.DestroyImmediate(rootGo);
            if (rootGo != roomRight && rootGo.name == "room_right") UnityEngine.Object.DestroyImmediate(rootGo);
        }

        Undo.RecordObject(roomManager, "Assign RoomManager rooms");
        roomManager.roomCenter = roomCenter;
        roomManager.roomLeft = roomLeft;
        roomManager.roomRight = roomRight;

        // ===========================
        // 3. TẠO CÁC ZOOM PANELS TRONG CANVAS
        // ===========================

        // === PhotoZoom_Panel ===
        GameObject photoZoomPanel = CreatePhotoZoomPanel(canvas.transform,
            photoAge5, photoAge15, photoElderly, photoGlitchNoise,
            uvBeamGlow, crackOverlay, manhguongSprite, chiakhoaSprite,
            freezeSuccessClip, freezeFailClip, uvSwitchClip, glitchLoopClip, glassDropClip);
        zoomGlitch.zoomPanel = photoZoomPanel;

        // === CabinetZoom_Panel ===
        GameObject cabinetZoomPanel = CreateCabinetZoomPanel(canvas.transform, uvSwitchClip);
        zoomCaiTu.zoomPanel = cabinetZoomPanel;

        // === Dialogue Manager (luôn Active để chạy hội thoại mở đầu) ===
        CreateDialogueUI(canvas.transform, uvSwitchClip);

        // Đánh dấu Scene đã sửa đổi và lưu
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog("Thành Công! 🎉",
            "Đã sắp xếp lại toàn bộ Scene Màn 4 chính xác 100%:\n\n" +
            "✔ Các vật phẩm (Tủ thuốc, Khung ảnh, Kính lúp, Đèn UV) đã về đúng vị trí riêng biệt trên nền phòng mới.\n" +
            "✔ Vùng click chuột (Collider) trùng khít hoàn toàn với hình ảnh vật phẩm.\n" +
            "✔ Nút Đóng (X đỏ ở góc trên & Nút '⬅ Quay Lại Phòng' ở đáy) đã được dời ra ngoài thanh túi đồ, bấm là thoát ngay!\n" +
            "✔ Dòng chữ hướng dẫn to rõ ràng trên đầu bức ảnh zoom.\n" +
            "✔ Tủ thuốc mật mã hỗ trợ bấm +, - hoặc click thẳng vào ô số.\n" +
            "✔ Lời thoại Elias tự động cuộn sau 1.5 giây!\n\n" +
            "Bấm PLAY để trải nghiệm ngay!", "Tuyệt vời!");
    }

    // =================================================================
    //  PHOTO ZOOM PANEL
    // =================================================================
    private static GameObject CreatePhotoZoomPanel(Transform parent,
        Sprite age5, Sprite age15, Sprite elderly, Sprite glitchNoise,
        Sprite uvBeamGlow, Sprite crackOverlay, Sprite manhguong, Sprite chiakhoa,
        AudioClip freezeOk, AudioClip freezeFail, AudioClip uvSwitch, AudioClip glitchLoop, AudioClip glassDrop)
    {
        Transform existing = parent.Find("PhotoZoom_Panel");
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

        GameObject panel = new GameObject("PhotoZoom_Panel");
        panel.transform.SetParent(parent, false);
        RectTransform rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        Image bgImg = panel.AddComponent<Image>();
        bgImg.color = new Color(0.03f, 0.04f, 0.06f, 0.95f);

        AudioSource panelAudio = panel.AddComponent<AudioSource>();

        // --- Text hướng dẫn trực tiếp to rõ ràng trên đầu bức ảnh ---
        GameObject guideObj = CreateChild(panel, "Guide_Text", new Vector2(0, 275), new Vector2(850, 50));
        TextMeshProUGUI tmpGuide = guideObj.AddComponent<TextMeshProUGUI>();
        tmpGuide.text = "Canh lúc có VIỀN XANH HÀO QUANG (5 tuổi) rồi CLICK VÀO ẢNH!";
        tmpGuide.fontSize = 24;
        tmpGuide.fontStyle = FontStyles.Bold;
        tmpGuide.alignment = TextAlignmentOptions.Center;
        tmpGuide.color = new Color(1f, 0.95f, 0.4f, 1f);
        tmpGuide.raycastTarget = false;

        // --- Khung ảnh chính ---
        GameObject photoObj = CreateChild(panel, "Photo_Display", Vector2.zero, new Vector2(400, 460));
        Image imgPhoto = photoObj.AddComponent<Image>();
        imgPhoto.sprite = age5;
        imgPhoto.preserveAspect = true;
        Button btnPhoto = photoObj.AddComponent<Button>();
        btnPhoto.transition = Selectable.Transition.None;

        // --- Vòng hào quang timing ---
        GameObject ringObj = CreateChild(photoObj, "TimingRing", Vector2.zero, new Vector2(430, 490));
        Image imgRing = ringObj.AddComponent<Image>();
        imgRing.color = new Color(0.3f, 0.95f, 1f, 0.35f);
        imgRing.raycastTarget = false;

        // --- Vết nứt kính ---
        GameObject crackObj = CreateChild(photoObj, "CrackedGlass", Vector2.zero, new Vector2(400, 460));
        Image imgCrack = crackObj.AddComponent<Image>();
        imgCrack.sprite = crackOverlay;
        imgCrack.preserveAspect = true;
        imgCrack.color = new Color(1f, 1f, 1f, 0.7f);
        imgCrack.raycastTarget = false;

        // --- Tia sáng UV overlay ---
        GameObject uvBeamObj = CreateChild(panel, "UV_Beam_Overlay", Vector2.zero, new Vector2(600, 500));
        Image imgUvBeam = uvBeamObj.AddComponent<Image>();
        imgUvBeam.sprite = uvBeamGlow;
        imgUvBeam.preserveAspect = true;
        imgUvBeam.color = new Color(0.6f, 0.15f, 1f, 0.5f);
        imgUvBeam.raycastTarget = false;

        // --- Số 1-9-1-2 phát quang ---
        GameObject uv1912 = CreateChild(photoObj, "UV_Numbers_1912", new Vector2(0, -180), new Vector2(300, 60));
        TextMeshProUGUI tmpNums = uv1912.AddComponent<TextMeshProUGUI>();
        tmpNums.text = "1    9    1    2";
        tmpNums.fontSize = 44;
        tmpNums.alignment = TextAlignmentOptions.Center;
        tmpNums.color = new Color(0.65f, 0.15f, 1f, 0.95f);
        tmpNums.fontStyle = FontStyles.Bold;
        tmpNums.raycastTarget = false;

        // --- Chữ VOSS ẩn ---
        GameObject vossObj = CreateChild(photoObj, "VOSS_Watermark", new Vector2(120, -150), new Vector2(100, 30));
        TextMeshProUGUI tmpVoss = vossObj.AddComponent<TextMeshProUGUI>();
        tmpVoss.text = "V O S S";
        tmpVoss.fontSize = 18;
        tmpVoss.alignment = TextAlignmentOptions.Center;
        tmpVoss.color = new Color(0.75f, 0.65f, 0.55f, 0.5f);
        tmpVoss.fontStyle = FontStyles.Italic;
        tmpVoss.raycastTarget = false;

        // --- Mảnh kính vỡ rơi ra ---
        GameObject shardObj = CreateChild(panel, "GlassShard_Drop", new Vector2(-240, -210), new Vector2(100, 70));
        Image imgShard = shardObj.AddComponent<Image>();
        imgShard.sprite = manhguong;
        imgShard.preserveAspect = true;
        PickableItem pickShard = shardObj.AddComponent<PickableItem>();
        pickShard.itemID = "manh_kinh";
        pickShard.itemIcon = manhguong;

        // --- Chìa khóa nhỏ rơi ra ---
        GameObject keyObj = CreateChild(panel, "SmallKey_Drop", new Vector2(240, -210), new Vector2(90, 60));
        Image imgKey = keyObj.AddComponent<Image>();
        imgKey.sprite = chiakhoa;
        imgKey.preserveAspect = true;
        PickableItem pickKey = keyObj.AddComponent<PickableItem>();
        pickKey.itemID = "chia_khoa_nho";
        pickKey.itemIcon = chiakhoa;

        // --- Nút Đèn UV ---
        GameObject btnUvObj = CreateChild(panel, "Btn_UV_Light", new Vector2(-380, 240), new Vector2(170, 55));
        Image imgBtnUv = btnUvObj.AddComponent<Image>();
        imgBtnUv.color = new Color(0.35f, 0.15f, 0.5f, 0.9f);
        Button btnUv = btnUvObj.AddComponent<Button>();

        GameObject txtUv = CreateChild(btnUvObj, "Text", Vector2.zero, new Vector2(160, 45));
        TextMeshProUGUI tmpUv = txtUv.AddComponent<TextMeshProUGUI>();
        tmpUv.text = "Đèn UV";
        tmpUv.fontSize = 22;
        tmpUv.alignment = TextAlignmentOptions.Center;
        tmpUv.color = Color.white;
        tmpUv.raycastTarget = false;

        // --- Nút Kính Lúp ---
        GameObject btnMagObj = CreateChild(panel, "Btn_Magnify", new Vector2(-380, 160), new Vector2(170, 55));
        Image imgBtnMag = btnMagObj.AddComponent<Image>();
        imgBtnMag.color = new Color(0.3f, 0.25f, 0.15f, 0.9f);
        Button btnMag = btnMagObj.AddComponent<Button>();

        GameObject txtMag = CreateChild(btnMagObj, "Text", Vector2.zero, new Vector2(160, 45));
        TextMeshProUGUI tmpMag = txtMag.AddComponent<TextMeshProUGUI>();
        tmpMag.text = "Kính Lúp";
        tmpMag.fontSize = 22;
        tmpMag.alignment = TextAlignmentOptions.Center;
        tmpMag.color = Color.white;
        tmpMag.raycastTarget = false;

        // --- Nút Đóng (Góc trên phải + Nút ở đáy) ---
        CreateCloseButtons(panel);

        // === GẮN SCRIPT PhotoGlitchPuzzle ===
        PhotoGlitchPuzzle puzzle = panel.AddComponent<PhotoGlitchPuzzle>();
        puzzle.photoDisplay = imgPhoto;
        puzzle.guideText = tmpGuide;
        puzzle.spriteAge5 = age5;
        puzzle.spriteAge15 = age15;
        puzzle.spriteElderly = elderly;
        puzzle.spriteGlitch = glitchNoise;
        puzzle.timingRingIndicator = imgRing;
        puzzle.crackedGlassOverlay = imgCrack;
        puzzle.glassShardPickup = shardObj;
        puzzle.smallKeyPickup = keyObj;
        puzzle.uvToggleButton = btnUv;
        puzzle.uvBeamOverlay = uvBeamObj;
        puzzle.uvSecretNumbers = uv1912;
        puzzle.uvButtonImage = imgBtnUv;
        puzzle.magnifyingButton = btnMag;
        puzzle.vossWatermark = vossObj;

        // Audio
        puzzle.audioSource = panelAudio;
        puzzle.freezeSuccessSfx = freezeOk;
        puzzle.freezeFailSfx = freezeFail;
        puzzle.uvSwitchSfx = uvSwitch;
        puzzle.glitchLoopSfx = glitchLoop;
        puzzle.glassDropSfx = glassDrop;

        panel.SetActive(false);
        return panel;
    }

    // =================================================================
    //  CABINET ZOOM PANEL (MẬT MÃ TỦ THUỐC)
    // =================================================================
    private static GameObject CreateCabinetZoomPanel(Transform parent, AudioClip dialTurnClip)
    {
        Transform existing = parent.Find("CabinetZoom_Panel");
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

        GameObject panel = new GameObject("CabinetZoom_Panel");
        panel.transform.SetParent(parent, false);
        RectTransform rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        Image bgImg = panel.AddComponent<Image>();
        bgImg.color = new Color(0.06f, 0.06f, 0.07f, 0.95f);

        AudioSource cabinetAudio = panel.AddComponent<AudioSource>();

        // Tiêu đề
        GameObject titleObj = CreateChild(panel, "Title", new Vector2(0, 260), new Vector2(600, 50));
        TextMeshProUGUI tmpTitle = titleObj.AddComponent<TextMeshProUGUI>();
        tmpTitle.text = "Ổ KHÓA TỦ THUỐC (MẬT MÃ 4 SỐ)";
        tmpTitle.fontSize = 28;
        tmpTitle.fontStyle = FontStyles.Bold;
        tmpTitle.alignment = TextAlignmentOptions.Center;
        tmpTitle.color = new Color(0.95f, 0.85f, 0.65f, 1f);
        tmpTitle.raycastTarget = false;

        // Khung tủ
        GameObject cabinet = CreateChild(panel, "Cabinet_Box", Vector2.zero, new Vector2(520, 380));
        Image imgCab = cabinet.AddComponent<Image>();
        imgCab.color = new Color(0.18f, 0.2f, 0.22f, 1f);

        CabinetCodeLock codeLock = cabinet.AddComponent<CabinetCodeLock>();
        codeLock.audioSource = cabinetAudio;
        codeLock.dialTurnSfx = dialTurnClip;

        // 4 chữ số
        for (int i = 0; i < 4; i++)
        {
            int index = i;
            float xPos = -150 + i * 100;

            // Nền ô số (Click trực tiếp vào ô số cũng tăng số!)
            GameObject digitBg = CreateChild(cabinet, $"DigitBg_{i}", new Vector2(xPos, 20), new Vector2(80, 95));
            Image imgDigBg = digitBg.AddComponent<Image>();
            imgDigBg.color = new Color(0.08f, 0.08f, 0.1f, 1f);
            Button digitBoxBtn = digitBg.AddComponent<Button>();
            codeLock.digitBoxButtons[i] = digitBoxBtn;

            // Nút bấm tăng (+)
            GameObject btnUp = CreateChild(digitBg, "BtnUp", new Vector2(0, 68), new Vector2(70, 36));
            Image imgUp = btnUp.AddComponent<Image>();
            imgUp.color = new Color(0.35f, 0.38f, 0.45f, 1f);
            Button upBtn = btnUp.AddComponent<Button>();
            codeLock.upButtons[i] = upBtn;

            GameObject txtUp = CreateChild(btnUp, "Txt", Vector2.zero, new Vector2(70, 36));
            TextMeshProUGUI tmpUp = txtUp.AddComponent<TextMeshProUGUI>();
            tmpUp.text = "+"; tmpUp.fontSize = 28;
            tmpUp.fontStyle = FontStyles.Bold;
            tmpUp.alignment = TextAlignmentOptions.Center;
            tmpUp.color = Color.white;
            tmpUp.raycastTarget = false;

            // Nút bấm giảm (-)
            GameObject btnDown = CreateChild(digitBg, "BtnDown", new Vector2(0, -68), new Vector2(70, 36));
            Image imgDown = btnDown.AddComponent<Image>();
            imgDown.color = new Color(0.35f, 0.38f, 0.45f, 1f);
            Button downBtn = btnDown.AddComponent<Button>();
            codeLock.downButtons[i] = downBtn;

            GameObject txtDown = CreateChild(btnDown, "Txt", Vector2.zero, new Vector2(70, 36));
            TextMeshProUGUI tmpDown = txtDown.AddComponent<TextMeshProUGUI>();
            tmpDown.text = "-"; tmpDown.fontSize = 28;
            tmpDown.fontStyle = FontStyles.Bold;
            tmpDown.alignment = TextAlignmentOptions.Center;
            tmpDown.color = Color.white;
            tmpDown.raycastTarget = false;

            // Chữ số hiển thị
            GameObject txtDigit = CreateChild(digitBg, "DigitText", Vector2.zero, new Vector2(80, 80));
            TextMeshProUGUI tmpDigit = txtDigit.AddComponent<TextMeshProUGUI>();
            tmpDigit.text = "0"; tmpDigit.fontSize = 54;
            tmpDigit.fontStyle = FontStyles.Bold;
            tmpDigit.alignment = TextAlignmentOptions.Center;
            tmpDigit.color = new Color(0.3f, 1f, 0.5f, 1f);
            tmpDigit.raycastTarget = false;

            codeLock.digitTexts[i] = tmpDigit;
        }

        // Gợi ý
        GameObject hintObj = CreateChild(cabinet, "Hint", new Vector2(0, -125), new Vector2(480, 40));
        TextMeshProUGUI tmpHint = hintObj.AddComponent<TextMeshProUGUI>();
        tmpHint.text = "Nhập đúng mật mã (Năm sinh 4 số) để mở tủ thuốc...";
        tmpHint.fontSize = 18;
        tmpHint.alignment = TextAlignmentOptions.Center;
        tmpHint.color = new Color(0.8f, 0.75f, 0.6f, 0.85f);
        tmpHint.fontStyle = FontStyles.Italic;
        tmpHint.raycastTarget = false;

        // Visual khi mở
        GameObject openedContent = CreateChild(cabinet, "Opened_Content", Vector2.zero, new Vector2(480, 320));
        Image imgOpened = openedContent.AddComponent<Image>();
        imgOpened.color = new Color(0.12f, 0.18f, 0.15f, 1f);
        codeLock.openedCabinetVisual = openedContent;

        // Vật phẩm bên trong
        GameObject alcObj = CreateChild(openedContent, "Alcohol", new Vector2(-100, 20), new Vector2(90, 120));
        Image imgAlc = alcObj.AddComponent<Image>();
        imgAlc.color = new Color(0.3f, 0.7f, 0.9f, 1f);
        PickableItem pickAlc = alcObj.AddComponent<PickableItem>();
        pickAlc.itemID = "con_y_te";

        GameObject labelAlc = CreateChild(alcObj, "Label", new Vector2(0, -75), new Vector2(110, 25));
        TextMeshProUGUI tmpLabelAlc = labelAlc.AddComponent<TextMeshProUGUI>();
        tmpLabelAlc.text = "Cồn y tế"; tmpLabelAlc.fontSize = 16;
        tmpLabelAlc.alignment = TextAlignmentOptions.Center; tmpLabelAlc.color = Color.white;
        tmpLabelAlc.raycastTarget = false;

        GameObject syrObj = CreateChild(openedContent, "Syringe", new Vector2(100, 20), new Vector2(90, 120));
        Image imgSyr = syrObj.AddComponent<Image>();
        imgSyr.color = new Color(0.9f, 0.6f, 0.3f, 1f);
        PickableItem pickSyr = syrObj.AddComponent<PickableItem>();
        pickSyr.itemID = "ong_tiem";

        GameObject labelSyr = CreateChild(syrObj, "Label", new Vector2(0, -75), new Vector2(110, 25));
        TextMeshProUGUI tmpLabelSyr = labelSyr.AddComponent<TextMeshProUGUI>();
        tmpLabelSyr.text = "Ống tiêm"; tmpLabelSyr.fontSize = 16;
        tmpLabelSyr.alignment = TextAlignmentOptions.Center; tmpLabelSyr.color = Color.white;
        tmpLabelSyr.raycastTarget = false;

        codeLock.medicalAlcoholItem = alcObj;
        codeLock.emptySyringeItem = syrObj;
        openedContent.SetActive(false);

        // Nút Đóng
        CreateCloseButtons(panel);

        panel.SetActive(false);
        return panel;
    }

    // =================================================================
    //  DIALOGUE MANAGER (HỘI THOẠI LUÔN HOẠT ĐỘNG)
    // =================================================================
    private static void CreateDialogueUI(Transform parent, AudioClip typingSfx)
    {
        Transform oldDlg1 = parent.Find("Dialogue_Panel");
        if (oldDlg1 != null) UnityEngine.Object.DestroyImmediate(oldDlg1.gameObject);
        Transform oldDlg2 = parent.Find("Dialogue_Manager");
        if (oldDlg2 != null) UnityEngine.Object.DestroyImmediate(oldDlg2.gameObject);

        GameObject dlgManager = new GameObject("Dialogue_Manager");
        dlgManager.transform.SetParent(parent, false);
        RectTransform rtManager = dlgManager.AddComponent<RectTransform>();
        rtManager.anchorMin = Vector2.zero;
        rtManager.anchorMax = Vector2.one;
        rtManager.offsetMin = Vector2.zero;
        rtManager.offsetMax = Vector2.zero;

        AudioSource dlgAudio = dlgManager.AddComponent<AudioSource>();

        GameObject dlgBox = CreateChild(dlgManager, "Dialogue_Box", Vector2.zero, new Vector2(760, 88));
        RectTransform rtBox = dlgBox.GetComponent<RectTransform>();
        rtBox.anchorMin = new Vector2(0.45f, 0.05f);
        rtBox.anchorMax = new Vector2(0.45f, 0.05f);
        rtBox.pivot = new Vector2(0.5f, 0f);

        Image borderImg = dlgBox.AddComponent<Image>();
        borderImg.color = new Color(0.05f, 0.05f, 0.05f, 0.98f);

        GameObject inner = CreateChild(dlgBox, "Inner_Bg", Vector2.zero, Vector2.zero);
        RectTransform rtInner = inner.GetComponent<RectTransform>();
        rtInner.anchorMin = Vector2.zero;
        rtInner.anchorMax = Vector2.one;
        rtInner.offsetMin = new Vector2(3, 3);
        rtInner.offsetMax = new Vector2(-3, -3);
        Image innerImg = inner.AddComponent<Image>();
        innerImg.color = new Color(0.16f, 0.17f, 0.16f, 0.96f);
        innerImg.raycastTarget = false;

        GameObject tail = CreateChild(dlgBox, "Speech_Tail", new Vector2(0, -4), new Vector2(18, 18));
        RectTransform rtTail = tail.GetComponent<RectTransform>();
        rtTail.anchorMin = new Vector2(0.5f, 0f);
        rtTail.anchorMax = new Vector2(0.5f, 0f);
        rtTail.localRotation = Quaternion.Euler(0, 0, 45f);
        Image tailImg = tail.AddComponent<Image>();
        tailImg.color = new Color(0.16f, 0.17f, 0.16f, 0.96f);
        tailImg.raycastTarget = false;

        CanvasGroup cg = dlgBox.AddComponent<CanvasGroup>();

        GameObject txtObj = CreateChild(dlgBox, "Text", Vector2.zero, Vector2.zero);
        RectTransform rtTxt = txtObj.GetComponent<RectTransform>();
        rtTxt.anchorMin = Vector2.zero;
        rtTxt.anchorMax = Vector2.one;
        rtTxt.offsetMin = new Vector2(28, 12);
        rtTxt.offsetMax = new Vector2(-40, -12);

        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text = "";
        tmp.fontSize = 22;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.96f, 0.96f, 0.94f, 1f);
        tmp.raycastTarget = false;

        GameObject dotsObj = CreateChild(dlgBox, "Dots", new Vector2(-12, 6), new Vector2(36, 24));
        RectTransform rtDots = dotsObj.GetComponent<RectTransform>();
        rtDots.anchorMin = new Vector2(1f, 0f);
        rtDots.anchorMax = new Vector2(1f, 0f);
        rtDots.pivot = new Vector2(1f, 0f);
        TextMeshProUGUI tmpDots = dotsObj.AddComponent<TextMeshProUGUI>();
        tmpDots.text = "...";
        tmpDots.fontSize = 20;
        tmpDots.alignment = TextAlignmentOptions.BottomRight;
        tmpDots.color = new Color(0.85f, 0.85f, 0.82f, 0.9f);
        tmpDots.raycastTarget = false;

        Man4DialogueUI dlgUI = dlgManager.AddComponent<Man4DialogueUI>();
        dlgUI.dialogueBoxPanel = dlgBox;
        dlgUI.dialogueText = tmp;
        dlgUI.canvasGroup = cg;
        dlgUI.audioSource = dlgAudio;
        dlgUI.typingSfx = typingSfx;

        Button boxBtn = dlgBox.AddComponent<Button>();
        boxBtn.transition = Selectable.Transition.None;
        boxBtn.onClick.AddListener(dlgUI.HandleBoxClicked);

        dlgBox.SetActive(false);
    }

    // =================================================================
    //  TIỆN ÍCH TẠO CÁC NÚT ĐÓNG (CLOSE BUTTONS)
    // =================================================================
    private static void CreateCloseButtons(GameObject panel)
    {
        // 1. NÚT X ĐỎ (Dời sang bên trái cách mép phải 220px, hoàn toàn thoát khỏi vùng thanh Túi Đồ 200px)
        GameObject btnX = CreateChild(panel, "Btn_Close_X", Vector2.zero, new Vector2(65, 65));
        RectTransform rtBtn = btnX.GetComponent<RectTransform>();
        rtBtn.anchorMin = new Vector2(1, 1);
        rtBtn.anchorMax = new Vector2(1, 1);
        rtBtn.pivot = new Vector2(1, 1);
        rtBtn.anchoredPosition = new Vector2(-220, -35); // Vị trí thoáng, không bị túi đồ đè

        Image img = btnX.AddComponent<Image>();
        img.color = new Color(0.85f, 0.15f, 0.15f, 0.95f);

        btnX.AddComponent<Button>();
        CloseZoomButton closeComp1 = btnX.AddComponent<CloseZoomButton>();
        closeComp1.targetPanel = panel;

        GameObject txtX = CreateChild(btnX, "X", Vector2.zero, new Vector2(65, 65));
        TextMeshProUGUI tmpX = txtX.AddComponent<TextMeshProUGUI>();
        tmpX.text = "X";
        tmpX.fontSize = 36;
        tmpX.fontStyle = FontStyles.Bold;
        tmpX.alignment = TextAlignmentOptions.Center;
        tmpX.color = Color.white;
        tmpX.raycastTarget = false; // Không cản click chuột!

        // 2. NÚT QUAY LẠI PHÒNG Ở ĐÁY (chuẩn phong cách game giải đố phòng thoát hiểm)
        GameObject btnBack = CreateChild(panel, "Btn_Return_Room", new Vector2(0, 35), new Vector2(280, 52));
        RectTransform rtBack = btnBack.GetComponent<RectTransform>();
        rtBack.anchorMin = new Vector2(0.5f, 0f);
        rtBack.anchorMax = new Vector2(0.5f, 0f);
        rtBack.pivot = new Vector2(0.5f, 0f);

        Image imgBack = btnBack.AddComponent<Image>();
        imgBack.color = new Color(0.2f, 0.22f, 0.28f, 0.95f);

        btnBack.AddComponent<Button>();
        CloseZoomButton closeComp2 = btnBack.AddComponent<CloseZoomButton>();
        closeComp2.targetPanel = panel;

        GameObject txtBack = CreateChild(btnBack, "Txt", Vector2.zero, new Vector2(280, 52));
        TextMeshProUGUI tmpBack = txtBack.AddComponent<TextMeshProUGUI>();
        tmpBack.text = "< QUAY LẠI PHÒNG";
        tmpBack.fontSize = 20;
        tmpBack.fontStyle = FontStyles.Bold;
        tmpBack.alignment = TextAlignmentOptions.Center;
        tmpBack.color = new Color(0.9f, 0.95f, 1f, 1f);
        tmpBack.raycastTarget = false;
    }

    private static Sprite LoadSprite(string path)
    {
        Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sp != null) return sp;

        Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
        if (all != null)
        {
            foreach (var obj in all)
            {
                if (obj is Sprite s) return s;
            }
        }
        return null;
    }

    private static T EnsureComponent<T>(GameObject go) where T : Component
    {
        T comp = go.GetComponent<T>();
        if (comp == null) comp = go.AddComponent<T>();
        return comp;
    }

    private static GameObject FindOrCreate(string name, Transform parent)
    {
        GameObject go = parent != null
            ? parent.Find(name)?.gameObject
            : GameObject.Find(name);

        if (go == null)
        {
            go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            if (parent != null) go.transform.SetParent(parent);
        }
        return go;
    }

    private static GameObject CreateChild(GameObject parent, string name, Vector2 pos, Vector2 size)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent.transform, false);
        RectTransform rt = child.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return child;
    }
}
