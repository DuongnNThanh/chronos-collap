using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Tự động dựng toàn bộ 3 Phase của Màn 4 theo tài liệu nhomgame5.docx với 4 phòng xoay vòng:
///   room_left (Buồng tối) - room_center (Nhà Elias) - room_right (Phòng bệnh nhân) - room_lab (Phòng thí nghiệm).
/// - Phase 1: Bức ảnh nghịch lý (UV 1917 + kính lúp) -> Tủ thuốc (Chìa khóa + 1912) -> Xác bác sĩ cắt chỉ đỏ lấy Cuộn phim, Lam kính.
/// - Phase 2: Buồng tối rửa phim (room_left: Khay A 3s -> B 1s -> C 2s) -> Hút máu cổ xác -> soi Kính hiển vi (room_lab: lắp 2 núm, lấy nét, đếm 4 gai).
/// - Phase 3: Cắt áo hái Hoa Rễ Đỏ (room_right) -> Cối giã, Đèn cồn, Phễu lọc 4ml Vaccine (room_lab) -> Thông gió 4 bu-lông & Cutscene (room_right).
/// </summary>
public static class Man4Phase1Builder
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBuildOnMan4Load()
    {
        GameObject center = FindRootInActiveScene("room_center", false);
        if (center == null || center.transform.Find("Khung_Anh_ConGai") == null) return;

        Man4GameState.Reset();
        Man4DialogueUI.EnsureInstance();

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.ExpandCapacity(12);
        }
        InventorySlotEnhancer.AttachToAllInventorySlots(canvas);

        SyncAllFourRoomsWorldOnly(resetExistingRooms: false);
        SafeRun("FixRoomManagerAndNavigation", () => FixRoomManagerAndNavigation(canvas.transform, hookRuntimeUI: true));
        SafeRun("AttachAllRuntimeZoomPanels", () => AttachAllRuntimeZoomPanels(canvas.transform, center));
    }

    /// <summary>
    /// Dựng / đồng bộ toàn bộ 4 phòng World (room_center, room_left, room_right, room_lab) và RoomManager.
    /// An toàn cho cả Edit Mode lẫn Play Mode (không tạo Canvas/ZoomPanel/Dialogue_Manager).
    /// </summary>
    public static void SyncAllFourRoomsWorldOnly(bool resetExistingRooms)
    {
        SafeRun("FixRoomManagerAndNavigation_World", () => FixRoomManagerAndNavigation(null, hookRuntimeUI: false));
        SafeRun("SetupCenterRoomWorld", () => SetupCenterRoomWorld(resetExistingRooms));
        SafeRun("SetupLeftRoomWorld", () => SetupLeftRoomWorld(resetExistingRooms));
        SafeRun("SetupRightRoomWorld", () => SetupRightRoomWorld(resetExistingRooms));
        SafeRun("SetupLabRoomWorld", () => SetupLabRoomWorld(resetExistingRooms));
    }

    private static void AttachAllRuntimeZoomPanels(Transform canvasTransform, GameObject center)
    {
        SafeRun("SetupPhotoGlitchPuzzle", () => SetupPhotoGlitchPuzzle(canvasTransform, center));
        SafeRun("SetupCabinetPuzzle", () => SetupCabinetPuzzle(canvasTransform, center));

        // 1. Giường Elias (room_center)
        Transform bedTr = center != null ? center.transform.Find("Cai_Giuong_Elias") : null;
        if (bedTr != null)
        {
            Transform oldPanel = canvasTransform.Find("BedZoom_Panel");
            if (oldPanel != null) DestroySafe(oldPanel.gameObject);

            SpriteRenderer srSheet = null;
            Transform sheetTr = bedTr.Find("Ga_Giuong_Elias");
            if (sheetTr != null) srSheet = sheetTr.GetComponent<SpriteRenderer>();

            OpenZoomView ozvBed = bedTr.GetComponent<OpenZoomView>() ?? bedTr.gameObject.AddComponent<OpenZoomView>();
            ozvBed.zoomPanel = CreateEliasBedPanel(canvasTransform, srSheet);
        }

        // 2. Phòng bệnh nhân (room_right)
        RoomManager rm = Object.FindFirstObjectByType<RoomManager>();
        GameObject roomRight = rm != null && rm.roomRight != null ? rm.roomRight : FindRootInActiveScene("room_right", false);
        if (roomRight != null)
        {
            Transform drainTr = roomRight.transform.Find("Cong_Thoat_Nuoc");
            if (drainTr != null)
            {
                Transform oldDrain = canvasTransform.Find("DrainZoom_Panel");
                if (oldDrain != null) DestroySafe(oldDrain.gameObject);
                OpenZoomView ozvDrain = drainTr.GetComponent<OpenZoomView>() ?? drainTr.gameObject.AddComponent<OpenZoomView>();
                ozvDrain.zoomPanel = CreateWardDrainPanel(canvasTransform);
            }

            Transform corpseTr = roomRight.transform.Find("Corpse_Doctor");
            if (corpseTr != null)
            {
                Transform oldCorpse = canvasTransform.Find("CorpseZoom_Panel");
                if (oldCorpse != null) DestroySafe(oldCorpse.gameObject);
                OpenZoomView ozvCorpse = corpseTr.GetComponent<OpenZoomView>() ?? corpseTr.gameObject.AddComponent<OpenZoomView>();
                ozvCorpse.zoomPanel = CreateCorpseZoomPanel(canvasTransform);
            }

            Transform ventTr = roomRight.transform.Find("Ventilation_Object");
            if (ventTr != null)
            {
                Transform oldVent = canvasTransform.Find("VentilationZoom_Panel");
                if (oldVent != null) DestroySafe(oldVent.gameObject);
                OpenZoomView ozvVent = ventTr.GetComponent<OpenZoomView>() ?? ventTr.gameObject.AddComponent<OpenZoomView>();
                ozvVent.zoomPanel = CreateVentilationPanel(canvasTransform);
            }
        }

        // 3. Phòng thí nghiệm (room_lab)
        GameObject roomLab = rm != null && rm.roomLab != null ? rm.roomLab : FindRootInActiveScene("room_lab", false);
        if (roomLab != null)
        {
            Transform microTr = roomLab.transform.Find("Microscope_Object");
            if (microTr != null)
            {
                Transform oldMicro = canvasTransform.Find("MicroscopeZoom_Panel");
                if (oldMicro != null) DestroySafe(oldMicro.gameObject);
                OpenZoomView ozvMicro = microTr.GetComponent<OpenZoomView>() ?? microTr.gameObject.AddComponent<OpenZoomView>();
                ozvMicro.zoomPanel = CreateMicroscopePanel(canvasTransform);
            }

            Transform stationTr = roomLab.transform.Find("VaccineStation_Object");
            if (stationTr != null)
            {
                Transform oldStation = canvasTransform.Find("VaccineCraftZoom_Panel");
                if (oldStation != null) DestroySafe(oldStation.gameObject);
                OpenZoomView ozvStation = stationTr.GetComponent<OpenZoomView>() ?? stationTr.gameObject.AddComponent<OpenZoomView>();
                ozvStation.zoomPanel = CreateVaccineCraftPanel(canvasTransform);
            }
        }
    }

    private static void SafeRun(string stepName, System.Action action)
    {
        try
        {
            action();
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[Man4Builder] Lỗi ở bước {stepName}: {ex}");
        }
    }

    private static void DestroySafe(GameObject go)
    {
        if (go == null) return;
        if (Application.isPlaying) Object.Destroy(go);
        else Object.DestroyImmediate(go);
    }

    private static void ClearChildrenSafe(Transform parent)
    {
        if (parent == null) return;
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            DestroySafe(parent.GetChild(i).gameObject);
        }
    }

    private static GameObject FindRootInActiveScene(string targetName, bool destroyDuplicates)
    {
        GameObject found = null;
        foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.name == targetName)
            {
                if (found == null) found = go;
                else if (destroyDuplicates) DestroySafe(go);
            }
        }
        return found;
    }

    private static void FixRoomManagerAndNavigation(Transform canvasTransform, bool hookRuntimeUI)
    {
        RoomManager rm = Object.FindFirstObjectByType<RoomManager>();
        if (rm == null) return;

        // Đưa core_system (chứa Main Camera) về chuẩn (0, 0, 0) giống Man_1 1 để khung hình không bị lệch trái!
        GameObject coreSys = FindRootInActiveScene("core_system", false);
        if (coreSys != null)
        {
            coreSys.transform.localPosition = Vector3.zero;
        }
        else if (rm.transform.root != null && rm.transform.root.name.Contains("core_system"))
        {
            rm.transform.root.localPosition = Vector3.zero;
        }

        GameObject center = FindRootInActiveScene("room_center", false);
        GameObject left = FindRootInActiveScene("room_left", true);
        GameObject right = FindRootInActiveScene("room_right", true);

        if (left == null) left = new GameObject("room_left");
        if (right == null) right = new GameObject("room_right");

        // Phòng thứ 4: PHÒNG THÍ NGHIỆM (room_lab) - nằm sau Phòng bệnh nhân trong vòng xoay
        GameObject lab = FindRootInActiveScene("room_lab", true);
        if (lab == null) lab = new GameObject("room_lab");

        if (center != null) center.SetActive(true);
        left.SetActive(false);
        right.SetActive(false);
        lab.SetActive(false);

        rm.roomCenter = center;
        rm.roomLeft = left;
        rm.roomRight = right;
        rm.roomLab = lab;
        rm.enableLabRoom = false; // Khóa vòng xoay Phòng thí nghiệm cho tới khi mở cửa hầm bí mật dưới giường Elias!

        if (!hookRuntimeUI || canvasTransform == null) return;

        Transform rightArrow = canvasTransform.Find("btn_right_arrow");
        if (rightArrow != null)
        {
            Button btnR = rightArrow.GetComponent<Button>();
            if (btnR != null) { btnR.onClick.RemoveAllListeners(); btnR.onClick.AddListener(rm.MoveRight); }
        }
        Transform leftArrow = canvasTransform.Find("btn_left_arrow");
        if (leftArrow != null)
        {
            Button btnL = leftArrow.GetComponent<Button>();
            if (btnL != null) { btnL.onClick.RemoveAllListeners(); btnL.onClick.AddListener(rm.MoveLeft); }
        }

        if (rm.GetComponent<Man4RoomSwipeController>() == null)
        {
            rm.gameObject.AddComponent<Man4RoomSwipeController>();
        }
    }

    private static Sprite LoadRuntimeSprite(string path)
    {
#if UNITY_EDITOR
        try
        {
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp != null && sp.texture != null && sp.rect.width > 1f && sp.rect.height > 1f) return sp;
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            if (all != null)
            {
                foreach (var obj in all)
                {
                    if (obj is Sprite s && s != null && s.texture != null && s.rect.width > 1f && s.rect.height > 1f)
                        return s;
                }
            }
        }
        catch
        {
            // Nếu .meta chưa kịp reimport xong trong Unity, tự động chuyển xuống đọc trực tiếp file PNG bên dưới
        }
