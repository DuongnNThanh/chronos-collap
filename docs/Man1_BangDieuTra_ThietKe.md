# Màn 1 – Bảng điều tra, Lõi Năng Lượng (thiết kế + ngữ cảnh dự án)

> **Mục đích file này:** để lần sau mở lại, người đọc (hoặc Claude) hiểu ngay phần việc tiếp theo mà không cần giải thích lại.
> **Trạng thái: ĐÃ VIẾT CODE + HÌNH + TOOL DỰNG (2026-11-24; thêm Phase 2 phòng trái 2026-11-25, mục 5). ND tự bấm menu dựng rồi chơi thử.** Chưa ai chạy thử trong Unity; code đã kiểm tra biên dịch sạch bằng Roslyn của Unity nhưng chưa Play.
> Việc tiếp theo: ND báo kết quả chơi thử, chỉnh theo phản hồi. Phòng trái do ND thiết kế sau.

---

## 1. Việc cần làm: câu đố "Bảng điều tra" ở PHÒNG CHÍNH (`room_center`)

### Luồng chơi (ND đã xác nhận)

1. **Treo 3 kỷ vật lên bảng điều tra.** Người chơi chọn từng kỷ vật trong túi đồ rồi bấm lên bảng để treo vào **3 ghim đỏ có sẵn** ở bên trái bảng (`gim_0`, `gim_0 (1)`, `gim_0 (2)`).
   - Ba kỷ vật: **mảnh đạn** (`manh_dan_vo`), **ruy băng y tá** (`ruy_bang`), **cài tóc** (`cai_toc`).
   - Không phải "lọn tóc": ND đã xác nhận là **cài tóc** (đồ do đố nhiệt độ ở phòng phải cho ra).
   - Treo lên rồi thì bị trừ khỏi túi đồ.
2. **Nối dây.** Dùng **cuộn chỉ đỏ = `kim_chi.png`** (ID `kim_chi`; ảnh cuộn chỉ đỏ sẫm có cây kim). Nhấn giữ trên một kỷ vật rồi kéo sang tờ báo; sợi chỉ đỏ căng theo chuột; thả lên tờ báo thì nối vào **một chiếc ghim mới cắm giữa tờ báo `to_bao`**; thả chỗ khác thì sợi chỉ biến mất. Cần đủ **3 sợi**, mỗi kỷ vật một sợi.
   - Cuộn `kim_chi` đã dùng ở câu đố khâu áo y tá (`NurseCoatPuzzle`), code đó chỉ kiểm tra đang cầm chứ **không xóa khỏi túi**, nên vẫn dùng lại được.
3. **Ba món quá nặng.** Khi sợi thứ 3 nối xong, 3 kỷ vật kéo tuột mọi thứ: **tờ báo + 3 kỷ vật rơi xuống nền nhà** và nằm lại trên sàn, **giống bức tranh ở phòng phải** (`WallPaintingPuzzle`: rơi nhanh dần, đáp xuống sàn, thu dẹt theo chiều dọc như nằm phẳng). **Không lấy lại được**, không cần nhặt. Bảng điều tra **giữ nguyên** (không còn ý "tách đôi").
4. **Lộ Lõi Năng Lượng (Thời Không Kế)** ở ngay phía sau chỗ tờ báo, **rực sáng đỏ sẫm**. Lõi cấp điện cho cả ngôi nhà. Bấm vào thì **nhặt vào túi đồ** (ID dự kiến `loi_nang_luong`).
5. **Nhặt Lõi xong thì ánh sáng giảm.** Chỉ **hơi tối đi**, người chơi vẫn thấy rõ mọi thứ (không phải màn đêm). Lớp tối **giữ lại** cho các phần sau, áp dụng cho cả ba phòng.
6. **Phòng bên TRÁI** (`room_left`): ND sẽ **tự thiết kế sau**. Hiện phòng trái trống. Giờ **không làm gì** cho phòng đó (không thêm mũi tên gợi ý).

### Phụ đề (lời nhật ký của Elias)

- Chỉ là **phụ đề chữ**, không có giọng đọc (có thể để chỗ cho file âm thanh sau, như các hiệu ứng khác).
- Nội dung: **"Cả ba người họ đều bị giết bởi cùng một viên đạn ở Sarajevo."**
- Thời điểm theo câu mới nhất của ND: **hiện khi người chơi đã treo đủ cả 3 thứ lên ghim** (trước khi nối dây). Mô tả ban đầu của ND thì là lúc nối xong sợi thứ 3. **→ Chưa xác nhận lại, hỏi ND một câu trước khi làm.**

### Mình (Claude) tự quyết, ND chưa phản đối (đổi được nếu ND muốn)

- Ba sợi chỉ và chiếc ghim giữa báo **mờ dần** lúc đồ rơi, không rơi theo.
- Độ tối khoảng **25–30%**, là một con số chỉnh được trên component.
- Lõi Năng Lượng chưa có hình: **mình tự vẽ bằng Python** (khối tròn/hình trụ đỏ sẫm có ánh sáng), theo phong cách các vật khác.
- Chiếc ghim mới giữa tờ báo: vẽ cùng phong cách ghim đỏ hiện có (tờ báo đã có sẵn 2 ghim ở hai góc trên).

### Kế hoạch kỹ thuật ban đầu (đã thực hiện, xem mục 1b bên dưới)

- **Ảnh (Python, `tools/`)**: ghim giữa báo, bản nhỏ của 3 kỷ vật để treo trên bảng, Lõi Năng Lượng (+ icon túi đồ), cắt riêng tờ báo nếu cần. Dùng `tools/install_2d.py` (`put()` tạo `.meta` từ mẫu) như `tools/gen_2d_fever_props.py`.
- **Script (`Assets/Scripts/man_1/`)**: gắn kỷ vật lên ghim; kéo sợi chỉ đỏ (vẽ đường chỉ theo chuột); hoạt ảnh rơi (tái dùng cách của `WallPaintingPuzzle`); hiện phụ đề (TMP, font có tiếng Việt); nhặt Lõi (kiểu `NicheJar`); lớp làm tối toàn bộ phòng.
- **Tool dựng scene**: thêm mục menu mới, ví dụ **Chronos > Man 1 > Build Bang Dieu Tra** (hoặc mở rộng `BuildChemistryRoom.cs`), và nhớ quy tắc "mọi vật tương tác phải có `ItemHoverGlow`" (có hàm `EnsureHoverEverywhere`).


