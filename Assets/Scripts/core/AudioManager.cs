using System.Collections;
using System.Collections.Generic;
using BindingFlags = System.Reflection.BindingFlags;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Âm thanh toàn game: nhạc nền theo scene (mờ dần khi chuyển scene) + hiệu ứng âm thanh cho MỌI đồ vật.
/// TỰ TẠO khi game chạy (không cần đặt vào scene, không cần kéo thả gì). Đối tượng riêng "AudioManager" được giữ qua các scene
/// (KHÔNG dính tới core_system, nên không gây lỗi màn trắng như GameManager trước đây).
///
/// File âm thanh: chỉ cần thả đúng TÊN vào
///   Assets/Audio/Resources/SFX/   (hiệu ứng: .wav / .ogg / .mp3)
///   Assets/Audio/Resources/Music/ (nhạc nền + âm thanh môi trường)
/// Thiếu file nào thì chỗ đó im lặng, không lỗi. Danh sách đầy đủ: docs/AmThanh_DanhSach.md,
/// kiểm tra thiếu/đủ: menu Chronos > Am thanh > Kiem tra file am thanh.
///
/// 3 cách một đồ vật có tiếng:
///  1. Script câu đố tự phát (sfxShot, sfxPourAcid...): ô AudioClip để trống thì lúc vào scene tự lấy file theo bảng ClipTable.
///  2. Túi đồ: nhặt đồ (nhat_do), chọn đồ (chon_do) - InventoryManager gọi.
///  3. Bấm vào bất kỳ vật tương tác nào (có ItemHoverGlow hoặc nút UI) mà trong cùng khung hình đó không có tiếng nào khác
///     -> phát tiếng chạm theo chất liệu đoán từ tên vật (giấy, thủy tinh, kim loại...). Muốn tiếng riêng: gắn ObjectSound.
/// </summary>
[DefaultExecutionOrder(-500)]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public const string SfxFolder = "SFX/";
    public const string MusicFolder = "Music/";
    private const string PrefMusic = "vol_music", PrefSfx = "vol_sfx";

    // ------------------------------------------------------------------ BẢNG TÊN FILE
    // "a|b": dùng file a, thiếu thì dùng b (để tải ít file trước vẫn có tiếng).

    /// <summary>Nhạc nền theo tên scene. Scene không có trong bảng: thử file "bgm_" + tên scene viết thường.</summary>
    public static readonly Dictionary<string, string> MusicTable = new Dictionary<string, string>
    {
        { "Man_1",      "bgm_man1_phong" },
        { "Man_1_Chem", "bgm_man1_phong" },
        { "Man_1_1914", "bgm_man1_1914" },
        { "Man_2",      "bgm_man2" },
        { "Man_3",      "bgm_man3" },
        { "Man_4",      "bgm_man1_phong" },
        { "MainMenu",   "bgm_man1_phong" },
    };

    /// <summary>Âm thanh môi trường lặp lại, chồng dưới nhạc nền (tùy chọn).</summary>
    public static readonly Dictionary<string, string> AmbienceTable = new Dictionary<string, string>
    {
        { "Man_1_1914", "amb_man1_1914_duong_pho" },
        { "Man_3",      "amb_man3" },
    };

    /// <summary>"TênScript.tênÔ" -> file trong SFX/. Chỉ điền vào ô đang TRỐNG (ô đã kéo tay thì giữ nguyên).</summary>
    public static readonly Dictionary<string, string> ClipTable = new Dictionary<string, string>
    {
        // Phòng trái (Phase 2)
        { "LeftRoomManager.sfxArmRise",       "co_may_nang|go_ken_ket" },
        { "LeftRoomManager.sfxPourBlood",     "rot_chat_long" },
        { "LeftRoomManager.sfxHeartbeat",     "tim_dap" },
        { "LeftRoomManager.sfxCrack",         "kinh_nut" },
        { "LeftRoomManager.sfxButterflyFall", "do_roi_nhe|cham_giay" },
        { "LeftRoomManager.sfxOil",           "rot_dau|rot_chat_long" },
        { "LeftRoomManager.sfxCoreIn",        "loi_nang_luong" },
        { "LeftRoomManager.sfxTimeTravel",    "xuyen_thoi_gian" },
        { "ArmZoomPanel.sfxCut",              "dao_rach" },
        { "ArmZoomPanel.sfxFill",             "mau_vao_ong|rot_chat_long" },
        // Phòng hóa chất
        { "ChemistryPuzzleManager.sfxPickFlask",   "cham_thuy_tinh" },
        { "ChemistryPuzzleManager.sfxHeat",        "lua_bat" },
        { "ChemistryPuzzleManager.sfxGasTransfer", "khi_xi" },
        { "ChemistryPuzzleManager.sfxPlaceShell",  "dat_kim_loai|cham_kim_loai" },
        { "ChemistryPuzzleManager.sfxPourAcid",    "rot_chat_long" },
        { "ChemistryPuzzleManager.sfxWrong",       "sai" },
        { "ChemistryPuzzleManager.sfxAcidReady",   "thanh_cong" },
        { "ChemistryPuzzleManager.sfxShellCrack",  "kim_loai_vo|kinh_nut" },
        // Câu đố sốt (đèn cồn, lọ sáp)
        { "FeverPuzzleManager.sfxPlaceJar", "dat_thuy_tinh|cham_thuy_tinh" },
        { "FeverPuzzleManager.sfxStep",     "nac_van|ui_click" },
        { "FeverPuzzleManager.sfxBlocked",  "sai" },
        { "FeverPuzzleManager.sfxWaxMelt",  "sap_chay|lua_bat" },
        { "FeverPuzzleManager.sfxDone",     "thanh_cong" },
        { "FeverPuzzleManager.sfxPour",     "rot_chat_long" },
        // Bảng điều tra
        { "EvidenceBoardPuzzle.sfxHang",          "treo_do|cham_kim_loai" },
        { "EvidenceBoardPuzzle.sfxThreadConnect", "day_cang" },
        { "EvidenceBoardPuzzle.sfxStrain",        "go_ken_ket" },
        { "EvidenceBoardPuzzle.sfxCollapse",      "bang_do_sap" },
        { "EvidenceBoardPuzzle.sfxCoreTake",      "loi_nang_luong" },
        // Hòm khóa số, tranh treo tường
        { "LockWheel.tickSound",            "banh_xe_so" },
        { "LockBoxManager.sfxUnlock",       "mo_khoa" },
        { "ChestLidController.sfxOpen",     "mo_ruong|cham_go" },
        { "WallPaintingPuzzle.pickSound",   "nhac_khung_tranh|cham_go" },
        { "WallPaintingPuzzle.landSound",   "dat_khung_tranh|cham_go" },
        // 1914
        { "WatchRepairPanel.sfxSlide",  "banh_rang_truot|cham_kim_loai" },
        { "WatchRepairPanel.sfxClick",  "dong_ho_tach" },
        { "WatchRepairPanel.sfxFit",    "banh_rang_khop|dong_ho_tach" },
        { "Man1914Manager.sfxDrop",     "kim_loai_roi|cham_kim_loai" },
        { "Man1914Manager.sfxDrawGun",  "rut_sung" },
        { "Man1914Manager.sfxShot",     "sung_ban" },
        { "Man1914Manager.sfxSwap",     "buoc_chan|cham_vai" },
        { "Man1914Manager.sfxDeny",     "sai" },
        { "Man1914Manager.sfxArrest",   "vat_lon|buoc_chan" },
    };

    /// <summary>Tiếng chạm theo tên đồ vật (tên GameObject chứa từ khóa, không phân biệt hoa thường). Xét từ trên xuống.</summary>
    public static readonly string[][] NameSoundTable =
    {
        new[] { "cham_sach|cham_giay",      "sach", "book" },
        new[] { "cham_giay",                "giay", "bao", "don_thuoc", "phieu", "paper", "note", "recipe", "prescription" },
        new[] { "cham_thuy_tinh",           "binh", "ong_thuy_tinh", "flask", "jar", "lo_", "ken_buom", "tray" },
        new[] { "mo_ngan_keo|cham_go",      "ngan_keo", "drawer" },
        new[] { "cham_go",                  "hom", "ruong", "chest", "tranh", "ban_props", "bang_" },
        new[] { "cham_vai",                 "ruy_bang", "nursecoat", "ao_", "sat_thu", "nguoi", "be_trai", "phu_nu", "co_gai", "canh_sat" },
        new[] { "cham_kim_loai",            "dao", "dan_phao", "dan_vo", "gim", "toc", "banh_rang", "dong_ho", "valve", "van", "wheel",
                                            "burner", "loi_", "o_cam", "dieu_khien" },
        new[] { "ui_dong|ui_click",         "btn_close", "close" },
    };

    /// <summary>Scene bật "tiếng bấm chung" (cách 3). Rỗng = mọi scene.
    /// Màn 3 phát tiếng riêng qua AudioManager.Play(...) nên bật được (tiếng bấm chung tự bỏ qua khi màn đã phát tiếng cùng khung hình).
    /// Màn 4 đang tự phát tiếng bằng AudioSource riêng nên chưa bật (tránh kêu chồng 2 tiếng).
    /// Màn nào muốn dùng: thêm tên scene vào đây và đổi tiếng riêng sang AudioManager.Play(...).</summary>
    public static readonly HashSet<string> ClickSoundScenes = new HashSet<string> { "Man_1", "Man_1_Chem", "Man_1_1914", "Man_2", "Man_3" };

    /// <summary>Tiếng Màn 2 (do Man2Ui.Sfx / script Màn 2 phát thẳng theo tên). Danh sách để menu kiểm tra liệt kê.</summary>
    public static readonly string[] Man2Sfx =
    {
        "m2_sai", "m2_thanh_cong", "m2_khi_xi", "m2_tim_dap", "m2_tim_ngung", "m2_giot_mau", "m2_mo_khoa", "m2_mo_ruong",
        "m2_radar_ping", "m2_radar_nhieu", "m2_kim_ap_suat", "m2_van_xoay", "m2_nap_bat_ra", "m2_no_bom", "m2_bom_vo_hieu", "m2_xuyen_thoi_gian",
    };

    /// <summary>Tiếng Màn 3 (script man_3 phát thẳng theo tên; file tạo bằng tools/gen_man3_sfx.py).</summary>
    public static readonly string[] Man3Sfx =
    {
        "m3_cham", "m3_sai", "m3_mo_panel", "m3_dong_panel", "m3_nhat_do", "m3_phim_ket", "m3_ket_sai", "m3_ket_mo",
        "m3_ghi_chep", "m3_muc_tieu", "m3_thanh_tuu", "m3_xe_vai", "m3_chia_khoa_roi", "m3_mo_ngan_keo", "m3_mat_chop",
        "m3_mat_co_giat", "m3_giot_mau", "m3_tim_dap", "m3_kinh_lup", "m3_tich_tac", "m3_go_cua", "m3_buoc_chan",
        "m3_lat_trang", "m3_xuyen_thoi_gian", "m3_lua_xanh", "m3_rung_chuyen", "m3_cua_bat", "m3_sung", "m3_nga",
        "m3_bo_cap", "m3_sup_do",
    };

    /// <summary>Tiếng chung (không theo tên).</summary>
    public const string SfxPickup = "nhat_do|ui_click";        // nhặt vào túi
    public const string SfxSelect = "chon_do|ui_click";        // chọn đồ trong túi
    public const string SfxZoom = "ui_mo_can_canh|ui_click";   // mở cận cảnh
    public const string SfxClose = "ui_dong|ui_click";         // đóng panel
    public const string SfxButton = "ui_click";                // nút UI
    public const string SfxRoom = "chuyen_phong|ui_click";     // mũi tên xoay sang phòng khác
    public const string SfxDefault = "cham_chung|ui_click";    // vật tương tác không khớp tên nào

    /// <summary>Mọi tên file đã nhắc tới (để menu kiểm tra liệt kê).</summary>
    public static IEnumerable<string> AllSfxNames()
    {
        var set = new SortedSet<string>();
        foreach (var v in ClipTable.Values) foreach (var n in v.Split('|')) set.Add(n);
        foreach (var row in NameSoundTable) foreach (var n in row[0].Split('|')) set.Add(n);
        foreach (var n in Man2Sfx) set.Add(n);
        foreach (var n in Man3Sfx) set.Add(n);
        foreach (var v in new[] { SfxPickup, SfxSelect, SfxZoom, SfxClose, SfxButton, SfxRoom, SfxDefault }) foreach (var n in v.Split('|')) set.Add(n);
        return set;
    }

    // ------------------------------------------------------------------ ÂM LƯỢNG
    public static float MusicVolume
    {
        get { return PlayerPrefs.GetFloat(PrefMusic, 0.55f); }
        set { PlayerPrefs.SetFloat(PrefMusic, Mathf.Clamp01(value)); if (Instance != null) Instance.ApplyVolumes(); }
    }

    public static float SfxVolume
    {
        get { return PlayerPrefs.GetFloat(PrefSfx, 1f); }
        set { PlayerPrefs.SetFloat(PrefSfx, Mathf.Clamp01(value)); if (Instance != null) Instance.ApplyVolumes(); }
    }

    [Tooltip("Thời gian mờ dần khi đổi nhạc nền (giây)")]
    public float musicFade = 1.5f;
    [Tooltip("Âm lượng âm thanh môi trường so với nhạc nền")]
    public float ambienceVolume = 0.6f;
    [Tooltip("Nhỏ hơn mức này (px) giữa lúc nhấn và nhả thì mới tính là bấm (không phải kéo)")]
    public float clickMaxMove = 12f;

    private AudioSource sfx;
    private AudioSource[] music = new AudioSource[2];
    private int musicActive;
    private AudioSource ambience;
    private float musicDuck = 1f;
    private Coroutine musicRoutine, ambRoutine;

    private readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    private int lastSfxFrame = -1;
    private GameObject pressTarget;
    private bool pressWasUI;
    private Vector2 pressPos;

    // ------------------------------------------------------------------ KHỞI TẠO
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (Instance != null) return;
        var go = new GameObject("AudioManager");
        DontDestroyOnLoad(go);
        go.AddComponent<AudioManager>();
        Debug.Log("[AudioManager] Khởi động");
    }

    // Scene ĐẦU TIÊN khi bấm Play: không dựa vào sự kiện sceneLoaded (project bật "Enter Play Mode Options",
    // scene được nạp lại từ bản tạm nên sự kiện có thể không tới / tới với mode lạ) -> tự xử lý ngay sau khi scene nạp xong.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AfterFirstScene()
    {
        if (Instance == null) Boot();
        Instance.HandleScene(SceneManager.GetActiveScene());
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        sfx = NewSource("SFX", false);
        music[0] = NewSource("Music_A", true);
        music[1] = NewSource("Music_B", true);
        ambience = NewSource("Ambience", true);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }

    private AudioSource NewSource(string name, bool loop)
    {
        var a = gameObject.AddComponent<AudioSource>();
        a.playOnAwake = false; a.loop = loop; a.spatialBlend = 0f;
        a.volume = loop ? 0f : 1f;   // nhạc/môi trường bắt đầu từ 0 rồi mờ dần lên; hiệu ứng để 1 (PlayOneShot nhân với volume này)
        return a;
    }

    private Scene lastScene;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return;
        HandleScene(scene);
    }

    /// <summary>Vào scene mới: điền âm thanh trống, đổi nhạc nền. Gọi 2 lần cho cùng 1 scene thì bỏ qua lần sau.</summary>
    private void HandleScene(Scene scene)
    {
        if (!scene.IsValid() || scene == lastScene) return;
        lastScene = scene;
        FillEmptyClips();
        string m; MusicTable.TryGetValue(scene.name, out m);
        if (m == null) m = "bgm_" + scene.name.ToLowerInvariant();
        AudioClip bgm = Load(m, MusicFolder);
        PlayMusic(bgm);
        string a; AmbienceTable.TryGetValue(scene.name, out a);
        AudioClip amb = Load(a, MusicFolder);
        PlayAmbience(amb);
        Debug.Log("[AudioManager] scene '" + scene.name + "': nhạc nền = " + (bgm != null ? bgm.name : "(không có file " + m + ")") +
                  (a != null ? ", môi trường = " + (amb != null ? amb.name : "(không có file " + a + ")") : "") +
                  ", âm lượng nhạc " + MusicVolume.ToString("0.00") + " / hiệu ứng " + SfxVolume.ToString("0.00") +
                  (FindAnyObjectByType<AudioListener>() == null ? "  !! SCENE KHÔNG CÓ AudioListener -> không nghe được gì" : ""));
    }

    // ------------------------------------------------------------------ HIỆU ỨNG
    /// <summary>Phát một hiệu ứng (dùng thay cho sfxSource.PlayOneShot). source bỏ qua được: luôn phát qua AudioManager.</summary>
    public static void Play(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        if (Instance == null) Boot();
        Instance.lastSfxFrame = Time.frameCount;
        Instance.sfx.PlayOneShot(clip, volume * SfxVolume);
    }

    /// <summary>Phát hiệu ứng theo tên file trong SFX/ ("a|b" = a, thiếu thì b).</summary>
    public static void Play(string names, float volume = 1f)
    {
        if (Instance == null) Boot();
        Play(Instance.Load(names, SfxFolder), volume);
    }

    // ------------------------------------------------------------------ NHẠC NỀN
    /// <summary>Đổi nhạc nền (mờ dần). null = tắt dần. Cùng bài đang phát thì giữ nguyên, không phát lại từ đầu.</summary>
    public void PlayMusic(AudioClip clip)
    {
        if (music[musicActive].clip == clip && clip != null && music[musicActive].isPlaying) return;
        if (musicRoutine != null) StopCoroutine(musicRoutine);
        musicRoutine = StartCoroutine(CrossFade(clip));
    }

    private IEnumerator CrossFade(AudioClip clip)
    {
        AudioSource from = music[musicActive];
        musicActive = 1 - musicActive;
        AudioSource to = music[musicActive];
        to.Stop(); to.clip = clip; to.volume = 0f;
        if (clip != null)
        {
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            to.Play();
        }
        float startFrom = from.volume;
        for (float t = 0f; t < musicFade; t += Time.unscaledDeltaTime)
        {
            float k = t / musicFade;
            from.volume = startFrom * (1f - k);
            to.volume = MusicVolume * musicDuck * k;
            yield return null;
        }
        from.Stop(); from.volume = 0f;
        to.volume = MusicVolume * musicDuck;
        musicRoutine = null;
    }

    private void PlayAmbience(AudioClip clip)
    {
        if (ambience.clip == clip && clip != null && ambience.isPlaying) return;
        if (ambRoutine != null) StopCoroutine(ambRoutine);
        ambRoutine = StartCoroutine(AmbienceFade(clip));
    }

    private IEnumerator AmbienceFade(AudioClip clip)
    {
        float v0 = ambience.volume;
        for (float t = 0f; t < musicFade * 0.5f && ambience.isPlaying; t += Time.unscaledDeltaTime)
        {
            ambience.volume = v0 * (1f - t / (musicFade * 0.5f)); yield return null;
        }
        ambience.Stop(); ambience.clip = clip; ambience.volume = 0f;
        if (clip == null) { ambRoutine = null; yield break; }
        ambience.Play();
        float target = MusicVolume * ambienceVolume;
        for (float t = 0f; t < musicFade; t += Time.unscaledDeltaTime)
        {
            ambience.volume = target * musicDuck * t / musicFade; yield return null;
        }
        ambience.volume = target * musicDuck;
        ambRoutine = null;
    }

    /// <summary>Hạ nhỏ nhạc nền trong một lúc (VD: tiếng súng, lời thoại quan trọng). level 0..1.</summary>
    public static void DuckMusic(float level, float seconds)
    {
        if (Instance == null) return;
        Instance.StartCoroutine(Instance.DuckRoutine(Mathf.Clamp01(level), seconds));
    }

    private IEnumerator DuckRoutine(float level, float seconds)
    {
        musicDuck = level; ApplyVolumes();
        yield return new WaitForSecondsRealtime(seconds);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime)
        {
            musicDuck = Mathf.Lerp(level, 1f, t); ApplyVolumes(); yield return null;
        }
        musicDuck = 1f; ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        if (musicRoutine == null && music[musicActive].clip != null) music[musicActive].volume = MusicVolume * musicDuck;
        if (ambRoutine == null && ambience.clip != null) ambience.volume = MusicVolume * ambienceVolume * musicDuck;
    }

    // ------------------------------------------------------------------ TIẾNG BẤM VÀO ĐỒ VẬT
    private void Update()
    {
        var p = Pointer.current;
        if (p == null || !p.press.wasPressedThisFrame) return;
        if (ClickSoundScenes.Count > 0 && !ClickSoundScenes.Contains(SceneManager.GetActiveScene().name)) { pressTarget = null; return; }
        pressPos = p.position.ReadValue();
        pressWasUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        // Vật 2D ngoài phòng: OnMouseDown đã chạy TRƯỚC Update -> vật nào đang sáng viền (con trỏ đang ở trên) là vật vừa bấm.
        // Vật UI: tìm ngay lúc nhấn (trước khi nút đóng panel làm nó biến mất), phát lúc nhả.
        pressTarget = pressWasUI ? UITargetAt(pressPos) : ItemHoverGlow.Hovered;
    }

    private void LateUpdate()
    {
        var p = Pointer.current;
        if (p == null || pressTarget == null) return;
        bool fire = false;
        if (!pressWasUI && p.press.wasPressedThisFrame) fire = true;            // 2D: phát ngay lúc nhấn (giống OnMouseDown)
        else if (pressWasUI && p.press.wasReleasedThisFrame)                     // UI: phát lúc nhả (giống onClick), bỏ qua nếu là kéo
            fire = Vector2.Distance(p.position.ReadValue(), pressPos) <= clickMaxMove;
        if (!fire) { if (!p.press.isPressed) pressTarget = null; return; }

        GameObject target = pressTarget;
        pressTarget = null;
        if (lastSfxFrame == Time.frameCount) return;                              // script của vật đã tự phát tiếng riêng
        var os = target.GetComponent<ObjectSound>();
        if (os != null && os.clip != null && !os.mute) { Play(os.clip, os.volume); return; }
        string clip = SoundFor(target);
        if (clip != null) Play(clip + "|" + SfxDefault, os != null ? os.volume : 1f);   // thiếu file chất liệu -> tiếng bấm chung
    }

    private static readonly List<RaycastResult> hits = new List<RaycastResult>();

    private GameObject UITargetAt(Vector2 pos)
    {
        hits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = pos }, hits);
        if (hits.Count == 0) return null;
        GameObject top = hits[0].gameObject;
        // giống cách Unity gửi cú bấm: đi ngược lên cha tới vật đầu tiên nhận bấm / kéo
        GameObject h = ExecuteEvents.GetEventHandler<IPointerClickHandler>(top);
        if (h == null) h = ExecuteEvents.GetEventHandler<IPointerDownHandler>(top);
        if (h == null) h = ExecuteEvents.GetEventHandler<IBeginDragHandler>(top);
        if (h == null) { var g = top.GetComponentInParent<ItemHoverGlow>(); if (g != null) h = g.gameObject; }
        if (h == null) return null;
        var sel = h.GetComponent<Selectable>();
        if (sel != null && !sel.IsInteractable()) return null;
        return h;
    }

    /// <summary>Chọn tiếng cho một vật: ObjectSound > nút đóng / mũi tên phòng > mở cận cảnh (giấy hay không) > từ khóa trong tên > loại script > mặc định.</summary>
    public static string SoundFor(GameObject go)
    {
        if (go == null) return null;
        var os = go.GetComponent<ObjectSound>();
        if (os != null)
        {
            if (os.mute) return null;
            if (!string.IsNullOrEmpty(os.soundName)) return os.soundName;
        }
        var pb = go.GetComponent<PanelButton>();
        if (pb != null && pb.target == go && !pb.open) return SfxClose;          // bấm nền tối để đóng panel đọc giấy
        var btn = go.GetComponent<Button>();
        if (btn != null)
            for (int i = 0; i < btn.onClick.GetPersistentEventCount(); i++)
                if (btn.onClick.GetPersistentTarget(i) is RoomManager) return SfxRoom;   // mũi tên xoay phòng

        string n = go.name.ToLowerInvariant();
        string named = null;
        foreach (var row in NameSoundTable)
        {
            for (int i = 1; i < row.Length && named == null; i++)
                if (n.Contains(row[i])) named = row[0];
            if (named != null) break;
        }

        // Vật bấm vào thì MỞ cận cảnh: giấy/sách -> tiếng giấy; còn lại (ngăn kéo, hòm, áo...) -> tiếng mở panel
        bool opensPanel = go.GetComponent<OpenZoomView>() != null || (pb != null && pb.open);
        if (opensPanel) return named != null && named.Contains("cham_giay") ? named : SfxZoom;
        if (named != null) return named;

        if (go.GetComponent<PickableItem>() != null) return SfxPickup;
        if (pb != null) return SfxClose;
        if (go.GetComponent<ItemHoverGlow>() != null) return SfxDefault;
        if (go.GetComponent<Selectable>() != null) return SfxButton;
        return SfxDefault;
    }

    // ------------------------------------------------------------------ TẢI FILE
    /// <summary>"a|b|c": trả file đầu tiên tìm thấy trong folder (Resources). Không có thì null.</summary>
    public AudioClip Load(string names, string folder)
    {
        if (string.IsNullOrEmpty(names)) return null;
        foreach (string raw in names.Split('|'))
        {
            string n = raw.Trim();
            if (n.Length == 0) continue;
            string key = folder + n;
            AudioClip c;
            if (!cache.TryGetValue(key, out c)) { c = Resources.Load<AudioClip>(key); cache[key] = c; }
            if (c != null) return c;
        }
        return null;
    }

    /// <summary>Điền file vào các ô AudioClip đang trống của script trong scene (theo ClipTable).</summary>
    private void FillEmptyClips()
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.Public;
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            if (mb == null) continue;
            System.Type t = mb.GetType();
            if (t.Namespace != null) continue;                                    // chỉ script của game
            foreach (var f in t.GetFields(F))
            {
                if (f.FieldType != typeof(AudioClip) || (AudioClip)f.GetValue(mb) != null) continue;
                string names;
                if (ClipTable.TryGetValue(t.Name + "." + f.Name, out names)) f.SetValue(mb, Load(names, SfxFolder));
            }
        }
    }
}