#endif
        // Bảo hiểm đọc trực tiếp PNG từ đĩa nếu meta chưa kịp cập nhật trong Unity!
        try
        {
            if (System.IO.File.Exists(path))
            {
                byte[] bytes = System.IO.File.ReadAllBytes(path);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (ImageConversion.LoadImage(tex, bytes))
                {
                    tex.name = System.IO.Path.GetFileNameWithoutExtension(path);
                    return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[Man4Builder] Không nạp được ảnh {path}: {ex.Message}");
        }
        return null;
    }

    private static AudioClip LoadRuntimeAudio(string path)
    {
#if UNITY_EDITOR
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
#else
        return null;
#endif
    }

    // =========================================================================
    // 1. ROOM CENTER: PHÒNG KHUNG CẢNH NHÀ ELIAS (m4_background.png + CỬA TRÁI/PHẢI + CÁI GIƯỜNG BÍ MẬT)
    // =========================================================================
    private static void SetupCenterRoomWorld(bool resetExisting)
    {
        GameObject center = FindRootInActiveScene("room_center", false);
        if (center == null) return;

        // 1. Thay nền mới m4_background.png của nhà Elias (căn giữa (0,0), chuẩn 28.6f x 16.0f đúng tỷ lệ 16:9 như Man_1 1)
        Transform bg = center.transform.Find("background");
        if (bg != null)
        {
            Sprite spNewBg = LoadRuntimeSprite("Assets/Sprites/man_4/m4_background.png");
            SpriteRenderer srBg = bg.GetComponent<SpriteRenderer>();
            if (srBg != null && spNewBg != null)
            {
                srBg.sprite = spNewBg;
                bg.localPosition = Vector3.zero;
                Vector2 bSize = spNewBg.bounds.size;
                bg.localScale = new Vector3(28.6f / Mathf.Max(0.01f, bSize.x), 16.0f / Mathf.Max(0.01f, bSize.y), 1f);
            }
            else
            {
                bg.localPosition = Vector3.zero;
                bg.localScale = new Vector3(1.04f, 1.04f, 1f);
            }
        }

        // 2. Căn chỉnh Bức ảnh con gái, Kính lúp, Đèn UV & Tủ thuốc khớp lên mặt bàn & tường của m4_background.png
        Transform khungAnhTr = center.transform.Find("Khung_Anh_ConGai");
        if (khungAnhTr != null)
        {
            if (resetExisting)
            {
                khungAnhTr.localPosition = new Vector3(-1.24f, -0.25f, 0f);
                khungAnhTr.localScale = new Vector3(1.45f, 1.55f, 1f);
            }
            SpriteRenderer srKhung = khungAnhTr.GetComponent<SpriteRenderer>();
            Sprite spGlitch = LoadRuntimeSprite("Assets/Sprites/man_4/glitch.png");
            if (srKhung != null && (srKhung.sprite == null || resetExisting) && spGlitch != null) srKhung.sprite = spGlitch;

            BackgroundPhotoGlitch bgGlitch = khungAnhTr.GetComponent<BackgroundPhotoGlitch>();
            if (bgGlitch != null)
            {
                if (bgGlitch.spriteNormal == null || resetExisting) bgGlitch.spriteNormal = spGlitch;
                if (bgGlitch.spriteStateA == null || resetExisting) bgGlitch.spriteStateA = LoadRuntimeSprite("Assets/Sprites/man_4/glitch_state_a.png");
                if (bgGlitch.spriteStateB == null || resetExisting) bgGlitch.spriteStateB = LoadRuntimeSprite("Assets/Sprites/man_4/glitch_state_b.png");
                if (bgGlitch.spriteStateC == null || resetExisting) bgGlitch.spriteStateC = LoadRuntimeSprite("Assets/Sprites/man_4/glitch_state_c.png");
            }
        }

        Transform kinhLupTr = center.transform.Find("Kinh_Lup");
        if (kinhLupTr != null)
        {
            if (resetExisting)
            {
                kinhLupTr.localPosition = new Vector3(2.59f, -1.90f, 0f);
                kinhLupTr.localScale = new Vector3(1.55f, 1.65f, 1f);
            }
            Sprite spLup = LoadRuntimeSprite("Assets/Sprites/man_4/kinhlup.png");
            SpriteRenderer srLup = kinhLupTr.GetComponent<SpriteRenderer>();
            if (srLup != null && (srLup.sprite == null || resetExisting) && spLup != null) srLup.sprite = spLup;
            PickableItem piLup = kinhLupTr.GetComponent<PickableItem>();
            if (piLup != null && (piLup.itemIcon == null || resetExisting) && spLup != null) piLup.itemIcon = spLup;
        }

        Transform denUvTr = center.transform.Find("Den_UV");
        if (denUvTr != null)
        {
            if (resetExisting)
            {
                denUvTr.localPosition = new Vector3(-1.24f, 4.05f, 0f);
                denUvTr.localScale = new Vector3(1.35f, 1.40f, 1f);
            }
            Sprite spUv = LoadRuntimeSprite("Assets/Sprites/man_4/denuv.png");
            SpriteRenderer srUv = denUvTr.GetComponent<SpriteRenderer>();
            if (srUv != null && (srUv.sprite == null || resetExisting) && spUv != null) srUv.sprite = spUv;
        }

        Transform caiTuTr = center.transform.Find("Cai_Tu");
        if (caiTuTr != null)
        {
            if (resetExisting)
            {
                caiTuTr.localPosition = new Vector3(4.87f, 3.17f, 0f);
                caiTuTr.localScale = new Vector3(1.50f, 1.60f, 1f);
            }
            Sprite spTu = LoadRuntimeSprite("Assets/Sprites/man_4/cai_tu.png");
            SpriteRenderer srTu = caiTuTr.GetComponent<SpriteRenderer>();
            if (srTu != null && (srTu.sprite == null || resetExisting) && spTu != null) srTu.sprite = spTu;
        }

        if (resetExisting)
        {
            Transform oldL = center.transform.Find("Door_To_Left");
            if (oldL != null) DestroySafe(oldL.gameObject);
            Transform oldR = center.transform.Find("Door_To_Right");
            if (oldR != null) DestroySafe(oldR.gameObject);
            Transform oldBed = center.transform.Find("Cai_Giuong_Elias");
            if (oldBed != null) DestroySafe(oldBed.gameObject);
        }

        // 3. Cánh cửa trái (door_left.png) áp sát tường nghiêng bên trái -> dẫn vào Buồng tối (room_left = 0)
        // Viết cấu trúc giống hệt Door_To_Right để không bao giờ lỗi!
        Transform oldDoorL = center.transform.Find("Door_To_Left");
        if (oldDoorL != null && oldDoorL.GetComponent<DoorTransition>() == null)
        {
            DestroySafe(oldDoorL.gameObject);
            oldDoorL = null;
        }
        if (oldDoorL == null)
        {
            GameObject doorL = new GameObject("Door_To_Left");
            doorL.transform.SetParent(center.transform, false);
            doorL.transform.localPosition = new Vector3(-12.25f, -2.15f, 0f);
            doorL.transform.localScale = new Vector3(2.45f, 3.45f, 1f);
            SpriteRenderer srDL = doorL.AddComponent<SpriteRenderer>();
            srDL.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/door_left.png");
            srDL.sortingOrder = 2;
            doorL.AddComponent<BoxCollider2D>().size = new Vector2(1.25f, 3.1f);
            doorL.AddComponent<ItemHoverGlow>();
            DoorTransition dtL = doorL.AddComponent<DoorTransition>();
            dtL.targetDirection = DoorTransition.Direction.Left;
            dtL.directTargetRoomIndex = 0; // Luôn mở thẳng vào Buồng tối
            dtL.doorOpenSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_mo_cua.mp3");
        }

        // 4. Cánh cửa phải (door_right.png) đứng ở tường sau bên trái chiếc bàn (giống ảnh mẫu) -> dẫn qua Phòng bệnh nhân (room_right = 2)
        if (center.transform.Find("Door_To_Right") == null)
        {
            GameObject doorR = new GameObject("Door_To_Right");
            doorR.transform.SetParent(center.transform, false);
            doorR.transform.localPosition = new Vector3(-7.77f, -1.54f, 0f);
            doorR.transform.localScale = new Vector3(2.15f, 2.50f, 1f);
            SpriteRenderer srDR = doorR.AddComponent<SpriteRenderer>();
            srDR.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/door_right.png");
            srDR.sortingOrder = 1;
            doorR.AddComponent<BoxCollider2D>().size = new Vector2(2.55f, 3.4f);
            doorR.AddComponent<ItemHoverGlow>();
            DoorTransition dtR = doorR.AddComponent<DoorTransition>();
            dtR.targetDirection = DoorTransition.Direction.Right;
            dtR.directTargetRoomIndex = 2; // Luôn đi sang Phòng bệnh nhân
            dtR.doorOpenSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_mo_cua.mp3");
        }

        // 5. Cái giường của Elias + Ga giường bừa bộn ở góc phải phòng -> mở Focus lật ga & hầm cầu thang đi xuống Phòng thí nghiệm!
        if (center.transform.Find("Cai_Giuong_Elias") == null)
        {
            GameObject bedObj = new GameObject("Cai_Giuong_Elias");
            bedObj.transform.SetParent(center.transform, false);
            bedObj.transform.localPosition = new Vector3(9.55f, -4.65f, 0f);
            bedObj.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            bedObj.transform.localScale = new Vector3(2.05f, 2.15f, 1f);
            SpriteRenderer srBed = bedObj.AddComponent<SpriteRenderer>();
            srBed.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/cai_giuong.png");
            srBed.sortingOrder = 2;

            Sprite spSheet = LoadRuntimeSprite("Assets/Sprites/man_4/ga_giuong.png");
            if (spSheet != null)
            {
                GameObject sheetObj = new GameObject("Ga_Giuong_Elias");
                sheetObj.transform.SetParent(bedObj.transform, false);
                sheetObj.transform.localPosition = new Vector3(0.04f, 0.09f, 0f);
                sheetObj.transform.localScale = new Vector3(0.89f, 0.85f, 1f);
                SpriteRenderer srSheet = sheetObj.AddComponent<SpriteRenderer>();
                srSheet.sprite = spSheet;
                srSheet.sortingOrder = 3;
            }

            bedObj.AddComponent<BoxCollider2D>().size = new Vector2(3.8f, 2.25f);
            bedObj.AddComponent<ItemHoverGlow>();
            bedObj.AddComponent<OpenZoomView>();
        }
    }

    private static GameObject CreateEliasBedPanel(Transform canvasTransform, SpriteRenderer roomSheetSr)
    {
        GameObject panel = CreateFullScreenPanel(canvasTransform, "BedZoom_Panel", new Color(0.05f, 0.05f, 0.05f, 1f));
        EliasBedSecretPuzzle puzzle = panel.AddComponent<EliasBedSecretPuzzle>();
        puzzle.roomSheetRenderer = roomSheetSr;
        puzzle.unlockDoorSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_mo_cua.mp3");
        puzzle.caveAmbientLoopSfx = LoadRuntimeAudio("Assets/Audio/man_4/sound_hang_dong_kinh_di.wav");

        // LỚP 2 (nằm dưới lớp ga bừa bộn): Khung giường sau khi lật ga ra (cai_giuong_sau_khi _lat_ga.png) + Ổ khóa dưới đáy
        GameObject strippedLayer = new GameObject("Stripped_Bed_Layer");
        strippedLayer.transform.SetParent(panel.transform, false);
        RectTransform rtStripped = strippedLayer.AddComponent<RectTransform>();
        rtStripped.anchorMin = Vector2.zero; rtStripped.anchorMax = Vector2.one;
        rtStripped.offsetMin = Vector2.zero; rtStripped.offsetMax = Vector2.zero;
        Image imgStripped = strippedLayer.AddComponent<Image>();
        imgStripped.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/cai_giuong_sau_khi _lat_ga.png")
                             ?? LoadRuntimeSprite("Assets/Sprites/man_4/cai_giuong_sau_khi_lat_ga.png");
        imgStripped.color = Color.white;
        Button btnBoard = strippedLayer.AddComponent<Button>();
        btnBoard.transition = Selectable.Transition.None;
        btnBoard.onClick.AddListener(puzzle.OnStrippedBoardClicked);

        // Ổ khóa sắt dưới mép ván giường (khớp vị trí pixel ổ khóa trên cai_giuong_sau_khi _lat_ga.png)
        GameObject keyholeHit = CreateRect(strippedLayer.transform, "Bed_Keyhole_Target", new Vector2(9f, -390f), new Vector2(180f, 185f));
        keyholeHit.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
        BedKeyholeDropZone khDrop = keyholeHit.AddComponent<BedKeyholeDropZone>();
        khDrop.puzzle = puzzle;
        Button btnKh = keyholeHit.AddComponent<Button>();
        btnKh.transition = Selectable.Transition.None;
        btnKh.onClick.AddListener(puzzle.OnKeyholeClicked);

        // Chìa khóa mật thất cắm vào ổ & xoay tròn vặn ngược (+360 độ)
        GameObject insKey = CreateRect(keyholeHit.transform, "Inserted_Key_Visual", Vector2.zero, new Vector2(88f, 125f));
        Image imgInsKey = insKey.AddComponent<Image>();
        imgInsKey.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/key_lab.png");
        imgInsKey.preserveAspect = true;
        imgInsKey.raycastTarget = false;
        insKey.SetActive(false);

        puzzle.strippedBedLayer = strippedLayer;
        puzzle.strippedBedRect = rtStripped;
        puzzle.insertedKeyRect = insKey.GetComponent<RectTransform>();

        // LỚP 1 (mặc định ban đầu): Cận cảnh giường bừa bộn có gối & ga giường nhàu (can_canh_giuong_bua_bon.png)
        GameObject messyLayer = new GameObject("Messy_Bed_Layer");
        messyLayer.transform.SetParent(panel.transform, false);
        RectTransform rtMessy = messyLayer.AddComponent<RectTransform>();
        rtMessy.anchorMin = Vector2.zero; rtMessy.anchorMax = Vector2.one;
        rtMessy.offsetMin = Vector2.zero; rtMessy.offsetMax = Vector2.zero;
        CanvasGroup cgMessy = messyLayer.AddComponent<CanvasGroup>();
        Image imgMessy = messyLayer.AddComponent<Image>();
        imgMessy.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/can_canh_giuong_bua_bon.png");
        imgMessy.color = Color.white;
        Button btnMessy = messyLayer.AddComponent<Button>();
        btnMessy.transition = Selectable.Transition.None;
        btnMessy.onClick.AddListener(puzzle.OnMessySheetClicked);

        puzzle.messyBedLayer = messyLayer;
        puzzle.messyBedCanvasGroup = cgMessy;
        puzzle.messyBedRect = rtMessy;

        // LỚP 3: Cảnh tầng hầm & cửa hang cầu thang dẫn sang Phòng thí nghiệm (chuyen_canh_toi_lab_room.png)
        GameObject passageLayer = new GameObject("Passage_Stair_Layer");
        passageLayer.transform.SetParent(panel.transform, false);
        RectTransform rtPassage = passageLayer.AddComponent<RectTransform>();
        rtPassage.anchorMin = Vector2.zero; rtPassage.anchorMax = Vector2.one;
        rtPassage.offsetMin = Vector2.zero; rtPassage.offsetMax = Vector2.zero;
        CanvasGroup cgPassage = passageLayer.AddComponent<CanvasGroup>();
        Image imgPassage = passageLayer.AddComponent<Image>();
        imgPassage.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/chuyen_canh_toi_lab_room.png");
        imgPassage.color = Color.white;

        // Chỉ giữ đúng 2 vùng bấm cửa hang (trong suốt hoàn toàn, không hiện khung mờ):
        // 1. Cửa hang phía trên đầu cầu thang -> về lại phòng room_center (nhà Elias)
        GameObject caveDoorTop = CreateRect(passageLayer.transform, "Cave_Door_StairTop", new Vector2(365f, 360f), new Vector2(220f, 320f));
        caveDoorTop.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
        Button btnTopDoor = caveDoorTop.AddComponent<Button>();
        btnTopDoor.transition = Selectable.Transition.None;
        btnTopDoor.onClick.AddListener(puzzle.OnTopCaveDoorReturnClicked);

        // 2. Cửa hang phía dưới (vòm sáng xanh góc dưới phải) -> vào Phòng thí nghiệm (room_lab)
        GameObject caveArchRight = CreateRect(passageLayer.transform, "Cave_Arch_Right", new Vector2(735f, -275f), new Vector2(210f, 470f));
        caveArchRight.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
        Button btnBottomArch = caveArchRight.AddComponent<Button>();
        btnBottomArch.transition = Selectable.Transition.None;
        btnBottomArch.onClick.AddListener(puzzle.OnCaveStairDoorClicked);

        passageLayer.SetActive(false);
        puzzle.passageStairLayer = passageLayer;
        puzzle.passageCanvasGroup = cgPassage;
        puzzle.passageRect = rtPassage;

        // Màn tối mờ chuyển cảnh từ từ
        GameObject darkVeil = new GameObject("Transition_Dark_Veil");
        darkVeil.transform.SetParent(panel.transform, false);
        RectTransform rtVeil = darkVeil.AddComponent<RectTransform>();
        rtVeil.anchorMin = Vector2.zero; rtVeil.anchorMax = Vector2.one;
        rtVeil.offsetMin = Vector2.zero; rtVeil.offsetMax = Vector2.zero;
        Image imgVeil = darkVeil.AddComponent<Image>();
        imgVeil.color = new Color(0.03f, 0.03f, 0.04f, 0f);
        imgVeil.raycastTarget = false;
        darkVeil.SetActive(false);
        puzzle.transitionDarkVeil = imgVeil;

        CreateRustyLakeBackTriangle(panel);
        panel.SetActive(false);
        return panel;
    }

    // =========================================================================
    // 1C. ROOM LAB: PHÒNG THÍ NGHIỆM RIÊNG (phong_thi_nghiem_bg.png)
    //     Kính hiển vi đồng, Bàn điều chế (cối sứ + đèn cồn + phễu lọc), Chày sứ, Núm xoay tiêu cự thô.
    // =========================================================================
    private static void SetupLabRoomWorld(bool resetExisting)
    {
        RoomManager rm = Object.FindFirstObjectByType<RoomManager>();
        GameObject lab = rm != null && rm.roomLab != null ? rm.roomLab : FindRootInActiveScene("room_lab", false);
        if (lab == null) return;
        if (resetExisting) ClearChildrenSafe(lab.transform);
        if (lab.transform.Find("Microscope_Object") != null) return;

        // 1. Background phòng thí nghiệm căn giữa (0,0), chuẩn 28.6f x 16.0f đúng tỷ lệ 16:9 như Man_1 1
        GameObject bgObj = new GameObject("phong_thi_nghiem_bg");
        bgObj.transform.SetParent(lab.transform, false);
        bgObj.transform.localPosition = Vector3.zero;
        SpriteRenderer srBg = bgObj.AddComponent<SpriteRenderer>();
        srBg.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/phong_thi_nghiem_bg.png");
        srBg.sortingOrder = 0;
        if (srBg.sprite != null)
        {
            Vector2 bSize = srBg.sprite.bounds.size;
            bgObj.transform.localScale = new Vector3(28.6f / Mathf.Max(0.01f, bSize.x), 16.0f / Mathf.Max(0.01f, bSize.y), 1f);
        }

        // 2. Cửa sắt vẽ sẵn bên tường trái -> quay về Nhà Elias (có tiếng mở cửa)
        GameObject doorBack = new GameObject("Door_Lab_To_Ward");
        doorBack.transform.SetParent(lab.transform, false);
        doorBack.transform.localPosition = new Vector3(-12.61f, -2.36f, 0f);
        SpriteRenderer srDoor = doorBack.AddComponent<SpriteRenderer>();
        srDoor.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/door_right.png");
        srDoor.color = new Color(1f, 1f, 1f, 0.01f); // Giữ nguyên cánh cửa vẽ sẵn trên background
        srDoor.sortingOrder = 2;
        doorBack.AddComponent<BoxCollider2D>().size = new Vector2(2.8f, 7.6f);
        DoorTransition dtBack = doorBack.AddComponent<DoorTransition>();
        dtBack.targetDirection = DoorTransition.Direction.Left;
        dtBack.directTargetRoomIndex = 1; // Đi ngược cầu thang về lại Phòng nhà Elias
        dtBack.doorOpenSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_mo_cua.mp3");

        // Mặt bàn thí nghiệm trung tâm trên background nằm ở y = -2.75 (world)
        const float tableTopY = -2.75f;

        // 3. Vật phẩm nhặt: CÁI CHÀY SỨ nằm nghiêng ở mép trái mặt bàn
        Sprite spPestle = LoadRuntimeSprite("Assets/Sprites/man_4/chay_gia.png");
        GameObject pestlePick = new GameObject("Chay_Su_Pickup");
        pestlePick.transform.SetParent(lab.transform, false);
        pestlePick.transform.localPosition = new Vector3(-5.30f, tableTopY + 0.32f, 0f);
        pestlePick.transform.localRotation = Quaternion.Euler(0f, 0f, 58f);
        pestlePick.transform.localScale = new Vector3(0.60f, 0.60f, 1f);
        SpriteRenderer srPes = pestlePick.AddComponent<SpriteRenderer>();
        srPes.sprite = spPestle;
        srPes.sortingOrder = 3;
        pestlePick.AddComponent<BoxCollider2D>().size = new Vector2(1.8f, 2.5f);
        pestlePick.AddComponent<ItemHoverGlow>();
        PickableItem piPes = pestlePick.AddComponent<PickableItem>();
        piPes.itemID = "chay_gia";
        piPes.itemIcon = spPestle;

        // 4. Vật phẩm nhặt: NÚM XOAY TIÊU CỰ THÔ rơi dưới sàn gỗ sát chân bàn trái
        Sprite spCoarse = LoadRuntimeSprite("Assets/Sprites/man_4/num_xoay_tho.png");
        GameObject coarsePick = new GameObject("Num_Xoay_Tho_Pickup");
        coarsePick.transform.SetParent(lab.transform, false);
        coarsePick.transform.localPosition = new Vector3(-7.01f, -6.42f, 0f);
        coarsePick.transform.localScale = new Vector3(0.30f, 0.30f, 1f);
        SpriteRenderer srCoarse = coarsePick.AddComponent<SpriteRenderer>();
        srCoarse.sprite = spCoarse;
        srCoarse.sortingOrder = 3;
        coarsePick.AddComponent<BoxCollider2D>().size = new Vector2(2.8f, 2.8f);
        coarsePick.AddComponent<ItemHoverGlow>();
        PickableItem piCoarse = coarsePick.AddComponent<PickableItem>();
        piCoarse.itemID = "num_xoay_tho";
        piCoarse.itemIcon = spCoarse;

        // 5. KÍNH HIỂN VI ĐỒNG CỔ đứng bên phải mặt bàn -> mở Focus kính hiển vi (Câu đố 4)
        GameObject microObj = new GameObject("Microscope_Object");
        microObj.transform.SetParent(lab.transform, false);
        microObj.transform.localPosition = new Vector3(4.90f, tableTopY + 1.38f, 0f);
        microObj.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
        SpriteRenderer srMicro = microObj.AddComponent<SpriteRenderer>();
        srMicro.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/kinh_hien_vi.png");
        srMicro.sortingOrder = 2;
        microObj.AddComponent<BoxCollider2D>().size = new Vector2(1.8f, 2.9f);
        microObj.AddComponent<ItemHoverGlow>();
        microObj.AddComponent<OpenZoomView>();

        // 6. CỤM BÀN ĐIỀU CHẾ giữa mặt bàn: Cối sứ + Đèn cồn & giá ống nghiệm + Phễu lọc (Câu đố 5)
        GameObject stationObj = new GameObject("VaccineStation_Object");
        stationObj.transform.SetParent(lab.transform, false);
        stationObj.transform.localPosition = new Vector3(-0.80f, tableTopY, 0f);

        GameObject mortarProp = new GameObject("Coi_Su_Visual");
        mortarProp.transform.SetParent(stationObj.transform, false);
        mortarProp.transform.localPosition = new Vector3(-1.85f, 0.50f, 0f);
        mortarProp.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
        SpriteRenderer srM = mortarProp.AddComponent<SpriteRenderer>();
        srM.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/coi_gia.png");
        srM.sortingOrder = 2;

        GameObject burnerProp = new GameObject("Den_Con_Ong_Nghiem_Visual");
        burnerProp.transform.SetParent(stationObj.transform, false);
        burnerProp.transform.localPosition = new Vector3(0f, 1.20f, 0f);
        burnerProp.transform.localScale = new Vector3(0.26f, 0.26f, 1f);
        SpriteRenderer srB = burnerProp.AddComponent<SpriteRenderer>();
        srB.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/bo_den_con_ong_nghiem.png");
        srB.sortingOrder = 2;

        GameObject funnelProp = new GameObject("Pheu_Loc_Visual");
        funnelProp.transform.SetParent(stationObj.transform, false);
        funnelProp.transform.localPosition = new Vector3(1.50f, 0.86f, 0f);
        funnelProp.transform.localScale = new Vector3(0.58f, 0.58f, 1f);
        SpriteRenderer srF = funnelProp.AddComponent<SpriteRenderer>();
        srF.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/pheu_loc_ong_tiem.png");
        srF.sortingOrder = 2;

        // SpriteRenderer trong suốt cho root để ItemHoverGlow/OpenZoomView hoạt động
        SpriteRenderer srRoot = stationObj.AddComponent<SpriteRenderer>();
        srRoot.sprite = srM.sprite;
        srRoot.color = new Color(1f, 1f, 1f, 0f);
        BoxCollider2D colStation = stationObj.AddComponent<BoxCollider2D>();
        colStation.size = new Vector2(4.6f, 2.6f);
        colStation.offset = new Vector2(0f, 1.2f);
        stationObj.AddComponent<OpenZoomView>();
    }

    private static void CreateDoor(Transform parent, string name, Vector3 pos, bool flipX, DoorTransition.Direction dir)
    {
        GameObject door = new GameObject(name);
        door.transform.SetParent(parent, false);
        door.transform.localPosition = pos;
        door.transform.localScale = new Vector3(1.65f, 2.05f, 1f);
        SpriteRenderer sr = door.AddComponent<SpriteRenderer>();
        sr.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/door_right.png");
        sr.flipX = flipX;
        sr.sortingOrder = 1;
        door.AddComponent<BoxCollider2D>().size = new Vector2(2.2f, 4.4f);
        door.AddComponent<ItemHoverGlow>();
        DoorTransition dt = door.AddComponent<DoorTransition>();
        dt.targetDirection = dir;
        dt.doorOpenSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_mo_cua.mp3");
    }

    // =========================================================================
    // 1B. PHOTO GLITCH PUZZLE (MÀN HÌNH FOCUS CẬN CẢNH KIỂU RUSTY LAKE)
    // =========================================================================
    private static void SetupPhotoGlitchPuzzle(Transform canvasTransform, GameObject center)
    {
        Transform khungAnhTr = center != null ? center.transform.Find("Khung_Anh_ConGai") : null;
        if (khungAnhTr == null) return;
        GameObject khungAnh = khungAnhTr.gameObject;

        OpenZoomView ozv = khungAnh.GetComponent<OpenZoomView>() ?? khungAnh.AddComponent<OpenZoomView>();
        if (khungAnh.GetComponent<Collider2D>() == null)
        {
            khungAnh.AddComponent<BoxCollider2D>().size = new Vector2(1.97f, 2.29f);
        }

        Transform existing = canvasTransform.Find("PhotoZoom_Panel");
        if (existing != null)
        {
            DestroySafe(existing.gameObject);
        }

        // Nền cận cảnh riêng biệt (chỉ có mặt bàn gỗ + mảng tường sau lưng ảnh, che kín hoàn toàn bối cảnh phòng ngoài)
        GameObject panel = CreateFullScreenPanel(canvasTransform, "PhotoZoom_Panel", Color.white);
        Image panelBgImg = panel.GetComponent<Image>();
        Sprite spFocusBg = LoadRuntimeSprite("Assets/Sprites/man_4/ban_anh_focus_bg.png");
        if (spFocusBg != null)
        {
            panelBgImg.sprite = spFocusBg;
            panelBgImg.color = Color.white;
        }
        else
        {
            panelBgImg.color = new Color(0.18f, 0.16f, 0.14f, 1f);
        }

        AudioSource panelAudio = panel.AddComponent<AudioSource>();

        Sprite spAge5 = LoadRuntimeSprite("Assets/Sprites/man_4/photo_age5.png");
        Sprite spAge15 = LoadRuntimeSprite("Assets/Sprites/man_4/photo_age15.png");
        Sprite spElderly = LoadRuntimeSprite("Assets/Sprites/man_4/photo_elderly.png");
        Sprite spGlitch = LoadRuntimeSprite("Assets/Sprites/man_4/photo_glitch_noise.png");
        Sprite spUvOff = LoadRuntimeSprite("Assets/Sprites/man_4/den_uv_tat.png") ?? LoadRuntimeSprite("Assets/Sprites/man_4/denuv.png");
        Sprite spUvOn = LoadRuntimeSprite("Assets/Sprites/man_4/den_uv_bat.png") ?? spUvOff;

        // 1. Bộ Đèn UV + Dây điện + Công tắc gắn trên tường phía trên dịch sang trái
        GameObject uvLampObj = CreateRect(panel.transform, "Den_UV_Focus", new Vector2(-430f, 255f), new Vector2(460f, 290f));
        Image imgUvLamp = uvLampObj.AddComponent<Image>();
        imgUvLamp.sprite = spUvOff;
        imgUvLamp.preserveAspect = true;
        Button btnLampBody = uvLampObj.AddComponent<Button>();
        btnLampBody.transition = Selectable.Transition.None;

        // Vùng bấm chuyên biệt ngay trên hộp Công tắc điện của đèn UV
        GameObject switchHotspot = CreateRect(uvLampObj.transform, "Btn_Cong_Tac_UV", new Vector2(-177f, -55f), new Vector2(130f, 160f));
        Image imgSwHit = switchHotspot.AddComponent<Image>();
        imgSwHit.color = new Color(1f, 1f, 1f, 0.01f);
        Button btnUvSwitch = switchHotspot.AddComponent<Button>();
        btnUvSwitch.transition = Selectable.Transition.None;

        // 2. Khung ảnh con gái đặt trực tiếp trên mặt bàn gỗ (khớp bóng đổ trên bàn)
        GameObject photoObj = CreateRect(panel.transform, "Photo_Display", new Vector2(30f, -15f), new Vector2(400f, 460f));

        // Viền sáng dịu phía sau khung ảnh báo hiệu mốc 5 tuổi
        GameObject ringObj = CreateRect(photoObj.transform, "TimingRing", Vector2.zero, new Vector2(424f, 484f));
        Image imgRing = ringObj.AddComponent<Image>();
        imgRing.color = new Color(0.35f, 0.95f, 1f, 0.28f);
        imgRing.raycastTarget = false;

        Image imgPhoto = photoObj.AddComponent<Image>();
        imgPhoto.sprite = spAge5;
        imgPhoto.preserveAspect = true;
        Button btnPhoto = photoObj.AddComponent<Button>();
        btnPhoto.transition = Selectable.Transition.None;

        // Vết nứt kính khi dừng ảnh
        GameObject crackObj = CreateRect(photoObj.transform, "CrackedGlass", Vector2.zero, new Vector2(400f, 460f));
        Image imgCrack = crackObj.AddComponent<Image>();
        imgCrack.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/crack_overlay.png");
        imgCrack.preserveAspect = true;
        imgCrack.color = new Color(1f, 1f, 1f, 0.72f);
        imgCrack.raycastTarget = false;

        // Số 1-9-1-7 phát quang dưới tia UV (năm chụp ảnh lúc con gái 5 tuổi)
        GameObject uv1912 = CreateRect(photoObj.transform, "UV_Numbers_1912", new Vector2(0f, -172f), new Vector2(300f, 60f));
        TextMeshProUGUI tmpNums = uv1912.AddComponent<TextMeshProUGUI>();
        tmpNums.text = "1    9    1    7";
        tmpNums.fontSize = 44f;
        tmpNums.alignment = TextAlignmentOptions.Center;
        tmpNums.color = new Color(0.75f, 0.28f, 1f, 0.96f);
        tmpNums.fontStyle = FontStyles.Bold;
        tmpNums.raycastTarget = false;

        // Dòng chữ hơi mờ ẩn ở góc dưới phải (hiện lên khi dùng Kính Lúp soi vào: "VOSS, con gái yêu 5 tuổi")
        GameObject vossObj = CreateRect(photoObj.transform, "VOSS_Watermark", new Vector2(102f, -142f), new Vector2(160f, 68f));
        TextMeshProUGUI tmpVoss = vossObj.AddComponent<TextMeshProUGUI>();
        tmpVoss.text = "VOSS,\ncon gái yêu 5 tuổi";
        tmpVoss.fontSize = 17.5f;
        tmpVoss.lineSpacing = 4f;
        tmpVoss.alignment = TextAlignmentOptions.Center;
        tmpVoss.color = new Color(0.24f, 0.17f, 0.12f, 0.70f); // Hơi mờ tự nhiên như nét mực cũ nhưng đọc rõ
        tmpVoss.fontStyle = FontStyles.Bold | FontStyles.Italic;
        tmpVoss.raycastTarget = false;

        // Thấu kính Kính Lúp áp lên góc dưới phải bức ảnh khi soi
        GameObject magLensObj = CreateRect(photoObj.transform, "Magnifier_Lens_Overlay", new Vector2(134f, -174f), new Vector2(275f, 275f));
        Image imgMagLens = magLensObj.AddComponent<Image>();
        imgMagLens.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/kinh_lup_soi.png");
        imgMagLens.preserveAspect = true;
        imgMagLens.raycastTarget = false;

        // 3. Luồng tia sáng tím chiếu chéo từ bóng đèn UV xuống bức ảnh trên mặt bàn
        GameObject uvBeamObj = CreateRect(panel.transform, "UV_Beam_Overlay", new Vector2(-155f, 85f), new Vector2(980f, 720f));
        Image imgUvBeam = uvBeamObj.AddComponent<Image>();
        Sprite spBeamCone = LoadRuntimeSprite("Assets/Sprites/man_4/tia_uv_chieu_anh.png") ?? LoadRuntimeSprite("Assets/Sprites/man_4/uv_beam_glow.png");
        imgUvBeam.sprite = spBeamCone;
        imgUvBeam.preserveAspect = false;
        imgUvBeam.color = Color.white;
        imgUvBeam.raycastTarget = false;

        // 4. Mảnh kính vỡ & Chìa khóa nhỏ rơi thẳng xuống mặt bàn gỗ (không kèm nhãn chữ thô)
        Sprite spManh = LoadRuntimeSprite("Assets/Sprites/man_4/manhguong.png");
        GameObject shardObj = CreateCleanPickableProp(panel.transform, "GlassShard_Drop", new Vector2(-235f, -265f), new Vector2(130f, 92f),
            spManh, "manh_kinh");

        Sprite spKey = LoadRuntimeSprite("Assets/Sprites/man_4/chiakhoa.png");
        GameObject keyObj = CreateCleanPickableProp(panel.transform, "SmallKey_Drop", new Vector2(295f, -270f), new Vector2(115f, 80f),
            spKey, "chia_khoa_nho");

        // 5. Nút tam giác chỉ xuống (▼) chuẩn Rusty Lake ở chính giữa cạnh dưới để lùi ra phòng
        CreateRustyLakeBackTriangle(panel);

        PhotoGlitchPuzzle puzzle = panel.AddComponent<PhotoGlitchPuzzle>();
        puzzle.photoDisplay = imgPhoto;
        puzzle.guideText = null;
        puzzle.spriteAge5 = spAge5;
        puzzle.spriteAge15 = spAge15;
        puzzle.spriteElderly = spElderly;
        puzzle.spriteGlitch = spGlitch;
        puzzle.timingRingIndicator = imgRing;
        puzzle.crackedGlassOverlay = imgCrack;
        puzzle.glassShardPickup = shardObj;
        puzzle.smallKeyPickup = keyObj;
        puzzle.uvToggleButton = btnUvSwitch;
        puzzle.uvBeamOverlay = uvBeamObj;
        puzzle.uvSecretNumbers = uv1912;
        puzzle.uvButtonImage = imgUvLamp;
        puzzle.uvLampOffSprite = spUvOff;
        puzzle.uvLampOnSprite = spUvOn;
        puzzle.magnifierLensVisual = magLensObj;
        puzzle.vossWatermark = vossObj;

        btnLampBody.onClick.AddListener(puzzle.ToggleUvLight);

        puzzle.audioSource = panelAudio;
        puzzle.freezeSuccessSfx = LoadRuntimeAudio("Assets/Audio/man_4/freeze_success.wav");
        puzzle.freezeFailSfx = LoadRuntimeAudio("Assets/Audio/man_4/freeze_fail.wav");
        puzzle.uvSwitchSfx = LoadRuntimeAudio("Assets/Audio/man_4/uv_switch.wav");
        puzzle.glitchLoopSfx = LoadRuntimeAudio("Assets/Audio/man_4/glitch_loop.wav");
        puzzle.glassDropSfx = LoadRuntimeAudio("Assets/Audio/man_4/glass_drop.wav");

        panel.SetActive(false);
        ozv.zoomPanel = panel;

        // Cho phép click vào chiếc Đèn UV ngoài tường phòng chính cũng vào thẳng góc Focus bàn & đèn này
        Transform roomUvLampTr = center != null ? center.transform.Find("Den_UV") : null;
        if (roomUvLampTr != null)
        {
            OpenZoomView ozvUv = roomUvLampTr.GetComponent<OpenZoomView>() ?? roomUvLampTr.gameObject.AddComponent<OpenZoomView>();
            ozvUv.zoomPanel = panel;
        }
    }

    // =========================================================================
    // 2. TỦ THUỐC (CHÌA KHÓA NHỎ + MẬT MÃ 1912)
    // =========================================================================
    private static void SetupCabinetPuzzle(Transform canvasTransform, GameObject center)
    {
        Transform caiTuTr = center != null ? center.transform.Find("Cai_Tu") : null;
        if (caiTuTr == null) return;
        GameObject caiTu = caiTuTr.gameObject;

        OpenZoomView ozv = caiTu.GetComponent<OpenZoomView>() ?? caiTu.AddComponent<OpenZoomView>();
        if (caiTu.GetComponent<Collider2D>() == null)
        {
            caiTu.AddComponent<BoxCollider2D>().size = new Vector2(2.2f, 2.8f);
        }

        Transform oldCabPanel = canvasTransform.Find("CabinetZoom_Panel");
        if (oldCabPanel != null)
        {
            DestroySafe(oldCabPanel.gameObject);
        }
        if (ozv.zoomPanel != null)
        {
            DestroySafe(ozv.zoomPanel);
        }

        GameObject panel = CreateFullScreenPanel(canvasTransform, "CabinetZoom_Panel", new Color(0.05f, 0.06f, 0.07f, 0.95f));
        AudioSource aud = panel.AddComponent<AudioSource>();

        CreateText(panel.transform, "Title", new Vector2(0, 260), new Vector2(650, 50),
            "TỦ THUỐC Y TẾ", 28, FontStyles.Bold, new Color(0.95f, 0.85f, 0.65f, 1f));

        GameObject cabinet = CreateRect(panel.transform, "Cabinet_Box", Vector2.zero, new Vector2(580, 440));
        cabinet.AddComponent<Image>().color = new Color(0.14f, 0.16f, 0.17f, 0.45f);

        Sprite spCabOpen = LoadRuntimeSprite("Assets/Sprites/man_4/cai_tu_mo.png");
        Sprite spKeyhole = LoadRuntimeSprite("Assets/Sprites/man_4/keyhole_lock.png");

        CabinetCodeLock codeLock = cabinet.AddComponent<CabinetCodeLock>();
        codeLock.audioSource = aud;
        codeLock.requireKeyFirst = true;
        codeLock.roomCabinetRenderer = caiTu.GetComponent<SpriteRenderer>();
        codeLock.roomOpenedCabinetSprite = spCabOpen;

        // Lớp 1: Hiển thị ổ khóa đồng keyhole_lock nổi rõ để bấm chìa khóa vào
        GameObject keyholePanel = CreateRect(cabinet.transform, "Keyhole_Layer", Vector2.zero, new Vector2(520, 380));
        keyholePanel.AddComponent<Image>().color = new Color(0.13f, 0.15f, 0.17f, 0.95f);
        GameObject lockBtnObj = CreateRect(keyholePanel.transform, "Btn_Keyhole", new Vector2(0, 22), new Vector2(165, 205));
        Image imgLock = lockBtnObj.AddComponent<Image>();
        imgLock.sprite = spKeyhole;
        imgLock.preserveAspect = true;
        lockBtnObj.AddComponent<Button>();
        CreateText(keyholePanel.transform, "KeyHint", new Vector2(0, -125), new Vector2(460, 55),
            "Chọn CHÌA KHÓA NHỎ ở túi đồ bên phải rồi bấm vào ổ khóa", 19, FontStyles.Italic, new Color(0.95f, 0.85f, 0.55f, 1f));
        codeLock.keyholeLockVisual = keyholePanel;
        codeLock.keyholeButton = lockBtnObj.GetComponent<Button>();

        // Lớp 2: Nhập mật mã 4 số (1912)
        GameObject codePanel = CreateRect(cabinet.transform, "CodeLock_Layer", Vector2.zero, new Vector2(520, 380));
        codePanel.AddComponent<Image>().color = new Color(0.13f, 0.15f, 0.17f, 0.95f);
        codeLock.closedCabinetVisual = codePanel;
        for (int i = 0; i < 4; i++)
        {
            float xPos = -150 + i * 100;
            GameObject digitBg = CreateRect(codePanel.transform, $"DigitBg_{i}", new Vector2(xPos, 20), new Vector2(80, 95));
            digitBg.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 1f);
            codeLock.digitBoxButtons[i] = digitBg.AddComponent<Button>();

            GameObject btnUp = CreateRect(digitBg.transform, "BtnUp", new Vector2(0, 68), new Vector2(70, 36));
            btnUp.AddComponent<Image>().color = new Color(0.32f, 0.36f, 0.42f, 1f);
            codeLock.upButtons[i] = btnUp.AddComponent<Button>();
            CreateText(btnUp.transform, "Txt", Vector2.zero, new Vector2(70, 36), "+", 26, FontStyles.Bold, Color.white);

            GameObject btnDown = CreateRect(digitBg.transform, "BtnDown", new Vector2(0, -68), new Vector2(70, 36));
            btnDown.AddComponent<Image>().color = new Color(0.32f, 0.36f, 0.42f, 1f);
            codeLock.downButtons[i] = btnDown.AddComponent<Button>();
            CreateText(btnDown.transform, "Txt", Vector2.zero, new Vector2(70, 36), "-", 26, FontStyles.Bold, Color.white);

            codeLock.digitTexts[i] = CreateText(digitBg.transform, "DigitText", Vector2.zero, new Vector2(80, 80),
                "0", 52, FontStyles.Bold, new Color(0.3f, 1f, 0.5f, 1f));
        }
        CreateText(codePanel.transform, "Hint", new Vector2(0, -135), new Vector2(490, 46),
            "\"Mật khẩu là mật mã 4 chữ số, hình như mang máng là năm sinh con gái mình...\"", 17, FontStyles.Italic, new Color(0.92f, 0.85f, 0.65f, 0.95f));

        // Khi mở tủ: Hiển thị chiếc Tủ thuốc đã mở toang cánh cửa (cai_tu_mo.png) cùng các vật phẩm trên kệ!
        GameObject openedContent = CreateRect(cabinet.transform, "Opened_Content", Vector2.zero, new Vector2(560, 440));
        Image imgOpenedBg = openedContent.AddComponent<Image>();
        imgOpenedBg.sprite = spCabOpen;
        imgOpenedBg.preserveAspect = true;
        codeLock.openedCabinetVisual = openedContent;

        Sprite spEmptySyr = LoadRuntimeSprite("Assets/Sprites/man_4/ong_tiem_rong_dep.png")
                            ?? LoadRuntimeSprite("Assets/Sprites/man_4/syringe_empty.png");
        GameObject alcObj = CreatePickableUIItem(openedContent.transform, "Alcohol", new Vector2(85, 95), new Vector2(85, 120),
            LoadRuntimeSprite("Assets/Sprites/man_4/alcohol_bottle.png"), new Color(0.3f, 0.7f, 0.9f, 1f), "con_y_te", "Cồn y tế");
        GameObject syrObj = CreatePickableUIItem(openedContent.transform, "Syringe", new Vector2(-15, -135), new Vector2(105, 105),
            spEmptySyr, new Color(0.9f, 0.6f, 0.3f, 1f), "ong_tiem", "Ống tiêm rỗng");
        GameObject scisObj = CreatePickableUIItem(openedContent.transform, "Scissors", new Vector2(130, -135), new Vector2(100, 105),
            LoadRuntimeSprite("Assets/Sprites/man_4/cai_keo_y_te.png"), Color.gray, "cai_keo", "Cái kéo");

        Sprite spNotePaper = LoadRuntimeSprite("Assets/Sprites/man_4/giay_ghi_chu_bac_si.png");
        Sprite spBackTri = LoadRuntimeSprite("Assets/Sprites/man_4/nut_lui_tam_giac.png");

        GameObject noteObj = CreateRect(openedContent.transform, "DoctorNote", new Vector2(15f, -25f), new Vector2(140f, 95f));
        Image imgNote = noteObj.AddComponent<Image>();
        imgNote.color = new Color(1f, 1f, 1f, 0.02f); // Vùng bấm khớp lên mảnh giấy ghi chú vẽ sẵn ở ngăn giữa tủ mở!
        noteObj.AddComponent<Button>().onClick.AddListener(() =>
        {
            PaperNotePopupUI.ShowNote(
                "GHI CHÚ BÁC SĨ TRỰC",
                "Bệnh nhân nhiễm X-1912.\n\nKhông có thuốc giải.\n\nChỉ có thể giảm đau.",
                spNotePaper,
                spBackTri);
        });
        CreateText(noteObj.transform, "Label", new Vector2(0, -52), new Vector2(130, 24), "Ghi chú", 15, FontStyles.Normal, new Color(1f, 0.95f, 0.75f, 1f));

        codeLock.medicalAlcoholItem = alcObj;
        codeLock.emptySyringeItem = syrObj;
        codeLock.scissorsItem = scisObj;
        codeLock.doctorNoteItem = noteObj;
        openedContent.SetActive(false);

        CreatePanelCloseButtons(panel);
        panel.SetActive(false);
        ozv.zoomPanel = panel;
    }

    // =========================================================================
    // 3. ROOM LEFT: BUỒNG TỐI RỬA PHIM TRỰC TIẾP TRÊN BÀN (KHÔNG DÙNG PANEL)
    // =========================================================================
    private static void SetupLeftRoomWorld(bool resetExisting)
    {
        RoomManager rm = Object.FindFirstObjectByType<RoomManager>();
        GameObject roomLeft = rm != null && rm.roomLeft != null ? rm.roomLeft : FindRootInActiveScene("room_left", false);
        if (roomLeft == null) return;

        // Luôn nạp DevelopedPhotoSprite kể cả khi room_left đã được dựng sẵn từ Edit Mode
        Sprite spFinal = LoadRuntimeSprite("Assets/Sprites/man_4/giay_anh_hoan_thien.png");
        Man4GameState.DevelopedPhotoSprite = spFinal;

        if (resetExisting) ClearChildrenSafe(roomLeft.transform);
        if (roomLeft.transform.Find("May_Phim_Anh") != null) return;

        // 1. Nền Buồng Tối mặt bàn trống sạch (buong_toi_bg.png), căn giữa (0,0), chuẩn 28.6f x 16.0f đúng tỷ lệ 16:9 như Man_1 1
        GameObject bgObj = new GameObject("buong_toi_bg");
        bgObj.transform.SetParent(roomLeft.transform, false);
        bgObj.transform.localPosition = Vector3.zero;
        bgObj.transform.localScale = new Vector3(2.08f, 2.08f, 1f);
        SpriteRenderer srBg = bgObj.AddComponent<SpriteRenderer>();
        srBg.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/buong_toi_bg.png");
        srBg.sortingOrder = 0;

        // 2. Cửa sắt gỉ đồng bộ màu đỏ tối của Buồng Tối (đặt gọn bên phải đầu bàn, có tiếng mở cửa mp3)
        GameObject darkDoor = new GameObject("Cua_Ra_Buong_Toi");
        darkDoor.transform.SetParent(roomLeft.transform, false);
        darkDoor.transform.localPosition = new Vector3(8.87f, -2.35f, 0f);
        darkDoor.transform.localScale = new Vector3(1.10f, 1.95f, 1f);
        SpriteRenderer srDarkDoor = darkDoor.AddComponent<SpriteRenderer>();
        srDarkDoor.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/cua_ra_buong_toi.png");
        srDarkDoor.sortingOrder = 1;
        darkDoor.AddComponent<BoxCollider2D>().size = new Vector2(1.98f, 3.87f);
        darkDoor.AddComponent<ItemHoverGlow>();
        DoorTransition dtDoor = darkDoor.AddComponent<DoorTransition>();
        dtDoor.targetDirection = DoorTransition.Direction.Right;
        dtDoor.directTargetRoomIndex = 1; // Quay lại thẳng Nhà Elias
        dtDoor.doorOpenSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_mo_cua.mp3");

        // Load sẵn các sprite giấy ảnh & kẹp & âm thanh nước
        Sprite spBlank = LoadRuntimeSprite("Assets/Sprites/man_4/giay_anh_trang.png");
        Sprite spMo1 = LoadRuntimeSprite("Assets/Sprites/man_4/giay_anh_mo_buoc1.png");
        Sprite spBurn = LoadRuntimeSprite("Assets/Sprites/man_4/giay_anh_chay_den.png");
        Sprite spFaint2 = LoadRuntimeSprite("Assets/Sprites/man_4/giay_anh_hien_nhe_buoc2.png");
        Sprite spTongsHang = LoadRuntimeSprite("Assets/Sprites/man_4/kep_gap_phim_treo.png");
        AudioClip waterSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_nuoc.wav");

        // 3. Đặt 3 Khay hóa chất (A, B, C) trực tiếp lên mặt bàn Buồng Tối
        string[] traySprites = {
            "Assets/Sprites/man_4/khay_dung_dich_a.png",
            "Assets/Sprites/man_4/khay_nuoc_b.png",
            "Assets/Sprites/man_4/khay_dung_dich_c.png"
        };
        string[] trayObjNames = { "Khay_Dung_Dich_A", "Khay_Nuoc_B", "Khay_Dung_Dich_C" };
        float[] trayPosX = { -5.02f, -2.23f, 0.57f };
        float[] trayScales = { 1.35f, 1.50f, 1.48f };

        for (int i = 0; i < 3; i++)
        {
            GameObject trayGo = new GameObject(trayObjNames[i]);
            trayGo.transform.SetParent(roomLeft.transform, false);
            trayGo.transform.localPosition = new Vector3(trayPosX[i], -2.18f, 0f);
            trayGo.transform.localScale = new Vector3(trayScales[i], trayScales[i], 1f);

            SpriteRenderer srTray = trayGo.AddComponent<SpriteRenderer>();
            srTray.sprite = LoadRuntimeSprite(traySprites[i]);
            srTray.sortingOrder = 3;

            BoxCollider2D colTray = trayGo.AddComponent<BoxCollider2D>();
            colTray.size = new Vector2(2.15f, 1.25f);
            trayGo.AddComponent<ItemHoverGlow>();

            // Tờ giấy chìm mờ trong lòng khay khi đang ngâm
            GameObject subPaper = new GameObject("Submerged_Paper");
            subPaper.transform.SetParent(trayGo.transform, false);
            subPaper.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            subPaper.transform.localRotation = Quaternion.Euler(62f, 0f, 8f);
            subPaper.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
            SpriteRenderer srSub = subPaper.AddComponent<SpriteRenderer>();
            srSub.sprite = spBlank;
            srSub.color = new Color(0.95f, 0.7f, 0.7f, 0.72f);
            srSub.sortingOrder = 4;
            subPaper.SetActive(false);

            // Kẹp gắp nhúng xuống khay khi vớt
            GameObject dipTongs = new GameObject("Tongs_Dip_Effect");
            dipTongs.transform.SetParent(trayGo.transform, false);
            dipTongs.transform.localPosition = new Vector3(0.3f, 0.9f, 0f);
            dipTongs.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
            dipTongs.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
            SpriteRenderer srDip = dipTongs.AddComponent<SpriteRenderer>();
            srDip.sprite = spTongsHang;
            srDip.sortingOrder = 6;
            dipTongs.SetActive(false);

            // Đồng hồ giây lơ lửng ngay trên khay
            GameObject timerGo = new GameObject("Tray_Timer_Text");
            timerGo.transform.SetParent(trayGo.transform, false);
            timerGo.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            TextMeshPro tmpTimer = timerGo.AddComponent<TextMeshPro>();
            tmpTimer.fontSize = 3.2f;
            tmpTimer.fontStyle = FontStyles.Bold;
            tmpTimer.alignment = TextAlignmentOptions.Center;
            tmpTimer.sortingOrder = 10;
            RectTransform rtTimer = timerGo.GetComponent<RectTransform>();
            rtTimer.sizeDelta = new Vector2(4.5f, 1.0f);
            timerGo.SetActive(false);

            DarkroomChemicalTray trayComp = trayGo.AddComponent<DarkroomChemicalTray>();
            trayComp.trayIndex = i;
            trayComp.submergedPaperRenderer = srSub;
            trayComp.tongsDipVisual = srDip;
            trayComp.worldTimerText = tmpTimer;
            trayComp.spriteBlank = spBlank;
            trayComp.spriteMoBuoc1 = spMo1;
            trayComp.spriteChayDen = spBurn;
            trayComp.spriteHienNhe2 = spFaint2;
            trayComp.spriteHoanThien = spFinal;
            trayComp.audioSource = trayGo.AddComponent<AudioSource>();
            trayComp.waterSplashSfx = waterSfx;
        }

        // 4. Kẹp gắp phim treo trên tường (kep_gap_phim_treo.png) -> Click để nhặt vào túi đồ!
        GameObject hangingTongs = new GameObject("Kep_Gap_Phim_Treo");
        hangingTongs.transform.SetParent(roomLeft.transform, false);
        hangingTongs.transform.localPosition = new Vector3(2.32f, 0.9f, 0f);
        hangingTongs.transform.localScale = new Vector3(1.52f, 1.62f, 1f);
        SpriteRenderer srHang = hangingTongs.AddComponent<SpriteRenderer>();
        srHang.sprite = spTongsHang;
        srHang.sortingOrder = 2;
        hangingTongs.AddComponent<BoxCollider2D>().size = new Vector2(0.85f, 1.65f);
        hangingTongs.AddComponent<ItemHoverGlow>();
        PickableItem pickTongs = hangingTongs.AddComponent<PickableItem>();
        pickTongs.itemID = "kep_gap_phim";
        pickTongs.itemIcon = spTongsHang;

        // 5. Tờ Giấy ảnh trắng sẽ trượt rơi ra mặt bàn từ Máy phim ảnh
        GameObject droppedPaper = new GameObject("Giay_Anh_Trang_Roi_Ra");
        droppedPaper.transform.SetParent(roomLeft.transform, false);
        droppedPaper.transform.localPosition = new Vector3(2.93f, -2.52f, 0f);
        droppedPaper.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
        SpriteRenderer srDropPaper = droppedPaper.AddComponent<SpriteRenderer>();
        srDropPaper.sprite = spBlank;
        srDropPaper.sortingOrder = 5;
        droppedPaper.AddComponent<BoxCollider2D>().size = new Vector2(2.6f, 3.3f);
        droppedPaper.AddComponent<ItemHoverGlow>();
        PickableItem pickPaper = droppedPaper.AddComponent<PickableItem>();
        pickPaper.itemID = "giay_anh_trang";
        pickPaper.itemIcon = spBlank;
        droppedPaper.SetActive(false);

        // 6. Máy phim ảnh đặt bên phải mặt bàn (may_phim_anh.png)
        GameObject enlargerObj = new GameObject("May_Phim_Anh");
        enlargerObj.transform.SetParent(roomLeft.transform, false);
        enlargerObj.transform.localPosition = new Vector3(4.54f, -0.15f, 0f);
        enlargerObj.transform.localScale = new Vector3(1.50f, 1.62f, 1f);
        SpriteRenderer srEnl = enlargerObj.AddComponent<SpriteRenderer>();
        srEnl.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/may_phim_anh.png");
        srEnl.sortingOrder = 3;
        enlargerObj.AddComponent<BoxCollider2D>().size = new Vector2(1.85f, 3.0f);
        enlargerObj.AddComponent<ItemHoverGlow>();

        // Bánh xoay cuộn phim trên đầu máy (hiện & quay tròn khi lắp cuộn phim)
        GameObject wheelGo = new GameObject("Banh_Xoay_Phim");
        wheelGo.transform.SetParent(enlargerObj.transform, false);
        wheelGo.transform.localPosition = new Vector3(-0.55f, 0.48f, 0f);
        wheelGo.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
        SpriteRenderer srWheel = wheelGo.AddComponent<SpriteRenderer>();
        srWheel.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/banh_xoay_phim.png");
        srWheel.sortingOrder = 4;
        wheelGo.SetActive(false);

        // Luồng sáng đỏ nhấp nháy dưới ống kính khi đang in giấy ảnh
        GameObject redBeamGo = new GameObject("Tia_Roi_Do");
        redBeamGo.transform.SetParent(enlargerObj.transform, false);
        redBeamGo.transform.localPosition = new Vector3(-0.08f, -0.62f, 0f);
        redBeamGo.transform.localScale = new Vector3(0.45f, 0.35f, 1f);
        SpriteRenderer srBeam = redBeamGo.AddComponent<SpriteRenderer>();
        srBeam.sprite = spBlank;
        srBeam.color = new Color(1f, 0.15f, 0.15f, 0.35f);
        srBeam.sortingOrder = 4;
        redBeamGo.SetActive(false);

        DarkroomEnlargerMachine machineComp = enlargerObj.AddComponent<DarkroomEnlargerMachine>();
        machineComp.reelWheelTransform = wheelGo.transform;
        machineComp.redLightBeamRenderer = srBeam;
        machineComp.droppedPaperObject = droppedPaper;
        machineComp.paperStartLocalPos = new Vector3(4.28f, -2.15f, 0f);
        machineComp.paperLandingLocalPos = new Vector3(2.93f, -2.52f, 0f);
        machineComp.audioSource = enlargerObj.AddComponent<AudioSource>();
        machineComp.machineCrankSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_may_phim.wav");
    }

    // =========================================================================
    // 4. FOCUS KÍNH HIỂN VI (2 LỖ NÚM XOAY -> SOI VIRUS -> BÁO CÁO GEN) & FOCUS BÀN ĐIỀU CHẾ 3 TRẠM
    // =========================================================================
    private static GameObject CreateMicroscopePanel(Transform canvasTransform)
    {
        GameObject panel = CreateFullScreenPanel(canvasTransform, "MicroscopeZoom_Panel", Color.white);
        Image bgImg = panel.GetComponent<Image>();
        Sprite spEyeBg = LoadRuntimeSprite("Assets/Sprites/man_4/ong_ngam_kinh_hien_vi_bg.png");
        if (spEyeBg != null)
        {
            bgImg.sprite = spEyeBg;
            bgImg.color = Color.white;
        }
        else
        {
            bgImg.color = new Color(0.08f, 0.09f, 0.08f, 1f);
        }

        MicroscopePuzzle puzzle = panel.AddComponent<MicroscopePuzzle>();

        Sprite spBlankSlide = LoadRuntimeSprite("Assets/Sprites/man_4/lam_kinh_trang.png");
        Sprite spBloodSlide = LoadRuntimeSprite("Assets/Sprites/man_4/lam_kinh_co_mau.png");
        Sprite spBloodSyr = LoadRuntimeSprite("Assets/Sprites/man_4/ong_tiem_day_mau.png");
        Sprite spEmptySyr = LoadRuntimeSprite("Assets/Sprites/man_4/ong_tiem_rong_dep.png")
                            ?? LoadRuntimeSprite("Assets/Sprites/man_4/syringe_empty.png");
        Sprite spCoarseKnob = LoadRuntimeSprite("Assets/Sprites/man_4/num_xoay_tho.png");
        Sprite spFineKnob = LoadRuntimeSprite("Assets/Sprites/man_4/num_xoay_tinh.png");
        Sprite spReportPaper = LoadRuntimeSprite("Assets/Sprites/man_4/bao_cao_gen_elias.png");

        puzzle.blankSlideSprite = spBlankSlide;
        puzzle.bloodSlideSprite = spBloodSlide;
        puzzle.emptySyringeSprite = spEmptySyr;
        puzzle.genReportIconSprite = spReportPaper;

        // Màn tối che thấu kính giữa khi chưa lắp đủ 2 núm xoay hai bên
        GameObject darkShutter = CreateRect(panel.transform, "Dark_Lens_Shutter", new Vector2(0f, 10f), new Vector2(675f, 675f));
        Image imgDark = darkShutter.AddComponent<Image>();
        imgDark.color = new Color(0.03f, 0.04f, 0.03f, 0.82f);
        imgDark.raycastTarget = false;
        puzzle.darkLensShutter = darkShutter;

        // Vùng tương tác giữa thấu kính (đặt lam kính trắng, nhỏ máu, mở báo cáo)
        GameObject centerHit = CreateRect(panel.transform, "Center_Lens_Hitbox", new Vector2(0f, 10f), new Vector2(660f, 660f));
        centerHit.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
        Button btnCenter = centerHit.AddComponent<Button>();
        btnCenter.transition = Selectable.Transition.None;
        btnCenter.onClick.AddListener(puzzle.OnCenterLensClicked);

        // Nhóm hiển thị Lam kính trắng -> nhỏ giọt máu thành Lam kính có mẫu máu
        GameObject slideGroup = CreateRect(panel.transform, "Slide_Stage_Group", new Vector2(0f, 10f), new Vector2(440f, 220f));
        GameObject slideDispGo = CreateRect(slideGroup.transform, "Slide_Display", Vector2.zero, new Vector2(410f, 174f));
        Image imgSlide = slideDispGo.AddComponent<Image>();
        imgSlide.sprite = spBlankSlide;
        imgSlide.preserveAspect = true;
        imgSlide.raycastTarget = false;

        GameObject dropGo = CreateRect(slideGroup.transform, "Blood_Droplet_Anim", new Vector2(24f, 55f), new Vector2(20f, 26f));
        Image imgDrop = dropGo.AddComponent<Image>();
        imgDrop.color = new Color(0.75f, 0.08f, 0.10f, 0.96f);
        imgDrop.raycastTarget = false;
        dropGo.SetActive(false);

        GameObject syrDropGo = CreateRect(slideGroup.transform, "Syringe_Dropper_Anim", new Vector2(85f, 108f), new Vector2(165f, 165f));
        Image imgSyrDrop = syrDropGo.AddComponent<Image>();
        imgSyrDrop.sprite = spBloodSyr;
        imgSyrDrop.preserveAspect = true;
        imgSyrDrop.raycastTarget = false;
        syrDropGo.SetActive(false);

        puzzle.slideStageGroup = slideGroup;
        puzzle.slideDisplayImage = imgSlide;
        puzzle.syringeDropperVisual = syrDropGo.GetComponent<RectTransform>();
        puzzle.bloodDropletVisual = dropGo.GetComponent<RectTransform>();

        // Nhóm hiển thị Virus X-1912 (4 gai + mắt/ADN lõi) & Viền xanh báo nét
        GameObject virusGroup = CreateRect(panel.transform, "Virus_Scope_Group", new Vector2(0f, 10f), new Vector2(680f, 680f));
        GameObject virusGo = CreateRect(virusGroup.transform, "Virus_X1912", Vector2.zero, new Vector2(415f, 415f));
        Image imgVirus = virusGo.AddComponent<Image>();
        imgVirus.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/virus_x1912.png");
        imgVirus.preserveAspect = true;
        imgVirus.raycastTarget = false;

        GameObject greenRingGo = CreateRect(virusGroup.transform, "Green_Focus_Ring", Vector2.zero, new Vector2(755f, 755f));
        Image imgGreenRing = greenRingGo.AddComponent<Image>();
        imgGreenRing.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/vien_xanh_lay_net.png");
        imgGreenRing.preserveAspect = true;
        imgGreenRing.raycastTarget = false;
        greenRingGo.SetActive(false);

        puzzle.virusScopeGroup = virusGroup;
        puzzle.virusTransform = virusGo.GetComponent<RectTransform>();
        puzzle.virusImage = imgVirus;
        puzzle.greenFocusRingImage = imgGreenRing;

        // Ổ LỖ BÊN TRÁI: Lắp & xoay NÚM TIÊU CỰ THÔ (bánh răng cưa)
        GameObject leftSocket = CreateRect(panel.transform, "Left_Coarse_Socket", new Vector2(-607f, -11f), new Vector2(248f, 248f));
        leftSocket.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
        MicroscopeFocusDialInteract leftDial = leftSocket.AddComponent<MicroscopeFocusDialInteract>();
        leftDial.puzzle = puzzle;
        leftDial.isCoarseKnob = true;

        GameObject coarseVis = CreateRect(leftSocket.transform, "Coarse_Knob_Visual", Vector2.zero, new Vector2(236f, 236f));
        Image imgCoarseVis = coarseVis.AddComponent<Image>();
        imgCoarseVis.sprite = spCoarseKnob;
        imgCoarseVis.preserveAspect = true;
        imgCoarseVis.raycastTarget = false;
        puzzle.coarseKnobVisual = coarseVis.GetComponent<RectTransform>();

        // Ổ LỖ BÊN PHẢI: Lắp & xoay NÚM TIÊU CỰ TINH (vòng chia độ)
        GameObject rightSocket = CreateRect(panel.transform, "Right_Fine_Socket", new Vector2(607f, -11f), new Vector2(248f, 248f));
        rightSocket.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
        MicroscopeFocusDialInteract rightDial = rightSocket.AddComponent<MicroscopeFocusDialInteract>();
        rightDial.puzzle = puzzle;
        rightDial.isCoarseKnob = false;

        GameObject fineVis = CreateRect(rightSocket.transform, "Fine_Knob_Visual", Vector2.zero, new Vector2(236f, 236f));
        Image imgFineVis = fineVis.AddComponent<Image>();
        imgFineVis.sprite = spFineKnob;
        imgFineVis.preserveAspect = true;
        imgFineVis.raycastTarget = false;
        puzzle.fineKnobVisual = fineVis.GetComponent<RectTransform>();

        // TỜ BÁO CÁO GEN CỦA ELIAS (bao_cao_gen_elias.png) trượt lên để điền "Số gai: 4 gai"
        GameObject reportCard = CreateRect(panel.transform, "GenReport_Card_Group", new Vector2(265f, -15f), new Vector2(490f, 655f));
        Image imgRepCard = reportCard.AddComponent<Image>();
        imgRepCard.sprite = spReportPaper;
        imgRepCard.preserveAspect = true;

        CreateText(reportCard.transform, "Hdr", new Vector2(0f, -38f), new Vector2(410f, 34f),
            "BÁO CÁO PHÂN TÍCH GEN — ELIAS VOSS", 17f, FontStyles.Bold, new Color(0.28f, 0.18f, 0.11f, 0.92f));

        TextMeshProUGUI tmpSpikeVal = CreateText(reportCard.transform, "Spike_Input_Text", new Vector2(0f, -94f), new Vector2(400f, 42f),
            "Số gai:   [ ... ]   gai", 23f, FontStyles.Bold, new Color(0.16f, 0.11f, 0.08f, 0.96f));
        puzzle.spikeInputValueText = tmpSpikeVal;

        GameObject adjRoot = CreateRect(reportCard.transform, "Spike_Adjust_Buttons", new Vector2(0f, -94f), new Vector2(400f, 48f));
        GameObject btnDec = CreateRect(adjRoot.transform, "Btn_Dec", new Vector2(-128f, 0f), new Vector2(44f, 40f));
        btnDec.AddComponent<Image>().color = new Color(0.28f, 0.22f, 0.15f, 0.88f);
        btnDec.AddComponent<Button>().onClick.AddListener(() => puzzle.ChangeEnteredSpikeCount(-1));
        CreateText(btnDec.transform, "T", Vector2.zero, new Vector2(44f, 40f), "-", 26f, FontStyles.Bold, Color.white);

        GameObject btnInc = CreateRect(adjRoot.transform, "Btn_Inc", new Vector2(128f, 0f), new Vector2(44f, 40f));
        btnInc.AddComponent<Image>().color = new Color(0.28f, 0.22f, 0.15f, 0.88f);
        btnInc.AddComponent<Button>().onClick.AddListener(() => puzzle.ChangeEnteredSpikeCount(1));
        CreateText(btnInc.transform, "T", Vector2.zero, new Vector2(44f, 40f), "+", 26f, FontStyles.Bold, Color.white);
        puzzle.spikeAdjustButtonsRoot = adjRoot;

        TextMeshProUGUI tmpConcl = CreateText(reportCard.transform, "Conclusion_Line", new Vector2(0f, -162f), new Vector2(415f, 70f),
            "", 21.5f, FontStyles.Bold | FontStyles.Italic, new Color(0.48f, 0.10f, 0.10f, 0.96f));
        puzzle.conclusionLineText = tmpConcl;

        GameObject btnCollect = CreateRect(reportCard.transform, "Btn_Collect_Report", new Vector2(0f, -242f), new Vector2(270f, 46f));
        btnCollect.AddComponent<Image>().color = new Color(0.22f, 0.16f, 0.11f, 0.94f);
        Button collectBtnComp = btnCollect.AddComponent<Button>();
        CreateText(btnCollect.transform, "Txt", Vector2.zero, new Vector2(260f, 42f),
            "Cất Báo cáo Gen vào túi đồ", 17.5f, FontStyles.Bold, new Color(0.96f, 0.92f, 0.80f, 1f));
        puzzle.collectReportButton = collectBtnComp;
        puzzle.genReportCardGroup = reportCard;
        reportCard.SetActive(false);

        CreateRustyLakeBackTriangle(panel);
        panel.SetActive(false);
        return panel;
    }

    private static void CreateFocusBtn(Transform parent, Vector2 pos, string text, UnityEngine.Events.UnityAction action)
    {
        GameObject go = CreateRect(parent, text, pos, new Vector2(125, 52));
        go.AddComponent<Image>().color = new Color(0.25f, 0.3f, 0.36f, 1f);
        go.AddComponent<Button>().onClick.AddListener(action);
        CreateText(go.transform, "Txt", Vector2.zero, new Vector2(120, 48), text, 19, FontStyles.Bold, Color.white);
    }

    private static GameObject CreateVaccineCraftPanel(Transform canvasTransform)
    {
        GameObject panel = CreateFullScreenPanel(canvasTransform, "VaccineCraftZoom_Panel", Color.white);
        Image bgImg = panel.GetComponent<Image>();
        Sprite spBenchBg = LoadRuntimeSprite("Assets/Sprites/man_4/ban_dieu_che_focus_bg.png");
        if (spBenchBg != null)
        {
            bgImg.sprite = spBenchBg;
            bgImg.color = Color.white;
        }
        else
        {
            bgImg.color = new Color(0.14f, 0.12f, 0.10f, 1f);
        }

        VaccineCraftPuzzle puzzle = panel.AddComponent<VaccineCraftPuzzle>();
        puzzle.audioSource = panel.AddComponent<AudioSource>();
        puzzle.grindSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_gia_hoa.wav");

        Sprite spEmptyMortar = LoadRuntimeSprite("Assets/Sprites/man_4/coi_gia.png");
        Sprite spCrushedMortar = LoadRuntimeSprite("Assets/Sprites/man_4/coi_chay_hoa_do.png");
        Sprite spFlower = LoadRuntimeSprite("Assets/Sprites/man_4/hoa_re_do.png");
        Sprite spPestle = LoadRuntimeSprite("Assets/Sprites/man_4/chay_gia.png");
        Sprite spPowder = LoadRuntimeSprite("Assets/Sprites/man_4/bot_hoa_do.png");
        Sprite spBurnerSetup = LoadRuntimeSprite("Assets/Sprites/man_4/bo_den_con_ong_nghiem.png");
        Sprite spFlame = LoadRuntimeSprite("Assets/Sprites/man_4/ngon_lua_den_con.png");
        Sprite spExtractVial = LoadRuntimeSprite("Assets/Sprites/man_4/dung_dich_chiet_xuat.png");
        Sprite spFunnelSetup = LoadRuntimeSprite("Assets/Sprites/man_4/pheu_loc_ong_tiem.png");
        Sprite spVaccineSyr = LoadRuntimeSprite("Assets/Sprites/man_4/ong_tiem_day_mau.png")
                              ?? LoadRuntimeSprite("Assets/Sprites/man_4/syringe_vaccine.png");

        puzzle.emptyMortarSprite = spEmptyMortar;
        puzzle.crushedMortarSprite = spCrushedMortar;

        // =====================================================================
        // TRẠM 1 (TRÁI): CỐI SỨ & CHÀY GIÃ HOA -> BỘT HOA RƠI XUỐNG MẶT BÀN
        // =====================================================================
        GameObject mortarZone = CreateRect(panel.transform, "Mortar_Station", new Vector2(-520f, -185f), new Vector2(310f, 250f));
        VaccineStationDropZone dzMortar = mortarZone.AddComponent<VaccineStationDropZone>();
        dzMortar.puzzle = puzzle;
        dzMortar.stationType = VaccineStationDropZone.StationType.Mortar;

        Image imgMortar = mortarZone.AddComponent<Image>();
        imgMortar.sprite = spEmptyMortar;
        imgMortar.preserveAspect = true;
        Button btnMortar = mortarZone.AddComponent<Button>();
        btnMortar.transition = Selectable.Transition.None;
        btnMortar.onClick.AddListener(puzzle.OnMortarStationClicked);
        puzzle.mortarImage = imgMortar;

        GameObject flInMortar = CreateRect(mortarZone.transform, "Flower_In_Mortar", new Vector2(0f, 48f), new Vector2(145f, 185f));
        Image imgFIM = flInMortar.AddComponent<Image>();
        imgFIM.sprite = spFlower;
        imgFIM.preserveAspect = true;
        imgFIM.raycastTarget = false;
        puzzle.flowerInMortarObj = flInMortar;

        GameObject pesInMortar = CreateRect(mortarZone.transform, "Pestle_In_Mortar", new Vector2(36f, 68f), new Vector2(145f, 210f));
        Image imgPIM = pesInMortar.AddComponent<Image>();
        imgPIM.sprite = spPestle;
        imgPIM.preserveAspect = true;
        imgPIM.raycastTarget = false;
        puzzle.pestleInMortarRect = pesInMortar.GetComponent<RectTransform>();

        GameObject powderDrop = CreateCleanPickableProp(panel.transform, "Dropped_Flower_Powder", new Vector2(-285f, -295f), new Vector2(175f, 128f),
            spPowder, "bot_hoa_do");
        powderDrop.AddComponent<ItemHoverGlow>();
        puzzle.droppedPowderPickupObj = powderDrop;

        // =====================================================================
        // TRẠM 2 (GIỮA): ĐÈN CỒN & GIÁ ĐUN ỐNG NGHIỆM (BỘT HOA + CỒN Y TẾ)
        // =====================================================================
        GameObject burnerZone = CreateRect(panel.transform, "Burner_Station", new Vector2(20f, -35f), new Vector2(370f, 615f));
        VaccineStationDropZone dzBurner = burnerZone.AddComponent<VaccineStationDropZone>();
        dzBurner.puzzle = puzzle;
        dzBurner.stationType = VaccineStationDropZone.StationType.Burner;

        // Lớp bột đỏ & cột cồn nằm trong lòng ống nghiệm thủy tinh
        GameObject tubePow = CreateRect(burnerZone.transform, "Tube_Powder_Layer", new Vector2(-38f, 20f), new Vector2(36f, 26f));
        Image imgTP = tubePow.AddComponent<Image>();
        imgTP.color = new Color(0.68f, 0.10f, 0.14f, 0.95f);
        imgTP.raycastTarget = false;
        puzzle.tubePowderLayerObj = tubePow;

        GameObject tubeLiq = CreateRect(burnerZone.transform, "Tube_Liquid_Fill", new Vector2(-38f, 52f), new Vector2(38f, 92f));
        Image imgTL = tubeLiq.AddComponent<Image>();
        imgTL.color = new Color(0.72f, 0.12f, 0.18f, 0.88f);
        imgTL.raycastTarget = false;
        puzzle.tubeLiquidFillImage = imgTL;

        // Thân bộ Đèn cồn & Giá sắt kẹp ống nghiệm
        GameObject burnerArt = CreateRect(burnerZone.transform, "Burner_Apparatus_Art", Vector2.zero, new Vector2(370f, 615f));
        Image imgBurner = burnerArt.AddComponent<Image>();
        imgBurner.sprite = spBurnerSetup;
        imgBurner.preserveAspect = true;
        Button btnBurner = burnerArt.AddComponent<Button>();
        btnBurner.transition = Selectable.Transition.None;
        btnBurner.onClick.AddListener(puzzle.OnBurnerStationClicked);

        // Ngọn lửa bập bùng ngay trên đầu bấc đèn cồn
        GameObject flameGo = CreateRect(burnerZone.transform, "Burner_Flame", new Vector2(-38f, -22f), new Vector2(88f, 118f));
        flameGo.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        Image imgFlame = flameGo.AddComponent<Image>();
        imgFlame.sprite = spFlame;
        imgFlame.preserveAspect = true;
        imgFlame.raycastTarget = false;
        puzzle.burnerFlameRect = flameGo.GetComponent<RectTransform>();

        // Cụm Nhiệt kế đứng 3 vùng + Núm vặn bấc Lửa (- / +)
        GameObject boilCtrl = CreateRect(burnerZone.transform, "Boil_Controls_Group", new Vector2(175f, 20f), new Vector2(150f, 310f));
        GameObject thermoBg = CreateRect(boilCtrl.transform, "Thermo_Gauge", new Vector2(0f, 45f), new Vector2(28f, 180f));
        thermoBg.AddComponent<Image>().color = new Color(0.10f, 0.10f, 0.10f, 0.95f);
        CreateRect(thermoBg.transform, "Cold_Zone", new Vector2(0f, -58f), new Vector2(20f, 62f)).AddComponent<Image>().color = new Color(0.25f, 0.55f, 0.85f, 1f);
        CreateRect(thermoBg.transform, "Gold_Zone", new Vector2(0f, 2f), new Vector2(20f, 56f)).AddComponent<Image>().color = new Color(0.92f, 0.80f, 0.22f, 1f);
        CreateRect(thermoBg.transform, "Red_Zone", new Vector2(0f, 60f), new Vector2(20f, 58f)).AddComponent<Image>().color = new Color(0.86f, 0.18f, 0.18f, 1f);

        GameObject hNeedle = CreateRect(thermoBg.transform, "Heat_Needle", Vector2.zero, new Vector2(44f, 8f));
        hNeedle.AddComponent<Image>().color = Color.white;
        puzzle.heatNeedle = hNeedle.GetComponent<RectTransform>();

        GameObject btnHeatDown = CreateRect(boilCtrl.transform, "Btn_Wick_Down", new Vector2(-36f, -72f), new Vector2(64f, 42f));
        btnHeatDown.AddComponent<Image>().color = new Color(0.28f, 0.24f, 0.18f, 0.95f);
        btnHeatDown.AddComponent<Button>().onClick.AddListener(() => puzzle.OnAdjustHeat(-0.14f));
        CreateText(btnHeatDown.transform, "T", Vector2.zero, new Vector2(60f, 38f), "Lửa -", 16f, FontStyles.Bold, Color.white);

        GameObject btnHeatUp = CreateRect(boilCtrl.transform, "Btn_Wick_Up", new Vector2(36f, -72f), new Vector2(64f, 42f));
        btnHeatUp.AddComponent<Image>().color = new Color(0.55f, 0.30f, 0.16f, 0.95f);
        btnHeatUp.AddComponent<Button>().onClick.AddListener(() => puzzle.OnAdjustHeat(0.14f));
        CreateText(btnHeatUp.transform, "T", Vector2.zero, new Vector2(60f, 38f), "Lửa +", 16f, FontStyles.Bold, Color.white);

        puzzle.boilStatusText = CreateText(boilCtrl.transform, "Boil_Status", new Vector2(0f, -122f), new Vector2(210f, 44f),
            "", 16f, FontStyles.Bold, new Color(0.98f, 0.92f, 0.72f, 1f));
        puzzle.boilControlsGroup = boilCtrl;

        // Ống nghiệm Dung dịch chiết xuất đã đun sôi để người chơi nhặt đem rót sang Phễu lọc!
        GameObject extractPickup = CreateCleanPickableProp(burnerZone.transform, "Boiled_Extract_Pickup", new Vector2(-38f, 85f), new Vector2(155f, 185f),
            spExtractVial, "dung_dich_chiet_xuat");
        extractPickup.AddComponent<ItemHoverGlow>();
        puzzle.boiledExtractPickupObj = extractPickup;

        // =====================================================================
        // TRẠM 3 (PHẢI): PHỄU LỌC & ỐNG TIÊM CHIA VẠCH (RÓT 4 LẦN = 4ML)
        // =====================================================================
        GameObject funnelZone = CreateRect(panel.transform, "Funnel_Station", new Vector2(530f, -60f), new Vector2(265f, 545f));
        VaccineStationDropZone dzFunnel = funnelZone.AddComponent<VaccineStationDropZone>();
        dzFunnel.puzzle = puzzle;
        dzFunnel.stationType = VaccineStationDropZone.StationType.Funnel;

        // Cột huyết thanh đỏ dâng lên theo từng ml (1ml -> 4ml) trong lòng ống tiêm dưới phễu
        GameObject filtFillGo = CreateRect(funnelZone.transform, "Syringe_Filtered_Fill", new Vector2(0f, -92f), new Vector2(76f, 215f));
        Image imgFiltFill = filtFillGo.AddComponent<Image>();
        imgFiltFill.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/ong_tiem_cot_mau.png");
        imgFiltFill.type = Image.Type.Filled;
        imgFiltFill.fillMethod = Image.FillMethod.Vertical;
        imgFiltFill.fillOrigin = (int)Image.OriginVertical.Bottom;
        imgFiltFill.fillAmount = 0f;
        imgFiltFill.color = new Color(0.85f, 0.16f, 0.22f, 0.78f);
        imgFiltFill.raycastTarget = false;
        puzzle.syringeFilteredFillImage = imgFiltFill;

        // Thân Phễu thủy tinh + Giấy lọc + Ống tiêm chia vạch
        GameObject funnelArt = CreateRect(funnelZone.transform, "Funnel_Syringe_Art", Vector2.zero, new Vector2(265f, 545f));
        Image imgFunnel = funnelArt.AddComponent<Image>();
        imgFunnel.sprite = spFunnelSetup;
        imgFunnel.preserveAspect = true;
        Button btnFunnel = funnelArt.AddComponent<Button>();
        btnFunnel.transition = Selectable.Transition.None;
        btnFunnel.onClick.AddListener(puzzle.OnFunnelStationClicked);

        GameObject pourAnim = CreateRect(funnelZone.transform, "Pour_Vial_Anim", new Vector2(95f, 275f), new Vector2(145f, 175f));
        Image imgPour = pourAnim.AddComponent<Image>();
        imgPour.sprite = spExtractVial;
        imgPour.preserveAspect = true;
        imgPour.raycastTarget = false;
        puzzle.pourVialAnimRect = pourAnim.GetComponent<RectTransform>();

        GameObject dropFilt = CreateRect(funnelZone.transform, "Filter_Droplet_Anim", new Vector2(0f, 18f), new Vector2(16f, 24f));
        Image imgDF = dropFilt.AddComponent<Image>();
        imgDF.color = new Color(0.78f, 0.08f, 0.12f, 0.96f);
        imgDF.raycastTarget = false;
        puzzle.filterDropletRect = dropFilt.GetComponent<RectTransform>();

        puzzle.mlCounterText = CreateText(funnelZone.transform, "Ml_Counter_Label", new Vector2(0f, -296f), new Vector2(220f, 38f),
            "0 / 4 ml", 22f, FontStyles.Bold, new Color(0.95f, 0.90f, 0.78f, 0.95f));

        // Thành phẩm Ống tiêm Vaccine (4ml) hiện ra khi lọc đủ 4 lần!
        GameObject vacPickup = CreateCleanPickableProp(funnelZone.transform, "Final_Vaccine_Pickup", new Vector2(0f, -75f), new Vector2(195f, 195f),
            spVaccineSyr, "ong_tiem_vaccine");
        vacPickup.AddComponent<ItemHoverGlow>();
        puzzle.finalVaccinePickupObj = vacPickup;

        CreateRustyLakeBackTriangle(panel);
        panel.SetActive(false);
        return panel;
    }

    // =========================================================================
    // 5. ROOM RIGHT: PHÒNG BỆNH NHÂN (RÈM CỬA KÍNH, GIƯỜNG & THI THỂ BẢO HỘ, QUẠT THÔNG GIÓ)
    // =========================================================================
    private static void SetupRightRoomWorld(bool resetExisting)
    {
        RoomManager rm = Object.FindFirstObjectByType<RoomManager>();
        GameObject roomRight = rm != null && rm.roomRight != null ? rm.roomRight : FindRootInActiveScene("room_right", false);
        if (roomRight == null) return;
        if (resetExisting) ClearChildrenSafe(roomRight.transform);
        if (roomRight.transform.Find("Corpse_Doctor") != null) return;

        // 1. Background Phòng bệnh nhân mới (phong_benh_nhan_bg.png) căn giữa (0,0), chuẩn 28.6f x 16.0f đúng tỷ lệ 16:9 như Man_1 1
        GameObject bgObj = new GameObject("phong_benh_nhan_bg");
        bgObj.transform.SetParent(roomRight.transform, false);
        bgObj.transform.localPosition = Vector3.zero;
        bgObj.transform.localScale = new Vector3(2.56f, 2.58f, 1f);
        SpriteRenderer srBg = bgObj.AddComponent<SpriteRenderer>();
        srBg.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/phong_benh_nhan_bg.png")
                      ?? LoadRuntimeSprite("Assets/Sprites/man_4/phong_xac_bac_si_bg.png");
        srBg.sortingOrder = 0;

        // 2. Cửa sắt bên tường trái (dùng ngay cánh cửa vẽ sẵn trên nền phòng bệnh nhân + tiếng mở cửa)
        GameObject leftWardDoor = new GameObject("Door_Back_Center");
        leftWardDoor.transform.SetParent(roomRight.transform, false);
        leftWardDoor.transform.localPosition = new Vector3(-10.01f, -0.62f, 0f);
        SpriteRenderer srWardDoor = leftWardDoor.AddComponent<SpriteRenderer>();
        srWardDoor.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/door_right.png");
        srWardDoor.color = new Color(1f, 1f, 1f, 0.01f); // Giữ nguyên hình cửa sắt vẽ sẵn trên background
        srWardDoor.sortingOrder = 2;
        leftWardDoor.AddComponent<BoxCollider2D>().size = new Vector2(3.0f, 11.0f);
        DoorTransition dtBack = leftWardDoor.AddComponent<DoorTransition>();
        dtBack.targetDirection = DoorTransition.Direction.Left;
        dtBack.directTargetRoomIndex = 1; // Quay lại thẳng Nhà Elias
        dtBack.doorOpenSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_mo_cua.mp3");

        // 2b. Cống thoát nước dưới gầm giường bệnh nhân (cong_thoat_nuoc.png) -> mở Focus chi tiết nắp cống lấy Chìa khóa Phòng Lab!
        Sprite spFloorDrain = LoadRuntimeSprite("Assets/Sprites/man_4/cong_thoat_nuoc.png");
        if (spFloorDrain != null)
        {
            GameObject drainObj = new GameObject("Cong_Thoat_Nuoc");
            drainObj.transform.SetParent(roomRight.transform, false);
            drainObj.transform.localPosition = new Vector3(3.64f, -5.83f, 0f);
            drainObj.transform.localScale = new Vector3(1.88f, 1.65f, 1f);
            SpriteRenderer srDrain = drainObj.AddComponent<SpriteRenderer>();
            srDrain.sprite = spFloorDrain;
            srDrain.color = new Color(0.68f, 0.72f, 0.62f, 0.94f);
            srDrain.sortingOrder = 2;
            drainObj.AddComponent<BoxCollider2D>().size = new Vector2(1.45f, 0.85f);
            drainObj.AddComponent<ItemHoverGlow>();
            drainObj.AddComponent<OpenZoomView>();
        }

        // 3. Rèm cửa treo trên ô cửa kính 3 khoang (rem_cua.png) -> Click đóng / mở mượt mà!
        Sprite spCurtain = LoadRuntimeSprite("Assets/Sprites/man_4/rem_cua.png");
        Sprite spRod = LoadRuntimeSprite("Assets/Sprites/man_4/thanh_treo_rem.png");
        if (spCurtain != null)
        {
            GameObject curtainRoot = new GameObject("Rem_Cua_So");
            curtainRoot.transform.SetParent(roomRight.transform, false);
            curtainRoot.transform.localPosition = new Vector3(-1.22f, 1.92f, 0f);
            curtainRoot.transform.localScale = new Vector3(1.103f, 1.0f, 1f);

            if (spRod != null)
            {
                GameObject rodGo = new GameObject("Thanh_Treo_Rem");
                rodGo.transform.SetParent(curtainRoot.transform, false);
                rodGo.transform.localPosition = new Vector3(0f, 3.16f, 0f);
                rodGo.transform.localScale = new Vector3(1.46f, 1.3f, 1f);
                SpriteRenderer srRod = rodGo.AddComponent<SpriteRenderer>();
                srRod.sprite = spRod;
                srRod.sortingOrder = 2;
            }

            GameObject leftCurtain = new GameObject("Rem_Trai");
            leftCurtain.transform.SetParent(curtainRoot.transform, false);
            SpriteRenderer srLC = leftCurtain.AddComponent<SpriteRenderer>();
            srLC.sprite = spCurtain;
            srLC.sortingOrder = 1;

            GameObject rightCurtain = new GameObject("Rem_Phai");
            rightCurtain.transform.SetParent(curtainRoot.transform, false);
            SpriteRenderer srRC = rightCurtain.AddComponent<SpriteRenderer>();
            srRC.sprite = spCurtain;
            srRC.flipX = true;
            srRC.sortingOrder = 1;

            BoxCollider2D colCurtain = curtainRoot.AddComponent<BoxCollider2D>();
            colCurtain.size = new Vector2(10.6f, 6.3f);

            HospitalCurtainInteractable curtainCtrl = curtainRoot.AddComponent<HospitalCurtainInteractable>();
            curtainCtrl.leftCurtain = leftCurtain.transform;
            curtainCtrl.rightCurtain = rightCurtain.transform;
            curtainCtrl.audioSource = curtainRoot.AddComponent<AudioSource>();
            curtainCtrl.curtainSlideSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_keo_rem.wav");
            curtainCtrl.windLoopSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_gio_vun_vut.wav");
        }

        // 3b. Vật phẩm nhặt rời trên bệ bồn rửa bên phải giường bệnh: NÚM XOAY TIÊU CỰ TINH (num_xoay_tinh)
        Sprite spFinePick = LoadRuntimeSprite("Assets/Sprites/man_4/num_xoay_tinh.png");
        if (spFinePick != null)
        {
            GameObject finePick = new GameObject("Num_Xoay_Tinh_Pickup");
            finePick.transform.SetParent(roomRight.transform, false);
            finePick.transform.localPosition = new Vector3(6.62f, -0.78f, 0f);
            finePick.transform.localScale = new Vector3(0.28f, 0.28f, 1f);
            SpriteRenderer srFP = finePick.AddComponent<SpriteRenderer>();
            srFP.sprite = spFinePick;
            srFP.sortingOrder = 2;
            finePick.AddComponent<BoxCollider2D>().size = new Vector2(3.2f, 3.2f);
            finePick.AddComponent<ItemHoverGlow>();
            PickableItem piFine = finePick.AddComponent<PickableItem>();
            piFine.itemID = "num_xoay_tinh";
            piFine.itemIcon = spFinePick;
        }

        // 4. Thi thể mặc bộ đồ bảo hộ nằm ngang trên chiếc giường y tế (xac_chet_bao_ho.png)
        Sprite spRoomCorpse = LoadRuntimeSprite("Assets/Sprites/man_4/xac_chet_bao_ho.png")
                              ?? LoadRuntimeSprite("Assets/Sprites/man_4/xac_chet_soi_chi_do.png");
        GameObject corpseObj = new GameObject("Corpse_Doctor");
        corpseObj.transform.SetParent(roomRight.transform, false);
        corpseObj.transform.localPosition = new Vector3(3.72f, -2.40f, 0f);
        corpseObj.transform.localRotation = Quaternion.identity;
        corpseObj.transform.localScale = new Vector3(0.94f, 0.92f, 1f);
        SpriteRenderer srCorpse = corpseObj.AddComponent<SpriteRenderer>();
        srCorpse.sprite = spRoomCorpse;
        srCorpse.sortingOrder = 3;
        corpseObj.AddComponent<BoxCollider2D>().size = new Vector2(9.5f, 2.25f);
        corpseObj.AddComponent<ItemHoverGlow>();
        corpseObj.AddComponent<OpenZoomView>();

        // 5. Hệ thống thông gió trên bờ tường góc trên bên phải (bên cạnh rèm cửa & bên trái thanh Túi đồ)
        GameObject ventObj = new GameObject("Ventilation_Object");
        ventObj.transform.SetParent(roomRight.transform, false);
        ventObj.transform.localPosition = new Vector3(8.25f, 5.15f, 0f);
        ventObj.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
        SpriteRenderer srVent = ventObj.AddComponent<SpriteRenderer>();
        srVent.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/ventilation_unit.png");
        srVent.color = new Color(0.75f, 0.78f, 0.72f, 0.92f);
        srVent.sortingOrder = 2;
        ventObj.AddComponent<BoxCollider2D>().size = new Vector2(2.6f, 2.4f);
        ventObj.AddComponent<ItemHoverGlow>();
        ventObj.AddComponent<OpenZoomView>();
    }

    private static GameObject CreateCorpseZoomPanel(Transform canvasTransform)
    {
        // --- Màn hình Focus riêng Giường bệnh & Thi thể chuẩn Rusty Lake ---
        GameObject panel = CreateFullScreenPanel(canvasTransform, "CorpseZoom_Panel", new Color(0.05f, 0.05f, 0.05f, 1f));
        CorpseZipperPuzzle puzzle = panel.AddComponent<CorpseZipperPuzzle>();
        puzzle.audioSource = panel.AddComponent<AudioSource>();
        puzzle.cutThreadSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_cat_chi.wav");
        puzzle.bloodSlideSprite = LoadRuntimeSprite("Assets/Sprites/man_4/blood_slide.png");
        Sprite spFlowerClean = LoadRuntimeSprite("Assets/Sprites/man_4/hoa_re_do.png");
        puzzle.redFlowerSprite = spFlowerClean;

        // LỚP 1: Cận cảnh chiếc Giường y tế (chi_tiet_cai_giuong.png) + Thi thể mắc sợi chỉ đỏ (xac_chet_soi_chi_do.png)
        GameObject bedFocusLayer = new GameObject("Bed_Focus_Layer");
        bedFocusLayer.transform.SetParent(panel.transform, false);
        RectTransform rtBedFocus = bedFocusLayer.AddComponent<RectTransform>();
        rtBedFocus.anchorMin = Vector2.zero;
        rtBedFocus.anchorMax = Vector2.one;
        rtBedFocus.offsetMin = Vector2.zero;
        rtBedFocus.offsetMax = Vector2.zero;
        Image imgBedFocus = bedFocusLayer.AddComponent<Image>();
        imgBedFocus.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/chi_tiet_cai_giuong.png");
        imgBedFocus.color = Color.white;

        GameObject corpseWithThread = CreateRect(bedFocusLayer.transform, "Corpse_With_RedThread", new Vector2(8f, 155f), new Vector2(1130f, 262f));
        Image imgCorpseThread = corpseWithThread.AddComponent<Image>();
        imgCorpseThread.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/xac_chet_soi_chi_do.png");
        imgCorpseThread.preserveAspect = true;
        Button btnCorpseThread = corpseWithThread.AddComponent<Button>();
        btnCorpseThread.transition = Selectable.Transition.None;
        btnCorpseThread.onClick.AddListener(puzzle.OnCorpsePocketClicked);

        // Vệt chém đỏ-trắng lóe lên ngay trên cụm sợi chỉ đỏ khi cắt bằng mảnh kính
        GameObject slashGo = CreateRect(bedFocusLayer.transform, "Slash_Effect", new Vector2(-150f, 185f), new Vector2(280f, 12f));
        slashGo.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, -26f);
        Image imgSlash = slashGo.AddComponent<Image>();
        imgSlash.color = new Color(1f, 0.2f, 0.2f, 0.95f);
        imgSlash.raycastTarget = false;
        slashGo.SetActive(false);

        puzzle.closedPocketVisual = bedFocusLayer;
        puzzle.corpseOnBedRect = corpseWithThread.GetComponent<RectTransform>();
        puzzle.slashEffectVisual = slashGo;

        // LỚP 2: Cận cảnh Áo bảo hộ kéo mở 2 mé áo -> Mặc định hiện ÁO LÓT KÍN (chưa lộ Hoa Rễ Đỏ!)
        Sprite spIntactShirt = LoadRuntimeSprite("Assets/Sprites/man_4/xac_chet_ao_lot_kin.png");
        Sprite spCutOpenChest = LoadRuntimeSprite("Assets/Sprites/man_4/xac_chet_coi_ao_bao_ho.png");
        Sprite spFilledBloodSyr = LoadRuntimeSprite("Assets/Sprites/man_4/ong_tiem_day_mau.png");
        puzzle.intactUndershirtSprite = spIntactShirt ?? spCutOpenChest;
        puzzle.cutOpenChestSprite = spCutOpenChest;
        puzzle.filledBloodSyringeSprite = spFilledBloodSyr;

        GameObject openedCoatLayer = new GameObject("Opened_Coat_Layer");
        openedCoatLayer.transform.SetParent(panel.transform, false);
        RectTransform rtOpenCoat = openedCoatLayer.AddComponent<RectTransform>();
        rtOpenCoat.anchorMin = Vector2.zero;
        rtOpenCoat.anchorMax = Vector2.one;
        rtOpenCoat.offsetMin = Vector2.zero;
        rtOpenCoat.offsetMax = Vector2.zero;
        Image imgOpenedCoat = openedCoatLayer.AddComponent<Image>();
        imgOpenedCoat.sprite = puzzle.intactUndershirtSprite;
        imgOpenedCoat.color = Color.white;
        Button btnOpenCoat = openedCoatLayer.AddComponent<Button>();
        btnOpenCoat.transition = Selectable.Transition.None;
        btnOpenCoat.onClick.AddListener(puzzle.OnCorpsePocketClicked);
        puzzle.openedPocketVisual = openedCoatLayer;
        puzzle.openedCoatBackgroundImage = imgOpenedCoat;

        // Vùng giữa NGỰC thi thể (sau khi dùng kéo cắt áo lót lộ da): nơi kéo thả hoặc bấm Ống tiêm rỗng vào để rút mẫu máu!
        GameObject neckStainGo = CreateRect(openedCoatLayer.transform, "Neck_Blood_Stain", new Vector2(8f, -15f), new Vector2(210f, 140f));
        Image imgNeckStain = neckStainGo.AddComponent<Image>();
        imgNeckStain.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/vet_mau_loang_co.png");
        imgNeckStain.preserveAspect = true;
        imgNeckStain.raycastTarget = false;
        neckStainGo.SetActive(false);
        puzzle.neckBloodStainImage = imgNeckStain;

        GameObject neckTargetGo = CreateRect(openedCoatLayer.transform, "Neck_Blood_Target", new Vector2(8f, -10f), new Vector2(260f, 280f));
        Image imgNeckHit = neckTargetGo.AddComponent<Image>();
        imgNeckHit.color = new Color(1f, 1f, 1f, 0.01f);
        CorpseNeckDropTarget neckDrop = neckTargetGo.AddComponent<CorpseNeckDropTarget>();
        neckDrop.parentPuzzle = puzzle;
        Button btnNeck = neckTargetGo.AddComponent<Button>();
        btnNeck.transition = Selectable.Transition.None;
        btnNeck.onClick.AddListener(neckDrop.OnNeckClicked);

        // Túi áo bên TRÁI: Cuộn phim + Tấm Lam kính trắng chưa có mẫu (cắm vào trong nắp túi áo trái)
        Sprite spFilmPocket = LoadRuntimeSprite("Assets/Sprites/man_4/cuon_phim_pocket.png")
                              ?? LoadRuntimeSprite("Assets/Sprites/man_4/film_reel.png");
        GameObject filmObj = CreateCleanPickableProp(openedCoatLayer.transform, "FilmReel_Item", new Vector2(-246f, -10f), new Vector2(142f, 142f),
            spFilmPocket, "cuon_phim");
        filmObj.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, 14f);
        filmObj.AddComponent<ItemHoverGlow>();
        puzzle.filmReelItem = filmObj;
        filmObj.SetActive(false);

        Sprite spBlankSlideCorpse = LoadRuntimeSprite("Assets/Sprites/man_4/lam_kinh_trang.png");
        GameObject blankSlideObj = CreateCleanPickableProp(openedCoatLayer.transform, "BlankSlide_Item", new Vector2(-192f, 16f), new Vector2(138f, 84f),
            spBlankSlideCorpse, "lam_kinh_trang");
        blankSlideObj.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, 68f);
        blankSlideObj.AddComponent<ItemHoverGlow>();
        puzzle.blankSlideItem = blankSlideObj;
        blankSlideObj.SetActive(false);

        Sprite spLeftMask = LoadRuntimeSprite("Assets/Sprites/man_4/nap_tui_ao_trai.png");
        if (spLeftMask != null)
        {
            GameObject lMaskGo = CreateRect(openedCoatLayer.transform, "Left_Pocket_Mask", new Vector2(-230.85f, -224.1f), new Vector2(171f, 415.8f));
            Image imgLM = lMaskGo.AddComponent<Image>();
            imgLM.sprite = spLeftMask;
            imgLM.raycastTarget = false;
        }

        // Túi áo bên PHẢI: Giấy ghi chú nghiên cứu (cắm một nửa vào trong nắp túi áo phải)
        Sprite spNotePaperRight = LoadRuntimeSprite("Assets/Sprites/man_4/giay_ghi_chu_bac_si.png");
        Sprite spBackTriRight = LoadRuntimeSprite("Assets/Sprites/man_4/nut_lui_tam_giac.png");
        Sprite spDocPocket = LoadRuntimeSprite("Assets/Sprites/man_4/ghi_chu_pocket.png")
                             ?? LoadRuntimeSprite("Assets/Sprites/man_4/doctor_note.png");

        Sprite spGenReportIcon = LoadRuntimeSprite("Assets/Sprites/man_4/bao_cao_gen_elias.png");
        GameObject docObj = CreateRect(openedCoatLayer.transform, "ViralResearch_Note", new Vector2(230f, -10f), new Vector2(145f, 168f));
        docObj.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, -10f);
        Image imgDoc = docObj.AddComponent<Image>();
        imgDoc.sprite = spDocPocket;
        imgDoc.preserveAspect = true;
        docObj.AddComponent<Button>().onClick.AddListener(() =>
        {
            PaperNotePopupUI.ShowNote(
                "HỒ SƠ NGHIÊN CỨU",
                "Virus X-1912.\nGen gốc: Hoa Rễ Đỏ.\nThuốc giải: chiết xuất rễ + cồn y tế.\nLiều chuẩn: ... ml (dựa trên số gai soi được từ mẫu máu thi thể).",
                spNotePaperRight,
                spBackTriRight);

            if (!Man4GameState.HasCollectedResearchReport)
            {
                Man4GameState.HasCollectedResearchReport = true;
                if (InventoryManager.Instance != null && !InventoryManager.Instance.HasItem("bao_cao_gen"))
                {
                    InventoryManager.Instance.AddItem(spGenReportIcon, "bao_cao_gen");
                }
                Man4DialogueUI.EnsureInstance()?.ShowImmediate(
                    "Đã ghi lại nội dung Hồ sơ nghiên cứu vào Báo cáo Gen trong túi đồ! Cần soi mẫu máu trên Kính hiển vi để tìm số gai điền vào liều ml còn thiếu.", 0f);
            }
        });
        puzzle.viralResearchNote = docObj;
        docObj.AddComponent<ItemHoverGlow>();
        docObj.SetActive(false);

        Sprite spRightMask = LoadRuntimeSprite("Assets/Sprites/man_4/nap_tui_ao_phai.png");
        if (spRightMask != null)
        {
            GameObject rMaskGo = CreateRect(openedCoatLayer.transform, "Right_Pocket_Mask", new Vector2(230.85f, -224.1f), new Vector2(171f, 415.8f));
            Image imgRM = rMaskGo.AddComponent<Image>();
            imgRM.sprite = spRightMask;
            imgRM.raycastTarget = false;
        }

        // Ở GIỮA NGỰC: Cây Hoa Rễ Đỏ (CHỈ hiện ra sau khi tráng rõ ảnh và dùng Cái kéo cắt áo lót!)
        GameObject flowerObj = CreateRect(openedCoatLayer.transform, "RedFlower_Sprout", new Vector2(8f, -35f), new Vector2(330f, 485f));
        Image imgFlower = flowerObj.AddComponent<Image>();
        imgFlower.sprite = spFlowerClean;
        imgFlower.preserveAspect = true;
        Button btnFl = flowerObj.AddComponent<Button>();
        btnFl.transition = Selectable.Transition.None;
        btnFl.onClick.AddListener(puzzle.OnRedFlowerClicked);
        puzzle.redFlowerSproutVisual = flowerObj;
        flowerObj.SetActive(false);

        // Chiếc kéo cắt dọc lớp áo lót ngực khi người chơi dùng Cái kéo
        GameObject scisAnimGo = CreateRect(openedCoatLayer.transform, "Scissors_Cut_Anim", new Vector2(12f, -120f), new Vector2(180f, 195f));
        Image imgScisAnim = scisAnimGo.AddComponent<Image>();
        imgScisAnim.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/cai_keo_y_te.png");
        imgScisAnim.preserveAspect = true;
        imgScisAnim.raycastTarget = false;
        scisAnimGo.SetActive(false);
        puzzle.scissorsAnimRect = scisAnimGo.GetComponent<RectTransform>();

        // Cụm Ống tiêm thẳng đứng từ trên lao xuống chọc vào CỔ & rút cột máu dâng dần lên!
        GameObject syrAnimRoot = CreateRect(openedCoatLayer.transform, "Neck_Syringe_Anim_Root", new Vector2(8f, 650f), new Vector2(140f, 380f));

        GameObject plungerGo = CreateRect(syrAnimRoot.transform, "Plunger", Vector2.zero, new Vector2(140f, 380f));
        Image imgPlunger = plungerGo.AddComponent<Image>();
        imgPlunger.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/ong_tiem_pittong.png");
        imgPlunger.raycastTarget = false;

        GameObject bloodFillGo = CreateRect(syrAnimRoot.transform, "Blood_Column_Fill", new Vector2(0f, -3f), new Vector2(46f, 154f));
        Image imgBloodFill = bloodFillGo.AddComponent<Image>();
        imgBloodFill.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/ong_tiem_cot_mau.png");
        imgBloodFill.type = Image.Type.Filled;
        imgBloodFill.fillMethod = Image.FillMethod.Vertical;
        imgBloodFill.fillOrigin = (int)Image.OriginVertical.Bottom;
        imgBloodFill.fillAmount = 0f;
        imgBloodFill.raycastTarget = false;

        GameObject barrelGo = CreateRect(syrAnimRoot.transform, "Glass_Barrel", Vector2.zero, new Vector2(140f, 380f));
        Image imgBarrel = barrelGo.AddComponent<Image>();
        imgBarrel.sprite = LoadRuntimeSprite("Assets/Sprites/man_4/ong_tiem_than_trong.png");
        imgBarrel.raycastTarget = false;

        syrAnimRoot.SetActive(false);
        puzzle.neckSyringeRoot = syrAnimRoot.GetComponent<RectTransform>();
        puzzle.neckSyringePlunger = plungerGo.GetComponent<RectTransform>();
        puzzle.neckSyringeBloodFill = imgBloodFill;

        // Hai mé áo trượt tách sang trái & phải khi mở khóa kéo
        Sprite spFlapL = LoadRuntimeSprite("Assets/Sprites/man_4/me_ao_trai.png");
        Sprite spFlapR = LoadRuntimeSprite("Assets/Sprites/man_4/me_ao_phai.png");
        if (spFlapL != null && spFlapR != null)
        {
            GameObject flapL = CreateRect(openedCoatLayer.transform, "Left_Coat_Flap", new Vector2(-250f, 0f), new Vector2(752f, 1080f));
            Image imgFL = flapL.AddComponent<Image>();
            imgFL.sprite = spFlapL;
            imgFL.raycastTarget = false;
            flapL.SetActive(false);

            GameObject flapR = CreateRect(openedCoatLayer.transform, "Right_Coat_Flap", new Vector2(250f, 0f), new Vector2(752f, 1080f));
            Image imgFR = flapR.AddComponent<Image>();
            imgFR.sprite = spFlapR;
            imgFR.raycastTarget = false;
            flapR.SetActive(false);

            puzzle.leftCoatFlapRect = flapL.GetComponent<RectTransform>();
            puzzle.rightCoatFlapRect = flapR.GetComponent<RectTransform>();
        }

        openedCoatLayer.SetActive(false);

        // Nút tam giác chỉ xuống (▼) chuẩn Rusty Lake ở đáy màn hình Focus
        CreateRustyLakeBackTriangle(panel);
        panel.SetActive(false);
        return panel;
    }

    private static GameObject CreateWardDrainPanel(Transform canvasTransform)
    {
        GameObject panel = CreateFullScreenPanel(canvasTransform, "DrainZoom_Panel", new Color(0.09f, 0.11f, 0.09f, 0.98f));
        WardDrainPuzzle puzzle = panel.AddComponent<WardDrainPuzzle>();
        puzzle.audioSource = panel.AddComponent<AudioSource>();
        puzzle.metalStrikeSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_cat_chi.wav");

        Sprite spIntactGrate = LoadRuntimeSprite("Assets/Sprites/man_4/nap_cong_song_sat.png")
                               ?? LoadRuntimeSprite("Assets/Sprites/man_4/chi_tiet_nap_cong.png");
        Sprite spBrokenGrate = LoadRuntimeSprite("Assets/Sprites/man_4/nap_cong_gay_thanh.png") ?? spIntactGrate;
        Sprite spKeyLab = LoadRuntimeSprite("Assets/Sprites/man_4/key_lab.png");
        Sprite spFragment = LoadRuntimeSprite("Assets/Sprites/man_4/thanh_sat_gay_roi.png");
        Sprite spTongs = LoadRuntimeSprite("Assets/Sprites/man_4/kep_gap_phim.png")
                         ?? LoadRuntimeSprite("Assets/Sprites/man_4/kep_gap_phim_treo.png");

        puzzle.intactGrateSprite = spIntactGrate;
        puzzle.brokenGrateSprite = spBrokenGrate;

        // Khung cận cảnh nắp cống giữa nền sàn đá ẩm
        GameObject grateGroup = CreateRect(panel.transform, "Grate_Frame_Group", new Vector2(0f, 12f), new Vector2(960f, 524f));
        puzzle.grateFrameRect = grateGroup.GetComponent<RectTransform>();

        // 1. Lòng cống tối sâu bên dưới song sắt
        GameObject pitFloor = CreateRect(grateGroup.transform, "Pit_Dark_Floor", Vector2.zero, new Vector2(890f, 470f));
        Image imgPit = pitFloor.AddComponent<Image>();
        imgPit.color = new Color(0.14f, 0.16f, 0.15f, 1f);
        imgPit.raycastTarget = false;

        // 2. Vùng nhận Click & Kéo thả Kẹp gắp phim trên nắp cống
        GameObject grateHit = CreateRect(grateGroup.transform, "Grate_Hitbox", Vector2.zero, new Vector2(960f, 524f));
        grateHit.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
        DrainGrateDropZone dropZone = grateHit.AddComponent<DrainGrateDropZone>();
        dropZone.puzzle = puzzle;
        Button btnGrate = grateHit.AddComponent<Button>();
        btnGrate.transition = Selectable.Transition.None;
        btnGrate.onClick.AddListener(puzzle.OnGrateClicked);

        // 3. Chìa khóa Phòng thí nghiệm (key_lab) nằm DƯỚI song sắt, ngay giữa khe giữa thanh sắt thứ 2 và thứ 3 để dễ phát hiện!
        GameObject keyGo = CreateCleanPickableProp(grateGroup.transform, "Key_Lab_Under_Grate", new Vector2(-215f, -32f), new Vector2(88f, 124f),
            spKeyLab, "key_lab");
        keyGo.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, 8f);
        keyGo.AddComponent<ItemHoverGlow>();
        Image imgKey = keyGo.GetComponent<Image>();
        imgKey.raycastTarget = false; // Chỉ mở khóa click nhặt sau khi gõ gãy thanh sắt mòn!
        puzzle.keyPickupObject = keyGo;
        puzzle.keyVisualImage = imgKey;

        // 4. Lớp song sắt nắp cống nằm ĐÈ LÊN TRÊN chìa khóa (raycastTarget = false để khi gãy song sắt click xuyên xuống chìa khóa được)
        GameObject barsArt = CreateRect(grateGroup.transform, "Grate_Bars_Art", Vector2.zero, new Vector2(960f, 524f));
        Image imgBars = barsArt.AddComponent<Image>();
        imgBars.sprite = spIntactGrate;
        imgBars.preserveAspect = true;
        imgBars.raycastTarget = false;
        puzzle.grateBarsImage = imgBars;

        // 5. Mảnh thanh sắt gãy văng xuống khi bị gõ
        GameObject fragGo = CreateRect(grateGroup.transform, "Broken_Bar_Fragment", new Vector2(-263f, 8f), new Vector2(36f, 305f));
        Image imgFrag = fragGo.AddComponent<Image>();
        imgFrag.sprite = spFragment;
        imgFrag.preserveAspect = true;
        imgFrag.raycastTarget = false;
        fragGo.SetActive(false);
        puzzle.brokenBarFragmentRect = fragGo.GetComponent<RectTransform>();

        // 6. Tia lửa lóe sáng ngay vết sắt mòn & Kẹp gắp phim vung xuống gõ
        GameObject sparkGo = CreateRect(grateGroup.transform, "Hit_Spark_Flash", new Vector2(-263f, -95f), new Vector2(95f, 95f));
        sparkGo.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image imgSpark = sparkGo.AddComponent<Image>();
        imgSpark.color = new Color(1f, 0.88f, 0.45f, 0f);
        imgSpark.raycastTarget = false;
        sparkGo.SetActive(false);
        puzzle.hitSparkImage = imgSpark;

        GameObject tongsGo = CreateRect(grateGroup.transform, "Tongs_Strike_Anim", new Vector2(-95f, 150f), new Vector2(210f, 320f));
        Image imgTongs = tongsGo.AddComponent<Image>();
        imgTongs.sprite = spTongs;
        imgTongs.preserveAspect = true;
        imgTongs.raycastTarget = false;
        tongsGo.SetActive(false);
        puzzle.tongsStrikeRect = tongsGo.GetComponent<RectTransform>();

        CreateRustyLakeBackTriangle(panel);
        panel.SetActive(false);
        return panel;
    }

    private static GameObject CreateVentilationPanel(Transform canvasTransform)
    {
        GameObject panel = CreateFullScreenPanel(canvasTransform, "VentilationZoom_Panel", new Color(0.04f, 0.05f, 0.05f, 1f));
        panel.AddComponent<RectMask2D>(); // Cắt gọn trong khung Focus, khi thông gió rung mạnh không lấn sang thanh Túi đồ

        // Gốc chứa nền thông gió + bu-lông + quạt để rung liên tục khi bật quạt!
        GameObject ventSceneRoot = new GameObject("Vent_Scene_Root");
        ventSceneRoot.transform.SetParent(panel.transform, false);
        RectTransform rtSceneRoot = ventSceneRoot.AddComponent<RectTransform>();
        rtSceneRoot.anchorMin = Vector2.zero; rtSceneRoot.anchorMax = Vector2.one;
        rtSceneRoot.offsetMin = Vector2.zero; rtSceneRoot.offsetMax = Vector2.zero;
        Image sceneBgImg = ventSceneRoot.AddComponent<Image>();

        Sprite spClosedBg = LoadRuntimeSprite("Assets/Sprites/man_4/chi_tiet_thong_gio.png");
        Sprite spOpenedBg = LoadRuntimeSprite("Assets/Sprites/man_4/thong_gio_thao_nap.png");
        Sprite spLid = LoadRuntimeSprite("Assets/Sprites/man_4/nap_thong_gio.png");
        Sprite spFanBlade = LoadRuntimeSprite("Assets/Sprites/man_4/quat_thong_gio.png");
        Sprite spPowerBtn = LoadRuntimeSprite("Assets/Sprites/man_4/nut_bat_quat_thong_gio.png");

        Sprite spBoltUp = LoadRuntimeSprite("Assets/Sprites/man_4/bulong_huong_len.png");
        Sprite spBoltRight = LoadRuntimeSprite("Assets/Sprites/man_4/bulong_huong_phai.png");
        Sprite spBoltDown = LoadRuntimeSprite("Assets/Sprites/man_4/bulong_huong_xuong.png");
        Sprite spBoltLeft = LoadRuntimeSprite("Assets/Sprites/man_4/bulong_huong_trai.png");

        if (spClosedBg != null)
        {
            sceneBgImg.sprite = spClosedBg;
            sceneBgImg.color = Color.white;
        }
        else
        {
            sceneBgImg.color = new Color(0.08f, 0.10f, 0.09f, 1f);
        }

        VentilationPuzzle puzzle = panel.AddComponent<VentilationPuzzle>();
        puzzle.ventShakeRoot = rtSceneRoot;
        puzzle.backgroundImage = sceneBgImg;
        puzzle.closedVentBgSprite = spClosedBg;
        puzzle.openedVentBgSprite = spOpenedBg;
        puzzle.boltUpSprite = spBoltUp;
        puzzle.boltRightSprite = spBoltRight;
        puzzle.boltDownSprite = spBoltDown;
        puzzle.boltLeftSprite = spBoltLeft;
        puzzle.audioSource = panel.AddComponent<AudioSource>();
        puzzle.fanSpinSfx = LoadRuntimeAudio("Assets/Audio/man_4/tieng_quat_gio.wav");
        puzzle.boltTurnSfx = LoadRuntimeAudio("Assets/Audio/man_4/van_bulong.wav");
        puzzle.lidFallSfx = LoadRuntimeAudio("Assets/Audio/man_4/nap_thong_gio_roi.wav");
        puzzle.ghostThemeSfx = LoadRuntimeAudio("Assets/Audio/man_4/kinh_di_bong_ma.wav");

        // =====================================================================
        // STEP 1: CHI TIẾT THÔNG GIÓ ĐÓNG + 4 BU-LÔNG XOAY Ở 4 GÓC
        // =====================================================================
        GameObject boltsLayer = new GameObject("Bolts_Layer");
        boltsLayer.transform.SetParent(ventSceneRoot.transform, false);
        RectTransform rtBolts = boltsLayer.AddComponent<RectTransform>();
        rtBolts.anchorMin = Vector2.zero; rtBolts.anchorMax = Vector2.one;
        rtBolts.offsetMin = Vector2.zero; rtBolts.offsetMax = Vector2.zero;

        puzzle.boltStatusText = CreateText(boltsLayer.transform, "Status", new Vector2(0f, 355f), new Vector2(680f, 42f),
            "", 21f, FontStyles.Bold, new Color(0.95f, 0.92f, 0.80f, 0.95f));

        Vector2[] boltPos = {
            new Vector2(-368f, 262f),
            new Vector2(368f, 262f),
            new Vector2(-368f, -258f),
            new Vector2(368f, -258f)
        };
        for (int i = 0; i < 4; i++)
        {
            GameObject bGo = CreateRect(boltsLayer.transform, $"Bolt_{i}", boltPos[i], new Vector2(215f, 215f));
            Image bImg = bGo.AddComponent<Image>();
            bImg.sprite = spBoltUp;
            bImg.preserveAspect = true;
            bImg.color = Color.white;
            Button btnBolt = bGo.AddComponent<Button>();
            btnBolt.transition = Selectable.Transition.None;
            puzzle.boltImages[i] = bImg;
            puzzle.boltButtons[i] = btnBolt;
        }

        // Nút xem lại Giấy ảnh nếu đã rửa phim
        GameObject hintBtn = CreateRect(boltsLayer.transform, "Btn_ViewPhoto", new Vector2(-620f, -400f), new Vector2(190f, 50f));
        hintBtn.AddComponent<Image>().color = new Color(0.22f, 0.19f, 0.15f, 0.94f);
        hintBtn.AddComponent<Button>().onClick.AddListener(puzzle.TogglePhotoHint);
        CreateText(hintBtn.transform, "Txt", Vector2.zero, new Vector2(180f, 44f), "Xem Giấy Ảnh", 18f, FontStyles.Bold, new Color(0.95f, 0.90f, 0.78f, 1f));

        GameObject hintPop = CreateRect(boltsLayer.transform, "PhotoHint_Popup", Vector2.zero, new Vector2(420f, 310f));
        Image imgPop = hintPop.AddComponent<Image>();
        imgPop.preserveAspect = true;
        puzzle.photoHintPopup = hintPop;
        puzzle.photoHintImage = imgPop;
        puzzle.boltsLayer = boltsLayer;

        // =====================================================================
        // STEP 2: THÔNG GIÓ ĐÃ THÁO NẮP (QUẠT + NÚT BẬT + TIÊM VACCINE + GIÓ HỒNG)
        // =====================================================================
        GameObject fanLayer = new GameObject("Fan_Layer");
        fanLayer.transform.SetParent(ventSceneRoot.transform, false);
        RectTransform rtFan = fanLayer.AddComponent<RectTransform>();
        rtFan.anchorMin = Vector2.zero; rtFan.anchorMax = Vector2.one;
        rtFan.offsetMin = Vector2.zero; rtFan.offsetMax = Vector2.zero;

        // Cánh quạt ở giữa hốc thông gió
        GameObject bladeGo = CreateRect(fanLayer.transform, "Fan_Blade_Spinner", new Vector2(0f, 0f), new Vector2(340f, 340f));
        Image imgBlade = bladeGo.AddComponent<Image>();
        imgBlade.sprite = spFanBlade;
        imgBlade.preserveAspect = true;
        imgBlade.raycastTarget = false;
        puzzle.fanBladeRect = bladeGo.GetComponent<RectTransform>();

        // Làn sương hồng nhẹ trong hốc sau khi bơm thuốc giải
        GameObject mistGo = CreateRect(fanLayer.transform, "Vaccine_Mist_Duct", new Vector2(0f, 0f), new Vector2(380f, 300f));
        Image imgMist = mistGo.AddComponent<Image>();
        imgMist.color = new Color(1f, 0.45f, 0.68f, 0.24f);
        imgMist.raycastTarget = false;
        mistGo.SetActive(false);
        puzzle.vaccineMistInDuct = mistGo;

        // Vùng bấm / kéo thả Ống tiêm Vaccine vào hốc quạt
        GameObject ductHit = CreateRect(fanLayer.transform, "Duct_Inject_Hitbox", new Vector2(0f, 0f), new Vector2(460f, 390f));
        ductHit.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
        Button btnDuct = ductHit.AddComponent<Button>();
        btnDuct.transition = Selectable.Transition.None;
        puzzle.ductInjectAreaButton = btnDuct;

        // Nút bật quạt thông gió (nut_bat_quat_thong_gio.png) đặt ở bên phải cạnh hốc quạt
        GameObject powerGo = CreateRect(fanLayer.transform, "Btn_Fan_Power", new Vector2(495f, -35f), new Vector2(165f, 175f));
        Image imgPower = powerGo.AddComponent<Image>();
        imgPower.sprite = spPowerBtn;
        imgPower.preserveAspect = true;
        Button btnPower = powerGo.AddComponent<Button>();
        btnPower.transition = Selectable.Transition.None;
        powerGo.AddComponent<ItemHoverGlow>();
        puzzle.fanPowerButton = btnPower;

        puzzle.fanStatusText = CreateText(fanLayer.transform, "Status", new Vector2(0f, 355f), new Vector2(720f, 44f),
            "", 21f, FontStyles.Bold, new Color(0.95f, 0.92f, 0.80f, 0.95f));

        // Container hiệu ứng gió bay lẫn khí màu hồng khi quạt quay
        GameObject windContainer = new GameObject("Wind_Pink_Effect_Container");
        windContainer.transform.SetParent(fanLayer.transform, false);
        RectTransform rtWind = windContainer.AddComponent<RectTransform>();
        rtWind.anchorMin = Vector2.zero; rtWind.anchorMax = Vector2.one;
        rtWind.offsetMin = Vector2.zero; rtWind.offsetMax = Vector2.zero;
        windContainer.SetActive(false);
        puzzle.windEffectContainer = rtWind;

        puzzle.fanLayer = fanLayer;

        // Nắp thông gió rơi từ trên xuống khi tháo xong 4 bu-lông (nap_thong_gio.png)
        GameObject fallingLid = CreateRect(panel.transform, "Falling_Vent_Lid", Vector2.zero, new Vector2(760f, 520f));
        Image imgLid = fallingLid.AddComponent<Image>();
        imgLid.sprite = spLid;
        imgLid.preserveAspect = true;
        imgLid.raycastTarget = false;
        fallingLid.SetActive(false);
        puzzle.fallingLidRect = fallingLid.GetComponent<RectTransform>();

        // =====================================================================
        // STEP 3: CUTSCENE KẾT THÚC MÀN 4 (KHUNG CẢNH TƯƠI SÁNG & BÓNG MA CON GÁI TAN DẦN)
        // =====================================================================
        GameObject cutLayer = new GameObject("Cutscene_Layer");
        cutLayer.transform.SetParent(panel.transform, false);
        RectTransform rtCut = cutLayer.AddComponent<RectTransform>();
        rtCut.anchorMin = Vector2.zero; rtCut.anchorMax = Vector2.one;
        rtCut.offsetMin = Vector2.zero; rtCut.offsetMax = Vector2.zero;

        Sprite spBrightBg = LoadRuntimeSprite("Assets/Sprites/man_4/khung_canh_tuoi_sang.png")
                            ?? LoadRuntimeSprite("Assets/Sprites/man_4/khung_canh_trong_sang.png");
        Sprite spGirlNormal = LoadRuntimeSprite("Assets/Sprites/man_4/con_gai_vay_trang.png")
                              ?? LoadRuntimeSprite("Assets/Sprites/man_4/daughter_white_dress.png");
        Sprite spGirlA = LoadRuntimeSprite("Assets/Sprites/man_4/con_gai_vay_trang_state_a.png");
        Sprite spGirlB = LoadRuntimeSprite("Assets/Sprites/man_4/con_gai_vay_trang_state_b.png");
        Sprite spGirlC = LoadRuntimeSprite("Assets/Sprites/man_4/con_gai_vay_trang_state_c.png");

        puzzle.daughterNormalSprite = spGirlNormal;
        puzzle.daughterStateASprite = spGirlA;
        puzzle.daughterStateBSprite = spGirlB;
        puzzle.daughterStateCSprite = spGirlC;

        // Nền khung cảnh tươi sáng phủ toàn màn hình Focus
        GameObject brightBgGo = new GameObject("Bright_World_Bg");
        brightBgGo.transform.SetParent(cutLayer.transform, false);
        RectTransform rtBrightBg = brightBgGo.AddComponent<RectTransform>();
        rtBrightBg.anchorMin = Vector2.zero; rtBrightBg.anchorMax = Vector2.one;
        rtBrightBg.offsetMin = Vector2.zero; rtBrightBg.offsetMax = Vector2.zero;
        Image imgBrightBg = brightBgGo.AddComponent<Image>();
        if (spBrightBg != null)
        {
            imgBrightBg.sprite = spBrightBg;
            imgBrightBg.color = Color.white;
        }
        else
        {
            imgBrightBg.color = new Color(0.86f, 0.92f, 0.90f, 1f);
        }
        puzzle.cutsceneBgRect = rtBrightBg;

        // Container đốm sương linh hồn bay lên khi con gái tan dần
        GameObject wispContainer = new GameObject("Spirit_Wisp_Container");
        wispContainer.transform.SetParent(cutLayer.transform, false);
        RectTransform rtWisps = wispContainer.AddComponent<RectTransform>();
        rtWisps.anchorMin = Vector2.zero; rtWisps.anchorMax = Vector2.one;
        rtWisps.offsetMin = Vector2.zero; rtWisps.offsetMax = Vector2.zero;
        wispContainer.SetActive(false);
        puzzle.ghostSparkleContainer = rtWisps;

        // Con gái váy trắng (neo đỉnh đầu pivot=(0.5, 1) tại y=245f để tan dần từ chân lên mượt không nhảy đầu)
        GameObject daughterGo = CreateRect(cutLayer.transform, "Daughter_WhiteDress", new Vector2(0f, 245f), new Vector2(244f, 632f));
        daughterGo.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
        Image imgDaughter = daughterGo.AddComponent<Image>();
        imgDaughter.sprite = spGirlNormal;
        imgDaughter.preserveAspect = true;
        imgDaughter.raycastTarget = false;
        daughterGo.SetActive(false);
        puzzle.daughterImage = imgDaughter;

        // Lớp phụ cross-fade sang state_a -> state_b -> state_c như bóng ma
        GameObject ghostOverlayGo = CreateRect(cutLayer.transform, "Daughter_Ghost_Overlay", new Vector2(0f, 245f), new Vector2(244f, 632f));
        ghostOverlayGo.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
        Image imgGhostOverlay = ghostOverlayGo.AddComponent<Image>();
        imgGhostOverlay.preserveAspect = true;
        imgGhostOverlay.raycastTarget = false;
        ghostOverlayGo.SetActive(false);
        puzzle.daughterGhostOverlayImage = imgGhostOverlay;

        // Vùng bấm chạm vào con gái
        GameObject touchHitGo = CreateRect(cutLayer.transform, "Touch_Daughter_Hitbox", new Vector2(0f, -65f), new Vector2(280f, 650f));
        touchHitGo.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
        Button btnHand = touchHitGo.AddComponent<Button>();
        btnHand.transition = Selectable.Transition.None;
        btnHand.onClick.AddListener(puzzle.OnTouchDaughterHand);
        touchHitGo.SetActive(false);
        puzzle.touchHandButton = btnHand;

        // Khung chữ mờ nhẹ ở cạnh trên & dưới để đọc rõ trên nền sáng
        GameObject topBanner = CreateRect(cutLayer.transform, "Title_Backdrop", new Vector2(0f, 430f), new Vector2(980f, 58f));
        Image imgTopBanner = topBanner.AddComponent<Image>();
        imgTopBanner.color = new Color(0.06f, 0.08f, 0.09f, 0.48f);
        imgTopBanner.raycastTarget = false;
        puzzle.endingTitleText = CreateText(cutLayer.transform, "EndTitle", new Vector2(0f, 430f), new Vector2(940f, 52f),
            "", 24f, FontStyles.Bold, new Color(1f, 0.98f, 0.92f, 1f));

        GameObject quoteBanner = CreateRect(cutLayer.transform, "Quote_Backdrop", new Vector2(0f, -345f), new Vector2(980f, 82f));
        Image imgQuoteBanner = quoteBanner.AddComponent<Image>();
        imgQuoteBanner.color = new Color(0.06f, 0.08f, 0.09f, 0.48f);
        imgQuoteBanner.raycastTarget = false;
        puzzle.endingQuoteText = CreateText(cutLayer.transform, "EndQuote", new Vector2(0f, -345f), new Vector2(940f, 76f),
            "", 19.5f, FontStyles.Italic, new Color(0.96f, 0.96f, 0.94f, 1f));

        GameObject badge = CreateRect(cutLayer.transform, "Finish_Badge", new Vector2(0f, 15f), new Vector2(620f, 92f));
        badge.AddComponent<Image>().color = new Color(0.10f, 0.13f, 0.14f, 0.92f);
        CreateText(badge.transform, "Txt", Vector2.zero, new Vector2(590f, 80f),
            "HOÀN THÀNH MÀN 4: SỰ BIẾN DẠNG CỦA THỰC TẠI\n(Sẵn sàng bước sang Màn 5)", 22f, FontStyles.Bold, new Color(0.62f, 0.98f, 0.82f, 1f));
        puzzle.finishBadge = badge;
        puzzle.cutsceneLayer = cutLayer;

        // Màn sương trắng ngà chuyển cảnh êm từ Quạt thông gió sang Khung cảnh tươi sáng
        GameObject veilGo = new GameObject("Cutscene_White_Veil");
        veilGo.transform.SetParent(panel.transform, false);
        RectTransform rtVeil = veilGo.AddComponent<RectTransform>();
        rtVeil.anchorMin = Vector2.zero; rtVeil.anchorMax = Vector2.one;
        rtVeil.offsetMin = Vector2.zero; rtVeil.offsetMax = Vector2.zero;
        Image imgVeil = veilGo.AddComponent<Image>();
        imgVeil.color = new Color(0.98f, 0.97f, 0.96f, 0f);
        imgVeil.raycastTarget = false;
        veilGo.SetActive(false);
        puzzle.cutsceneTransitionVeil = imgVeil;

        CreateRustyLakeBackTriangle(panel);
        panel.SetActive(false);
        return panel;
    }

    // =========================================================================
    // HELPERS UI
    // =========================================================================
    private static GameObject CreateFullScreenPanel(Transform parent, string name, Color bgColor)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        RectTransform rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        // Chừa 210px bên phải để thanh Túi đồ (inventory bar) luôn lộ rõ & click chọn đồ trực tiếp được!
        rt.offsetMin = Vector2.zero; rt.offsetMax = new Vector2(-210f, 0f);
        panel.AddComponent<Image>().color = bgColor;
        return panel;
    }

    private static GameObject CreateRect(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return go;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, Vector2 pos, Vector2 size,
        string content, float fontSize, FontStyles style, Color color)
    {
        GameObject go = CreateRect(parent, name, pos, size);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static GameObject CreatePickableUIItem(Transform parent, string name, Vector2 pos, Vector2 size,
        Sprite sprite, Color fallbackColor, string itemID, string label)
    {
        GameObject obj = CreateRect(parent, name, pos, size);
        Image img = obj.AddComponent<Image>();
        if (sprite != null) { img.sprite = sprite; img.preserveAspect = true; }
        else img.color = fallbackColor;

        PickableItem pick = obj.AddComponent<PickableItem>();
        pick.itemID = itemID;
        pick.itemIcon = sprite;

        CreateText(obj.transform, "Label", new Vector2(0, -size.y * 0.5f - 18), new Vector2(150, 26),
            label, 16, FontStyles.Normal, Color.white);
        return obj;
    }

    private static GameObject CreateCleanPickableProp(Transform parent, string name, Vector2 pos, Vector2 size,
        Sprite sprite, string itemID)
    {
        GameObject obj = CreateRect(parent, name, pos, size);
        Image img = obj.AddComponent<Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = Color.white;
        }

        PickableItem pick = obj.AddComponent<PickableItem>();
        pick.itemID = itemID;
        pick.itemIcon = sprite;
        return obj;
    }

    private static void CreateRustyLakeBackTriangle(GameObject panel)
    {
        GameObject btnBack = CreateRect(panel.transform, "Btn_Return_Triangle", new Vector2(0f, 16f), new Vector2(58f, 50f));
        RectTransform rtB = btnBack.GetComponent<RectTransform>();
        rtB.anchorMin = new Vector2(0.5f, 0f);
        rtB.anchorMax = new Vector2(0.5f, 0f);
        rtB.pivot = new Vector2(0.5f, 0f);

        Image imgB = btnBack.AddComponent<Image>();
        Sprite spTri = LoadRuntimeSprite("Assets/Sprites/man_4/nut_lui_tam_giac.png");
        if (spTri != null)
        {
            imgB.sprite = spTri;
            imgB.preserveAspect = true;
            imgB.color = Color.white;
        }
        else
        {
            imgB.color = new Color(0.95f, 0.92f, 0.85f, 0.95f);
        }

        btnBack.AddComponent<Button>();
        btnBack.AddComponent<CloseZoomButton>().targetPanel = panel;
    }

    private static void CreatePanelCloseButtons(GameObject panel)
    {
        GameObject btnX = CreateRect(panel.transform, "Btn_Close_X", new Vector2(-24, -24), new Vector2(56, 56));
        RectTransform rtX = btnX.GetComponent<RectTransform>();
        rtX.anchorMin = new Vector2(1, 1); rtX.anchorMax = new Vector2(1, 1); rtX.pivot = new Vector2(1, 1);
        btnX.AddComponent<Image>().color = new Color(0.85f, 0.15f, 0.15f, 0.95f);
        btnX.AddComponent<Button>();
        btnX.AddComponent<CloseZoomButton>().targetPanel = panel;
        CreateText(btnX.transform, "X", Vector2.zero, new Vector2(56, 56), "X", 32, FontStyles.Bold, Color.white);

        GameObject btnBack = CreateRect(panel.transform, "Btn_Return_Room", new Vector2(0, 165), new Vector2(260, 46));
        RectTransform rtB = btnBack.GetComponent<RectTransform>();
        rtB.anchorMin = new Vector2(0.5f, 0f); rtB.anchorMax = new Vector2(0.5f, 0f); rtB.pivot = new Vector2(0.5f, 0f);
        btnBack.AddComponent<Image>().color = new Color(0.2f, 0.22f, 0.28f, 0.95f);
        btnBack.AddComponent<Button>();
        btnBack.AddComponent<CloseZoomButton>().targetPanel = panel;
        CreateText(btnBack.transform, "Txt", Vector2.zero, new Vector2(260, 46), "< QUAY LẠI PHÒNG", 20, FontStyles.Bold, Color.white);
    }
}