### 1b. Đã làm gì (để biết file nào, chỉnh ở đâu)

**Cách dựng:** mở scene có phòng chính (hiện `Man_1_Chem`; cần có `to_bao_0`, `gim_0`, `gim_0 (1)`, `gim_0 (2)`, Canvas), chờ Unity biên dịch xong, chạy menu **Chronos > Man 1 > Build Bang Dieu Tra (Bao + Loi nang luong)**, rồi Ctrl+S. Tool xóa-dựng lại các đối tượng của nó (`bang_dieu_tra`, `bdt_ghim_giua`, `DimOverlay`, `Subtitle`), nên chạy lại nhiều lần được.

**Hình (Python):** `tools/gen_bang_dieu_tra_assets.py` sinh vào `Assets/Sprites/man_1/`: `bdt_ghim_giua` (ghim giữa báo), `bdt_treo_manh_dan` / `bdt_treo_ruy_bang` / `bdt_treo_cai_toc` (kỷ vật có dây treo hình tam giác, đỉnh dây = điểm ghim), `loi_nang_luong` (Lõi, cũng là icon túi đồ), `bdt_loi_glow` (vầng sáng đỏ).

**Script (`Assets/Scripts/man_1/`):**
- `EvidenceBoardPuzzle` – bộ não: các pha Hanging → Connecting → Collapsing → Collapsed → CoreTaken. Tham số chỉnh được: `subtitleTiming` (`WhenAllHung` mặc định / `WhenLastThreadConnected`), `subtitleText`, `subtitleSeconds`, dải nền nhà `floorMinX/MaxX/TopY/BottomY` (toạ độ local của nền phòng, 100 px = 1 đơn vị; sàn nằm ở y ≈ -6.5…-7.7), `gravity`, `newspaperFlatScale`, `keepsakeFlatScale`, `hangApexInset`, các `AudioClip` để trống.
- `BoardPinSlot` (trên 3 ghim: bấm để treo), `BoardHungItem` (trên ảnh kỷ vật treo: nhấn giữ để kéo chỉ), `RedThread` (sợi chỉ = chuỗi SpriteRenderer, không cần material), `EnergyCorePickup` (nhặt Lõi), `WorldPointer` (đọc chuột bằng Input System), `SubtitleUI`, `DarkenOverlay` (`dimAlpha` mặc định 0.28).
- Tool: `Assets/Editor/BuildBangDieuTra.cs`.

**Hành vi đã cài (khớp mục 1):** treo = chọn kỷ vật trong túi rồi bấm ghim (món bị trừ khỏi túi, đung đưa nhẹ); đủ 3 món thì hiện phụ đề; phải đang cầm `kim_chi` mới kéo được sợi chỉ, chỉ kéo được SAU khi đủ 3 món; thả lên vùng tờ báo thì chỉ nối vào ghim giữa báo, thả chỗ khác thì chỉ biến mất; sợi thứ 3 nối xong → dây căng + rung ~0.9 s → báo + 3 kỷ vật rơi xuống sàn (nằm dẹt, hơi nghiêng, vị trí hơi ngẫu nhiên) → dây mờ đi → Lõi lộ ra và nhấp nháy → nhặt Lõi thì chập chờn vài nhịp rồi tối ~28%. Trạng thái giữ khi xoay phòng.

**Rủi ro/chưa kiểm chứng khi chơi:**
- Phụ đề dùng font TMP mặc định; nếu tiếng Việt hiện ô vuông thì phải gán font có dấu tiếng Việt cho object `Subtitle`.
- Kích thước hit-box ghim (0.7×0.7) và vị trí ghim giữa báo (cách tâm báo +0.25 theo trục y) chưa thử bằng tay.
- Mỗi kỷ vật ~1.0 đơn vị chiều cao treo dưới ghim; ghim cách nhau 1.36 / 1.63, đã chừa chỗ nhưng chưa nhìn thấy trên màn hình.
- Chưa có âm thanh; chưa có lối dẫn sang phòng trái.


### 1c. Tờ giấy vẽ bút chì gợi ý (ND thêm 2026-11-25)
- Trên bàn phòng chính, **bên trái cuốn sách**: tờ giấy vẽ bút chì (`giay_phac_hoa`, con của `can_phong_chinh_0`). Bấm vào: phóng to (`PencilHintZoom_Panel`, bấm ra ngoài tờ giấy để đóng). Không chữ hướng dẫn.
- Nội dung: 3 kỷ vật (mảnh đạn pháo, ruy băng y tá, kẹp tóc) treo trên 3 ghim đỏ ở cột trái + tờ báo bên phải + 3 nét chì ĐỎ nối từ 3 ghim sang ghim giữa tờ báo.
- Ảnh: `python tools/gen_pencil_hint.py` (vẽ lại từ chính ảnh các kỷ vật và tờ báo bằng hiệu ứng bút chì) → `giay_phac_hoa.png` (bản to) + `giay_phac_hoa_ban.png` (nằm trên bàn, phối cảnh). Dựng: menu **Chronos > Man 1 > Build Giay Phac Hoa (goi y bang dieu tra)** (giữ vị trí nếu đã kéo tay).

## 4. Cuốn sách + 3 tờ giấy cốt truyện (đã làm 2026-11-24)

Bấm cuốn sách `cuon_sach_0` (phòng chính) thì mở panel zoom `BookNote_Panel` (ảnh `chem_book_note`). Sách chỉ chứa **nửa đầu mỗi câu**, kết thúc bằng "…"; **nửa sau nằm trên 3 tờ giấy** người chơi tìm ở 3 chỗ khác nhau (chỉ để ĐỌC, không nhặt):

| Nơi tìm | Ảnh | Nội dung |
|---|---|---|
| Sách (nửa đầu) | `chem_book_note` | "Vợ tôi, từng là y tá chiến trường…" / "Em trai tôi từng làm việc tại lò luyện kim…" / "Con gái tôi yếu từ nhỏ. Dịch cúm tràn tới, thuốc cạn dần. Giờ kỷ vật duy nhất của nó là chiếc kẹp tóc…" |
| Tờ giấy trong **hòm khóa mật khẩu 1916** (về người vợ) | `giay_hom_khoa` (zoom) + `giay_hom_khoa_cat` (vùng bấm) | tiêu đề "Tử nạn tại trạm xá tiền tuyến" (có sẵn trong hình nền hòm) + "…chết trong đống đổ nát của bệnh viện bị pháo kích, tay vẫn che cho một thương binh." |
| Mảnh giấy trong **vỏ đạn pháo** (về người em) | `item_to_giay` | "Quân đội bắt nhà máy chuyển sang đúc vỏ đạn. Kiệt sức, bị bóc lột, nó bị cuốn vào cỗ máy." |
| Tờ giấy trong **lọ niêm phong sáp** (về người con) | `item_don_thuoc` | giữ dạng phiếu thuốc trống có dấu "CHỈ ƯU TIÊN CHO QUÂN ĐỘI", chữ viết tay: "thuốc còn lại chỉ dành cho quân đội. Con bé không qua khỏi." |

- Hình do `tools/gen_story_notes.py` sinh (tờ trong lọ vẽ ở `tools/gen_2d_fever_props.py`, hằng `PRESCRIPTION_TEXT`). Sửa chữ thì sửa các hằng đầu file rồi chạy lại script.
- Tờ giấy trong hòm là **hình vẽ sẵn trong ảnh nền `bentronghop.png`**, nên cần menu **Chronos > Man 1 > Build Giay Trong Hom Khoa (to ve nguoi vo)** (`Assets/Editor/BuildStoryNotes.cs`) để thêm vùng bấm đúng hình tờ giấy và panel zoom `ChestPaperZoom_Panel`. Ba nơi còn lại chỉ đổi ảnh nên **không cần dựng lại**.
- **Cuốn sách: toàn bộ chữ nằm trên MỘT trang (trang trái), trang phải để trống** (ND yêu cầu; ND gõ "một phòng", mình hiểu là "một trang").
- **Panel đọc giấy/sách chỉ đóng khi bấm RA NGOÀI tờ giấy** (tờ giấy, con tên "Note", chặn chuột). Cài trong `PanelButton` (target = chính panel): giấy chặn chuột + bỏ qua click 0.3 s đầu sau khi mở để cú bấm mở panel không làm nó đóng ngay (lỗi "tự tắt" ND gặp). Không cần dựng lại scene.
- Gợi ý axit trong sách cũ ("lấy nước tiểu, thuốc tím, nước") đã **bỏ**; tờ công thức dán trên bàn ở panel pha chế vẫn còn.
- Chưa chắc/chưa hỏi ND: giữ tiêu đề "Tử nạn tại trạm xá tiền tuyến" trên tờ trong hòm; tờ trong lọ giữ dạng phiếu thuốc hay đổi thành mảnh nhật ký; câu của người con ("thuốc còn lại…" hay "chỗ còn lại…": ND viết hai lần khác nhau, đang dùng "thuốc còn lại").


## 5. PHASE 2 – Phòng bên TRÁI: máy thời gian, kén bướm, Sudoku (đã viết code 2026-11-25, chưa Play thử)

**Dựng:** menu **Chronos > Man 1 > Build Phong Trai (Phase 2)** (`Assets/Editor/BuildLeftRoom.cs`), rồi Ctrl+S. Hình/dữ liệu do `python tools/gen_phase2_assets.py` sinh (đã chạy): tách nền xanh kén bướm (4 trạng thái, đã căn chồng khớp giá sắt) và cánh tay giơ lên, tách mạch máu khỏi `canh_tay_zoom`, vẽ dao mổ/ống thủy tinh/bình, bài Sudoku (`Assets/Scripts/man_1/SudokuData.cs`, 44 ô trống, nghiệm duy nhất) và hằng số vị trí (`Assets/Editor/Phase2Layout.cs`). Ảnh gốc ND cung cấp trong `Assets/Sprites/man_1/phong_trai/`: `man_trai`, `ken_buom` (lưới 2x2), `canh_tay_zoom`, `canh_tay_nen_xanh`, `ban_dieu_kien`.

**Phòng trái TỐI cho tới khi lắp Lõi (ND yêu cầu 2026-11-25):** khi vào phòng trái mà chưa lắp Lõi Năng Lượng thì cả phòng gần như đen (lớp `phong_trai_toi`, alpha ~0.94, chỉ có lỗ sáng quanh ổ cắm tròn và một quầng đỏ nhỏ thở chậm), **chưa bấm/nhặt được gì**: mọi vùng bấm và vật nhặt bị khóa (`LeftRoomManager.lockedUntilPower`), chỉ ổ cắm dùng được. Lắp Lõi xong thì đèn chập chờn rồi bật sáng cả phòng và mọi thứ mới dùng được. Lớp tối này nằm riêng với lớp làm tối 28% toàn game (`DarkenOverlay`).

**Luồng chơi (khớp lời ND):**
0. (Phòng đang tối) Cầm Lõi bấm ổ cắm tròn → bật đèn, từ đây làm được các bước sau (thứ tự bước 5 bên dưới thực ra nằm đầu tiên).
1. Nhặt trên sàn: **dao mổ**, **ống thủy tinh**, **bình rỗng** (vị trí bình rỗng do mình tự chọn vì ND bảo phòng trái chưa thiết kế).
2. Bấm **kén** (đứng trên bàn nhỏ bên trái) → phụ đề "Cần nuôi sống nó bằng máu tươi." và **cánh tay giơ lên** ở đáy màn hình; bấm cánh tay → panel zoom `ArmZoom_Panel`: cầm dao mổ bấm mạch máu → rạch, máu chảy; cầm ống thủy tinh bấm vũng máu → hứng được **ống máu** (`ong_mau`). **Có ống máu rồi thì cánh tay biến mất hẳn** (bấm kén cũng không hiện nữa).
3. Cầm **ống máu bấm thẳng vào KÉN** → máu rơi từ trên xuống thân kén (không còn sợi tơ, không đổ vào phễu) → kén đập thình thịch → nứt → bướm bung cánh → bướm rơi → **dầu đen rỉ ra từ thân bướm**, nhỏ giọt xuống bàn.
4. Cầm **bình rỗng bấm kén** → hứng dầu đen **như hứng máu** (bình rỗng đổi thành `binh_dau_den`).
5. Cầm **Lõi Năng Lượng** (`loi_nang_luong`, lấy từ bảng điều tra ở phòng chính) bấm **ổ cắm tròn** → Lõi cắm vào, đèn chập chờn rồi bật sáng.
5b. Cầm **bình dầu đen bấm PHỄU** (trên bình thủy tinh) → rót vào, dầu dâng lên **15%** bình thủy tinh (đã BỎ hai bước van đáy bình và ống làm mát).
6. Đã có điện + đã đổ dầu vào phễu → bấm **bảng điều khiển** → màn **Sudoku 9x9** chuẩn (nhiều ô trống) trong khung màn hình tối. Điền đúng thì khóa ô, sai thì nháy đỏ. Phía trên là chuỗi 12 ký tự `?-0-?-0-?-?-0-?-?-?-?-?` (10:40 28/06/1914): ba số 0 hiện sẵn, 9 chữ số còn lại **mở khóa THEO CHỮ SỐ**: giải đúng một ô có số d thì chữ số d mới hiện trong chuỗi (mỗi ô đúng mở một vị trí còn ẩn của chữ số d, từ trái sang phải; số 3/5/7 không có trong mã nên không mở gì). Mở hết chuỗi thì hiện ngày giờ + nút đỏ (không cần điền hết lưới). Số người chơi bấm hiện ngay trong ô bằng màu xanh lam (khác xám của ô có sẵn), đúng thì khóa thành xanh lá, sai thì nháy đỏ rồi xóa. Bài Sudoku hiện có đủ ô trống cho mọi chữ số cần mở (1x3, 4x2, 2/8/6/9 mỗi số 1). Điền hết → chuỗi thành "10:40  28/06/1914" + nút đỏ nhấp nháy.
7. Bấm nút đỏ → rung camera + ánh sáng trắng nuốt cả màn hình trong ~3 s, trắng xóa 2 s, rồi phát `onTimeTravel` và (nếu `nextSceneName` không rỗng) chuyển scene Phase 3.

**Script:** `LeftRoomManager` (bộ não, mọi cờ trạng thái + hiệu ứng), `LeftRoomHotspot`, `ArmZoomPanel`, `SudokuPanel` (giao diện dựng bằng code lúc mở lần đầu), `SudokuData` (sinh tự động), tái dùng `RedThread` (sợi tơ), `SubtitleUI`, `PickableItem`, `ItemHoverGlow`, `WorldPointer`.

**Chưa chắc / quyết định mình tự đưa ra (sửa được):**
- `nextSceneName` để TRỐNG (chưa biết Phase 3 là scene nào) → hiện chỉ trắng 2 s rồi dừng.
- Phòng trái dùng khung giống phòng chính (không phóng 1.2 như phòng phải) để còn thấy sàn nhà.
- Vị trí các vùng bấm trên máy (phễu, van, ống, ổ cắm, bảng điều khiển) đo bằng mắt từ `man_trai.png`; ND chỉnh trong editor nếu lệch.
- Mở khóa chuỗi theo tỉ lệ ô điền (thay vì từng ô gắn với một ký tự). Muốn kiểu "ô đặc biệt mở ký tự" thì phải đổi `SudokuPanel.RevealCode`.
- Mảnh trắng nhỏ trong bình thủy tinh của `man_trai.png` (nét Gemini) chưa xóa; dấu sao Gemini ở góc dưới phải các ảnh nền cũng còn.

---

## 6. PHASE 3 – Sarajevo 1914: sửa đồng hồ + đổi chỗ đám đông (đã viết code 2026-11-25, chưa Play thử)

**Scene riêng `Assets/Scenes/Man_1_1914.unity`** (vẫn thuộc Màn 1, là phần khác với khung cảnh đường phố Sarajevo 28/6/1914 trước lúc thái tử bị ám sát). Cuối Phase 2 chuyển sang đây (`LeftRoomManager.nextSceneName = "Man_1_1914"`, đặt trong `BuildLeftRoom.cs`); cuối Phase 3 chuyển sang `Man_2` (`Man1914Manager.nextSceneName`). Tool dựng: menu **Chronos > Man 1 > Build Man 1914 (Phase 3)** (`Assets/Editor/BuildMan1914.cs`): tự tạo/mở scene, dựng trên prefab `core_system` (Canvas, túi đồ, EventSystem, GameManager), ẩn mũi tên chuyển phòng, thêm `Man_1_1914` + `Man_2` vào Build Settings, tự lưu scene.

**Bối cảnh lịch sử (đã tra):** 28/6/1914; bom của Čabrinović trượt khoảng 10:10; đổi lộ trình mà không báo tài xế, xe rẽ nhầm ở cầu Latin rồi dừng/lùi quay đầu ngay chỗ Princip đứng (góc tiệm Schiller, góc Appel Quay – phố Franz Josef); phát súng ~10:45–10:55. Game giữ: kẻ ám sát đứng sát cửa tiệm bên phải hàng người, xe đang lùi đi (nên "đoàn xe sắp rời khỏi"). Gregor Vance, Richter, tên sát thủ là nhân vật hư cấu (không đặt tên, không vẽ giống người thật).

### Câu đố 1 – thay đổi quá khứ
1. Bấm tên sát thủ: hắn lấy đồng hồ xem, thì thầm "10:45", làm rơi đồng hồ; **một bánh răng của chính chiếc đồng hồ đó văng ra** (không phải bánh răng của người em trai – ND đã đính chính). Nhặt bánh răng vào túi (`Man1914Hotspot` loại Gear, cùng cách bấm với đồng hồ; id `banh_rang_dong_ho`; nếu không nhặt được thì Console ghi lý do `[Man1914] ...`).
2. **Bấm đồng hồ rơi trên đường = nhặt vào TÚI ĐỒ** (id `dong_ho_sat_thu`, icon `dong_ho_icon`). Muốn sửa thì **bấm đồng hồ TRONG TÚI ĐỒ** (chọn ô đồ; `Man1914Manager.Update` phát hiện rồi mở `Watch_Panel` / `WatchRepairPanel` và tự bỏ chọn). Kim giây quay đi quay lại, lật mặt sau. Bấm X đóng được, đồng hồ vẫn ở trong túi, bấm lại để mở. Bánh răng và đồng hồ nhặt theo thứ tự nào cũng được.
3. **Mặt sau:** 10 trục = trục `0` ở tâm + vòng trục `1..9` theo chiều kim đồng hồ từ phía trên; tâm kề cả 9 trục vòng, trục vòng kề tâm và hai trục bên cạnh. 9 bánh răng khác cỡ (bánh k nhỏ → lớn), 1 trục trống. **Chỉ bấm được bánh nằm cạnh trục trống** (trượt vào trục trống). Bánh vừa rời trục để lộ **vết dầu mỡ** (đúng hình/cỡ bánh thuộc trục đó, ở lại sau khi lộ). Đích: bánh k ở trục k, trục trống ở tâm.
   Xáo trộn cố định (trục 0..9): `2,1,4,5,_,6,7,8,3,9` (bánh 1 và 9 đã đúng chỗ), **ngắn nhất 10 bước** (đã kiểm tra bằng máy: BFS). Đường giải mẫu: bánh5 3→4, bánh4 2→3, bánh2 0→2, bánh3 8→0, bánh8 7→8, bánh7 6→7, bánh6 5→6, bánh5 4→5, bánh4 3→4, bánh3 0→3.
4. Xong thì các bánh ăn khớp quay; cầm bánh răng rơi ra, bấm vào trục tâm: lắp vừa khít nhưng nặng hơn nên đồng hồ chậm. Lật mặt trước, **bấm núm vặn** (đầu đồng hồ) để lùi kim phút 10:45 → 10:44. Panel đóng.
5. Lúc đánh rơi đồng hồ nhân vật chính chỉ nói **"Tôi sẽ giúp anh."** (phụ đề); trong panel sửa đồng hồ KHÔNG có chữ (trừ gợi ý khi bấm trục tâm mà chưa cầm bánh răng). Sửa xong: **panel chỉ đóng lại** (không chữ), đồng hồ vẫn ở trong túi; tên sát thủ nói (bóng thoại) **"Anh đã sửa xong rồi ư? Cảm ơn anh."**; đồng hồ giờ đã chạy nên bấm vào nó trong túi đồ **không mở lại mặt đồng hồ** nữa, chỉ chọn/phóng to ô đồ như mọi món khác; người chơi **cầm đồng hồ (ô đang phóng to) rồi bấm vào tên sát thủ** để **trả cho hắn**: đồng hồ rời túi, hắn cúi xuống xem giờ rồi ngẩng lên. **Xe thái tử chạy qua** (từ điểm xa xuống điểm gần, to dần) và ~2 s sau hắn **rút súng**: tư thế rút rồi tư thế ngắm. Phụ đề: xe sắp rời khỏi đoạn đường, hắn vội rút súng nhưng phía trước có quá nhiều người che tầm nhìn. Sau đó mở khóa câu đố 2.
   **Chống kẹt:** `WatchRepairPanel` báo `Man1914Manager.OnWatchRepaired()` TRƯỚC khi tắt panel; các cảnh dài chạy qua `Safe(...)` (nếu có lỗi thì ghi log `[Man1914]` và mở khóa, không kẹt màn); ở giai đoạn `Repaired`, cầm đồng hồ trong túi rồi bấm vào hắn mới chạy phần trả đồng hồ (`Update` chỉ mở panel ở giai đoạn `Picked`). `InventoryManager.RemoveItem(id)` lấy vật ra khỏi túi theo ID.

### Câu đố 2 – ngăn cản tầm nhìn (đổi chỗ đám đông)
- 5 người trên vỉa hè, trái → phải. Số theo đề: **1 cảnh sát, 2 cô gái cầm ô, 3 phụ nữ cầm hoa, 4 đứa bé, 5 đàn ông cao (Gregor Vance)**. Xuất phát **`1-5-3-4-2`** (cảnh sát, cao, hoa, bé, ô). **Bố cục (ND chốt 2026-11-26, lần 3):** 5 người dàn ở **khoảng trống vỉa hè BÊN TRÁI**, dọc theo lề đường (phía trước đám đông vẽ sẵn), **số 1 xa nhất (trên) → số 5 gần màn hình nhất (dưới, sát lề đường)**, quay mặt sang phải về phía đường (ảnh gốc, `faceLeft` = tắt); tên sát thủ **nhỏ hơn** (hệ số 0.85 thay vì 1.25), đứng SAU hàng người (phía vỉa hè, xa đường hơn) ở khoảng trống dưới-trái. Tỉ lệ người tự to khi đổi chỗ lại gần, nhỏ khi ra xa (theo y). 5 người + sát thủ + xe + 2 cảnh sát cùng thứ tự vẽ `crowdSortingOrder` = 5, ai gần camera hơn vẽ đè lên (z theo độ sâu). 2 cảnh sát chạy vào từ mép trái. Menu **Chronos > Man 1 > Man 1914 - Xep hang nguoi sat le duong** chỉ xếp lại các vị trí này (có sao lưu), không dựng lại gì khác.
- Lần bấm đầu sau khi trả đồng hồ: nhân vật chính nói đoạn "Mọi người chắn hết tầm nhìn của tôi rồi..." (mở khóa đổi chỗ). Sau đó: bấm 1 người = chọn (người nhích lên) + người đó nói câu quy tắc của mình; bấm người thứ hai = đổi chỗ (**không cần đứng cạnh nhau**, ND đã bỏ luật "chỉ đổi cạnh nhau"). Đổi sai quy tắc: hai người rung lên, không đổi, người vi phạm nói câu phản đối.
- **4 quy tắc** (luật 4 do Claude thêm để câu đố dài hơn, ND chưa phản đối): ① cảnh sát KHÔNG đứng cạnh người cầm hoa (dị ứng phấn hoa); ② mẹ con (hoa + bé) luôn đứng cạnh nhau; ③ cô gái cầm ô KHÔNG đứng cạnh người cao ("hay bị chạm đầu"); ④ cô gái cầm ô luôn ở **bên phải** người cầm hoa (số lớn hơn, gần camera hơn; che ô cho hai mẹ con).
- **Thắng:** đàn ông cao ở **vị trí thứ 5** = ô ngoài cùng bên phải = **gần camera nhất**, ngay trước tên sát thủ (đúng đề gốc: "tên sát thủ nhắm bắn qua đầu người đứng vị trí thứ 5"). Các vị trí đánh số 1..5 từ XA tới GẦN (trên màn hình trái -> phải).
- **Kết:** phát súng đúng lúc người cao vừa bước tới (chớp trắng, rung cam), Vance ngã; **đoàn xe thái tử vẫn chạy tiếp ra khỏi đoạn đường** (`carExitSeconds` = 7 s). Cảnh sát số 1: "Ngài Vance! Đại sứ Gregor Vance bị trúng đạn! Hãy bắt lấy kẻ cầm súng!".
- **Bắt giữ (ND thêm 2026-11-25):** **2 cảnh sát MỚI** chạy vào từ mép trái (nhún, nghiêng qua lại; điểm xuất phát `canh_sat_a_vao` / `canh_sat_b_vao` kéo được trong Scene view). Cảnh sát B chạy phía trước hàng người, tới trước, túm khuỷu tay xa của hắn: hắn đổi sang tư thế **bị bẻ quặt 2 tay ra sau lưng** (`sat_thu_bi_bat`), giật người, **khẩu súng rơi xuống đất** (`sung_roi`); B nói "Đứng yên! Không được nhúc nhích!". Cảnh sát A chạy phía sau hàng người, đứng bên phải hắn (ảnh lật, quay mặt sang trái) túm bắp tay gần. Hắn: "Buông tôi ra!". Chỗ đứng cuối của cảnh sát tự tính để bàn tay (`ban_tay`) chạm đúng điểm `diem_bi_tum_a/b` trên người hắn. Hình mới vẽ bằng `tools/gen_man1914_arrest.py` (cảnh sát vươn tay = `canh_sat_bat`). Sau đó Vance: "Nói với Richter... hòa bình... Không phải sự yếu hèn... Nếu tôi chết... con quái vật trong nó... sẽ nuốt chửng cả thế giới." Nhân vật chính bị kéo về thực tại (trắng xóa) rồi sang Màn 2 (`UnlockedLevel` = 2).

### File Phase 3
- Ảnh gốc Gemini (ND tạo) trong `Assets/Sprites/man_1/man_1914/`: `nen_1914`, `man_5_nguoi`, `sat_thu`, `dong_ho`, `xe_thai_tu`. **Python `tools/gen_man1914_assets.py`** cắt nền xanh ra: `nguoi_cao`, `phu_nu_hoa`, `be_trai`, `canh_sat`, `co_gai_o`, `sat_thu_xem/ngang`, `xe_cat`, `nen_1914_sach` (bỏ ngôi sao Gemini), dựng lại `dong_ho_dong` (mặt số + quai), `dong_ho_lung` (vanh + đĩa đồng trống), `dong_ho_icon` (có kim), tự vẽ `banh_rang_1..10`, `vet_dau_1..10`, `truc_banh`, `kim_gio/phut/giay/tam`, `fx_no_sung`, và ghi hằng số bố cục vào `Assets/Editor/Man1914Layout.cs` (tự sinh, không sửa tay).
- Code: `Assets/Scripts/man_1/Man1914Manager.cs` (toàn bộ luồng + 4 quy tắc `Violation`), `WatchRepairPanel.cs`, `CrowdPerson.cs`, `Man1914Hotspot.cs`.
- Bố cục (px nền 2752x1536, **nền đã được ND lật trái-phải**: vỉa hè + tiệm bên TRÁI, sông + cầu bên PHẢI, đường chéo lên phía trên-trái; nền mới `nen_1914 (2).png` đã có sẵn đám đông nhỏ, mình tạo bản bỏ ngôi sao Gemini `nen_1914_sach.png` và dùng bản này):
  - **5 người xếp xiên theo mặt đường** (từ xa/trên-trái đến gần/dưới-phải): người số 1..5 ở `(400 + 170m, 1110 + 45m)` với m = 0..4; tỉ lệ theo phối cảnh `(y-730)/(1240-730)` nhân 1.15 (người số 5 to nhất, cao khoảng 520-570 px); người gần vẽ đè người xa (Sorting Order 3..8 theo y). Ô logic s = m (mảng `slots` theo thứ tự xa -> gần).
  - **Tên sát thủ** chân (1152, 1245), **ngay sau người thứ 5** (người gần nhất, chân 1080,1290; hắn xa hơn một chút và lệch phải về phía đường để còn bấm được), **quay mặt sang PHẢI** (hướng gốc của ảnh, nhìn ra đường nơi xe chạy tới), Sorting Order 2. Hắn **rút súng**: tư thế `sat_thu_rut` (kéo súng khỏi áo, 0.45 s) rồi `sat_thu_ngam` (giơ súng ngắm), vẽ bằng Python từ chính ảnh `sat_thu_ngang` (xóa tay đút túi, vẽ tay mới cầm khẩu súng ngắn kiểu Browning). Chớp súng hiện ở đầu nòng.
  - Đồng hồ rơi (1200, 1236), bánh răng (1178, 1274): ngay chân sát thủ, về phía đường.
  - **Xe** (`xe_thai_tu_2.png`, nhìn 3/4, **đầu xe hướng 5 giờ, đuôi hướng 11 giờ**) chạy **TIẾN** theo đường: (1050, 860) -> (1600, 1080) trong 12 s (to dần theo phối cảnh) rồi dừng "sắp rời khỏi đoạn đường"; khi nổ súng xe chạy nốt ra khỏi màn hình ở (2350, 1380).
  - Hình học thị giác: hàng người chạy dọc mép đường về phía người xem, cùng hướng xe chạy tới; tên sát thủ nép sau người gần nhất (thứ 5) nên khi người cao đứng ở vị trí 5 thì che hắn.
  - Sorting order thế giới: nền 0, xe 1, sát thủ 2, người 3..8 (theo y), đồng hồ/bánh răng 4, chớp súng 5 (tất cả < 10, đúng luật Canvas).
- **Bố cục do ND chỉnh bằng tay được GIỮ khi dựng lại:** tool **Build Man 1914 (Phase 3)** ghi nhớ vị trí (theo tên đối tượng) của 5 người (`canh_sat`, `co_gai_o`, `phu_nu_hoa`, `be_trai`, `nguoi_cao`), `sat_thu`, `dong_ho_roi`, `banh_rang_roi` (cả tỉ lệ) và 3 điểm đường xe `xe_diem_bat_dau/gan/ra` rồi đặt lại sau khi dựng. Muốn về bố cục mặc định: menu **Build Man 1914 - dat lai bo cuc mac dinh**.
- **Phối cảnh tự động khi chơi** (`Man1914Manager.ApplyDepth`, mỗi frame): tỉ lệ nhân vật và sát thủ = tỉ lệ gốc x 1.15 x `(horizonY - y) / (horizonY - referenceY)`, nên **người đi lại gần (y thấp) thì to lên, ra xa (y cao) thì nhỏ đi**, kể cả LÚC ĐANG đổi chỗ. Thứ tự vẽ cũng theo y (người gần vẽ đè người xa, Sorting Order 3..8). `horizonY` = y điểm tụ của đường (730 px), `referenceY` = y chuẩn (1240 px). Xe cũng tự to/nhỏ theo y (`carBaseScale`, `carReferenceY`).
- **5 ô đứng = vị trí 5 người trong scene** (lúc bắt đầu chơi, `slots[s]` lấy vị trí người đang đứng ở ô s): muốn đổi bố cục chỉ cần kéo 5 người trong Scene view (kéo `slot_*` không có tác dụng).
- **Bóng thoại:** lời của sát thủ và của 5 người (thì thầm 10:45, "Cảm ơn anh", câu quy tắc của từng người, câu phản đối khi đổi sai, lời cảnh sát, lời cuối của Vance) hiện **trên đầu người nói** (`SpeechBubble.cs`, trong Canvas, theo người nói). Bấm người/sát thủ trước khi xe tới cũng là bóng thoại riêng của họ (ví dụ cảnh sát "Giữ trật tự! Đoàn xe của thái tử sắp tới rồi.", sát thủ "Đừng làm phiền tôi, tôi đang chờ đoàn xe."). Lời kể và lời nhân vật chính (không có hình: "Chiếc đồng hồ hỏng rồi...", "Mọi người chắn hết tầm nhìn...") vẫn là phụ đề ở cuối màn (`SubtitleUI`).
- Âm thanh: các `AudioClip` bỏ trống (rơi, súng, đổi chỗ, từ chối trên `Man1914Manager`; trượt, cạch, lắp trên `WatchRepairPanel`).
- Chưa Play thử (không chạy được Unity). Cần xem: tỉ lệ nhân vật/xe so với nền, vị trí đồng hồ + bánh răng rơi, hướng nhìn của sát thủ (lật bằng scale âm), độ khó bấm đồng hồ nhỏ, thời lượng phụ đề.

## 2. Ngữ cảnh dự án (để hiểu nhanh)

**Game:** "Chronos Collapse", point-and-click escape-room 2D, tiếng Việt, Unity 6 (6000.6.0f1). Có 5 màn (`Man_1`…`Man_5`). Màn 1 đang làm trong scene **`Assets/Scenes/Man_1_Chem.unity`** (scene `Man_1.unity` chưa có các panel hóa học/đố nhiệt độ).

**Cấu trúc phòng:** `RoomManager` bật/tắt 3 phòng `room_left` / `room_center` / `room_right` (mũi tên ◀ ▶ trên màn hình, xoay vòng). Camera `core_system` prefab: ortho size 8 đặt ở gốc. Canvas 1920×1080, thanh túi đồ 6 ô nằm bên phải (~10.5% bề ngang), `InventoryManager` (chọn món, `IsHoldingItem`, `ConsumeSelectedItem`).

**Phòng chính (`room_center`)** có: nền `can_phong_chinh_0`, bảng điều tra, tờ báo `to_bao_0` (vị trí world 1.88, 2.06), 3 ghim `gim_0`… (x≈-3.1; y = 3.94 / 2.58 / 0.95), áo y tá `nursecoat_0`, cuốn sách `cuon_sach_0`, ngăn kéo `ngan_keo_3_0`, hòm khóa `hom_khoa_0`.
Nhiều sprite là **ảnh toàn khung 2752×1536** có vật nằm sẵn đúng vị trí; muốn biết vị trí thật thì xem vùng không trong suốt (bbox). Ví dụ `to_bao.png` bbox (1359,412)-(1805,778); `gim.png` là 3 ghim xếp dọc (x≈1089–1122, y≈343–739).

**Đã làm xong ở phòng phải (`room_right`):** câu đố axit (`ChemistryPuzzleManager`), kéo bức tranh bỏ xuống sàn (`WallPaintingPuzzle`) lộ hốc có lọ sáp (`NicheJar`, ID `lo_sap`), đố nhiệt độ (`FeverPuzzleManager`: bấm ▲ = +3 độ, ▼ = −2 độ từ 36°C, cần đúng 41°C giữ 3 giây; nút KHÔNG ghi số, người chơi tự tìm quy luật), lọ úp ngược trên kiềng, sáp tan, đổ ra **cài tóc (nhặt được)** và **tờ đơn thuốc (chỉ đọc, không nhặt)**.

**ID vật phẩm:** `manh_dan_vo`, `ruy_bang`, `cai_toc`, `dan_phao`, `lo_sap`, `kim_chi`, (`loi_nang_luong` dự kiến).

---

## 3. Quy ước và bài học khi làm việc (rất quan trọng)

- **ND tự bấm menu dựng scene.** Claude chỉ sửa file (code, tool, ảnh). **Không sửa tay file scene `.unity` (YAML)** vì dễ hỏng. Scene dựng bằng tool trong editor: menu **Chronos > Man 1 > Build Phong Phai (Pha che HNO3)** (file `Assets/Editor/BuildChemistryRoom.cs`). Chạy xong nhớ **Ctrl+S**.
- Tool **xóa rồi dựng lại** các đối tượng của nó → chỉnh tay vị trí/kích thước các vật đó sẽ **mất** khi chạy lại. Báo ND nếu cần giữ chỉnh sửa nào.
- Trước khi bấm menu: Unity phải **biên dịch xong** (không lỗi đỏ ở Console, không ở chế độ Play).
- **Đừng tự dựng bằng Unity batch trên bản sao project nếu không cần:** rất chậm (khoảng 13 phút vì phải import lại từ đầu) và dễ hỏng (nếu thư viện Library cũ lệch, script bị nhúng thẳng vào file scene). Nếu bắt buộc: xóa `Library` của bản sao, import hết, rồi mới chạy `-executeMethod BuildChemistryRoom.BuildBatch`, kiểm tra scene không có `MonoScript:` nhúng, và **tạo sẵn file `.cs.meta` với GUID cố định** cho script mới (nếu không GUID sẽ lệch giữa bản sao và project thật).
- **Chỉ dùng Input System mới** (`activeInputHandler: 1`): đọc chuột/phím bằng `Mouse.current` / `Keyboard.current` trong `#if ENABLE_INPUT_SYSTEM`; không dùng `Input.GetKey`. Vật trong world bấm bằng `OnMouseDown` (có kiểm tra `EventSystem.IsPointerOverGameObject`); vật UI dùng `IPointerClickHandler`.
- **Không hiện chữ hướng dẫn** khi chơi (người chơi tự tìm quy luật). Chỉ có phụ đề cốt truyện. Âm thanh: để trống các `AudioClip`, ND kéo clip vào sau.
- **Mọi vật tương tác phải có `ItemHoverGlow`** (file `Assets/Scripts/core/ItemHoverGrow.cs`, class `ItemHoverGlow`). Vật lớn/tối (như bức tranh) dùng lớp sáng nhạt hơn mặc định.
- **Phong cách hình:** 2D phẳng, nét mực đen đậm hơi run, bảng màu xám tím/nâu tối. Nền do ND tạo bằng Gemini. Vật nhỏ do Claude vẽ bằng Python (xem `tools/gen_2d_fever_props.py`, `tools/make_painting_puzzle_assets.py`, `tools/compose_right_room.py`). **Dấu sao Gemini ở góc dưới phải vẫn còn** trên `man_phai_3.png` và `man_phai_ban.png` (chưa xử lý).
- ND thích Claude **nói lại cách hiểu và chờ xác nhận trước khi làm** (câu "chưa cần làm gì" nghĩa là chỉ thảo luận). Chỉ bắt đầu khi ND nói "làm đi".

**Kiểm thử Sudoku:** bảng điều khiển chỉ mở khi đã lắp Lõi VÀ đã đổ dầu vào phễu. Muốn thử sớm: bật `unlockConsoleForTesting` trên `LeftRoomManager` (object `phase2` trong `phong_trai_bg`), nhớ tắt khi chơi thật. Nếu bấm mà chưa mở được, Console ghi lý do (`[LeftRoom] Bảng điều khiển chưa mở được...`).

**LUẬT THỨ TỰ VẼ (rất quan trọng):** Canvas trong scene là *Screen Space - Camera*, Sorting Order **10** (scene đã chỉnh riêng so với prefab `core_system`). Mọi sprite trong thế giới (SpriteRenderer) phải có Sorting Order **< 10**, nếu không nó sẽ vẽ đè lên các panel UI (đã gặp lỗi Lõi/quầng sáng đè lên panel zoom cánh tay). Phòng trái đang dùng: nền 0, dầu 1, kén/vật nhặt 2-3, giọt 6, lớp tối 8, ổ cắm sáng + Lõi 9. Phase 3 (Sarajevo): nền 0, xe 1, người 3, đồng hồ/bánh răng 4, chớp súng 5.
