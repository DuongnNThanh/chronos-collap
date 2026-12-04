# MÀN 2 – Boong-ke chiến tranh hóa học (thiết kế 2026-12-02; đã viết code cả 3 phase, CHƯA Play thử)

Quy ước làm việc giống Màn 1 (xem `docs/Man1_BangDieuTra_ThietKe.md` mục 3): không chữ hướng dẫn (chỉ phụ đề nhân vật), mọi vật tương tác có `ItemHoverGlow`, chỉ dùng Input System mới, ND tự bấm menu dựng scene, không sửa tay file `.unity`, panel luôn nằm dưới túi đồ (`OpenZoomView.BringToFrontBelowInventory`), nút thoát panel là ô vuông tối 90x90 chữ "X" ở góc trên-trái (`BuildLeftRoom.MakeCloseButton`).

## Dựng scene (ND tự bấm)
1. `python tools/gen_man2_assets.py` (đã chạy sẵn; chạy lại nếu sửa ảnh). Sinh ảnh vào `Assets/Sprites/man_2`, `Man2Layout.cs` (Editor) và `Man2MapData.cs` (runtime, danh sách nước trên bản đồ).
2. Mở scene `Assets/Scenes/Man_2.unity` → menu **Chronos > Man 2 > Build Man 2** → Ctrl+S. Tool tự thêm prefab `core_system` (camera, canvas, túi đồ) nếu scene còn trống, dựng 3 phòng, mọi panel, vật nhặt, vùng bấm và `Man2Manager`; sao lưu scene vào `SceneBackups/Man_2/` trước khi dựng. Chạy lại được (xóa bản cũ dựng lại).
3. Phòng A → B bằng mũi tên phải (`RoomManager` đã sửa để bỏ qua phòng trống). Phòng C chỉ vào bằng du hành.

## Thư mục
| Thư mục | Nội dung |
|---|---|
| `Assets/Sprites/man_2/phong_a` | Phòng A (bunker chính): nền Gemini có vợ nằm giường, ảnh phủ trạng thái vợ (khỏe/chết), vết máu, cửa sổ... |
| `Assets/Sprites/man_2/phong_b` | Phòng B (góc làm việc): nền Gemini, hòm, tủ ngăn kéo, máy thời gian... |
| `Assets/Sprites/man_2/phong_c` | Phòng C (hầm lò hơi Versailles): nền Gemini, nắp ống, bom... |
| `Assets/Sprites/man_2/vat_pham` | Vật nhặt/icon túi đồ: gấu bông, bông, dao, kim, máy đo áp suất, rada, lọ tro cốt, bản đồ cuộn |
| `Assets/Sprites/man_2/panel` | Ảnh nền các panel: cánh tay (Mikado + băng gạc), bản đồ châu Âu, cửa sổ nứt, bàn phím bom... |
| `Assets/Scripts/man_2` | Script chạy game |
| `Assets/Scripts/man_2/Editor` | Tool dựng scene (menu **Chronos > Man 2 > ...**) và tool nạp ảnh |
| `tools/gen_man2_assets.py` | (sẽ có) tách nền xanh gấu bông, cắt bản đồ theo nước, vẽ vật nhỏ bằng Python, sinh dữ liệu |

Ảnh Gemini đã nạp (nguồn: thư mục Tải xuống, 2026-12-02): `phong_a/nen_phong_a.png`, `phong_b/nen_phong_b.png`, `phong_c/nen_phong_c.png`, `vat_pham/gau_bong_goc.png` (nền xanh lá, cần tách), `panel/canh_tay_nen.png` (cánh tay không mạch máu), `panel/ban_do_chau_au.png` (mỗi nước một màu). Cả 6 ảnh 2752x1536 (gấu 2400x1792), còn dấu sao Gemini góc dưới-phải.

## Cốt truyện (tóm tắt)
Sau khi người cao Gregor Vance chết ở Màn 1, nhân vật ở boong-ke trong thực tại rẽ nhánh: vợ bệnh nặng, con gái (Elise, dự kiến) đã chết vì khí mù tạt. Tướng Richter (con Gregor) đặt bom giết cả hội nghị giải trừ quân bị vào **10:00 ngày 11/11/1918 tại Versailles** (báo/thư ghi 12/11). Mục tiêu: về đó gỡ bom. Cuối màn bị kéo sang thực tại khác (Màn 3, `nextSceneName = "Man_3"`).

## Bố cục: 3 phòng
- **Phòng A** – bunker chính: vợ nằm giường (đã có trong nền), cửa sổ nứt (góc trên-trái), bàn nhỏ (trái), kệ trống trước giường. Đặt: gấu bông (sàn), dao + lọ tro cốt (bàn).
- **Phòng B** – góc làm việc: kệ sắt (trái), bàn lớn (giữa), máy phủ bạt (sau-phải), bàn khay (phải). Đặt: hòm khóa (bàn), tủ ngăn kéo, bản đồ cuộn (kệ).
- **Phòng C** – hầm lò hơi Versailles (chỉ vào được sau khi du hành): lò hơi, 3 van (trên-trái, giữa, phải), ống trụ giữa có nắp kim loại (nắp = chỗ có bom), ống đứng bên phải.
Chuyển phòng A↔B bằng mũi tên (như Màn 1). Phòng C bật lên khi du hành, không có mũi tên.

## Phase 1 – Phòng A
**Câu đố 1 – bịt khe nứt (mù tạt):**
1. Bấm vợ → bà nói con bé không qua khỏi khi mù tạt lan ra khắp không khí.
2. Bấm gấu bông → panel gấu: có tên/năm sinh–mất của con gái (chữ thêu `1927 – 1936` dự kiến), gấu bị rách.
3. **Đầu màn, hễ nhặt BẤT KỲ đồ nào lần đầu (dao, lọ tro cốt...) là khí độc lọt vào luôn** (sau ~2 s; xem gấu bông trước cũng kích hoạt, sau ~6 s). Khí vàng bắt đầu lọt qua cửa sổ nứt, nhân vật nói khí độc đã tràn vào phòng; **vợ ho, giật tay** (nền đổi sang `phong_a/nen_phong_a_ho.png`, camera rung ~1 s) rồi **kim truyền nước bung khỏi tay**: nền đổi sang `phong_a/nen_phong_a_kim_roi.png` (ống truyền buông thõng, giọt máu ở khuỷu tay) đúng lúc sprite kim rơi xuống sàn (vật nhặt `kim_truyen`). Hai ảnh do Gemini sinh từ nền gốc (đã vá lại vùng làn khí vàng ở cửa sổ bằng ảnh gốc để khí do game điều khiển); ảnh phủ vợ khỏe/chết và máu cổ tay cắt từ ảnh `kim_roi`. Thiếu hai ảnh này thì builder bỏ qua bước đổi nền. **Từ lúc kim rơi tới lúc cắm kim vào mạch sống, vợ liên tục quằn quại; cắm kim xong thì nền quay lại ảnh GỐC (ống truyền nước gắn lại vào tay vợ) và ảnh phủ vợ khỏe/chết, máu cổ tay đều cắt từ ảnh gốc.**: vợ cử động bằng ảnh phủ `phong_a/vo_quan.png` (cắt từ `nen_phong_a_quan.png`, **chỉ vùng vợ**: đầu, thân, tay thõng; mép mềm) chớp bật/tắt trên nền nghỉ mỗi 0,15–0,45 s kèm rung camera nhẹ (ảnh được căn chỉnh ECC theo nền nên giường/gối/tường khớp, không xê dịch/xoay ảnh phủ); **nền và cả phòng đứng yên** (đổi cả nền thì nhấp nháy). Các lần đổi nền còn lại (vợ ho, kim rời tay, ống truyền gắn lại) đều **hòa trộn mượt** (`CrossfadeBg`). Vợ dịu lại khi cắm kim xong.
4. Trong panel gấu bấm vết rách (nhân vật rạch bụng gấu) → lấy được **bông** (`bong`) → bấm cửa sổ (panel cửa sổ nứt), cầm bông bấm vết nứt → bịt kín, khí tan.

**Câu đố 2 – Mikado mạch máu (`VeinPanel`):**
- Bấm cánh tay vợ → **mở màn zoom ngay, không cần đang chọn dao** (khi đã bịt cửa sổ và kim đã rơi). Bên trong, cầm **dao** bấm vào cánh tay → rạch da: da rách ra lộ **thịt đỏ** (ảnh Gemini `panel/canh_tay_rach.png`) và hiện 6 mạch **chết** màu **đen như đã thối** (viền xương nhạt cho nổi trên thịt đỏ) xếp chồng + 1 mạch **sống màu ĐỎ tươi** (viền hồng trắng, quầng sáng đập nhịp) nằm dưới cùng; mạch sống là mạch để cắm kim.
- Mỗi mạch là một **ảnh vẽ bằng Python** (`ven_1..6.png`, `ven_song.png`, `ven_song_quang.png`; dữ liệu đường đi + vị trí chấm cắt trong `Man2VeinData.cs`, sinh tự động): đường cong mượt dài **suốt vết rách**, thon hai đầu, có chỗ phình, nhánh nhỏ, viền mực, bóng, vệt sáng, hạt. Nằm gọn trong phần thịt đỏ đậm.
- **Không có chấm tròn, không hiệu ứng rê chuột, không rung.** Chọn **dao** trong túi rồi **bấm thẳng vào mạch** để cắt (vùng bấm bám theo đường mạch; chỗ mạch chồng nhau, mạch nằm trên cùng nhận cú bấm). Chỉ cắt được mạch không bị mạch nào khác đè lên (xét phần giữa mạch); bấm mạch đang bị đè thì không có gì xảy ra (chỉ một tiếng khẽ). Cắt xong **cả mạch** mờ dần và rơi đi.
- Hết mạch chết → cầm **kim truyền nước** bấm mạch sống → vợ khỏe lại, nói mật khẩu hòm **1-1-1-1** + nhắc có tờ báo và mật thư trong hòm.

## Phase 2 – Phòng B rồi A
**Câu đố 1 – giải mã (`CipherPanel`, kiểu cryptogram, ND chọn 2026-12-03 vì gõ cả câu dài và nhàm):** bấm hòm, nhập **1111** (`CodeLockPanel` dùng chung) → panel hai tờ giấy: trái = lá thư mã hóa, phải = tờ báo 12/11 + bảng thay thế `A→D, B→E … Z→C` (26 cặp). Mã Caesar dịch 3. Mỗi chữ mã trong thư có một ô trống bên dưới. Máy tự chọn chữ mã chưa giải kế tiếp (bấm vào một chữ mã để chọn chữ khác); gõ chữ thật (phím hoặc bàn phím chữ cái trên giấy): **đúng thì MỌI chữ mã giống nó đổi thành chữ thật cùng lúc** (khóa, màu xanh) và máy chuyển sang chữ kế; **sai thì chớp đỏ**. Chỉ **17 chữ khác nhau** cần tìm (không phải gõ cả câu).
- Câu gốc (87 chữ cái): `Richter is the son of Gregor. He plants a bomb at ten on November eleventh, nineteen eighteen, at Versailles.` Mã do code sinh (`Shift3`).
- Xong: nhân vật đọc phụ đề tiếng Việt đầy đủ hơn câu mã (Richter là con đại sứ Gregor; khi cha bị bắn hắn tin chỉ nỗi sợ hãi một thế lực tuyệt đối mới tạo hòa bình nên cài bom lúc 10 giờ 11/11/1918 tại Versailles, Pháp).

**Câu đố 2 – băng vết thương (`GauzePanel`, kiểu GHÉP HÌNH, ND chọn 2026-12-03: 7 mảnh, có xoay, có miếng nhiễu):** quay về phòng A, vợ chảy máu cổ tay (vết rạch do Màn 1). Bấm cổ tay → panel dùng chính ảnh **cánh tay rách** (`canh_tay_rach`, vết thương hình quả cà) làm nền. Vết thương được chia sẵn thành **7 mảnh cong khác nhau** (vẽ mờ đường ranh, tự cắt từ hình vết thương thật bằng k-means + biên cong nên luôn ghép khít và có đúng một lời giải). Khay bên dưới có **7 miếng băng gạc** đúng hình (vân vải, mép tối, đường chỉ may) + **2 miếng nhiễu** (không vừa chỗ nào), xáo trộn và **xoay lệch** (mảnh đúng không bao giờ sẵn đúng góc). Kéo bằng chuột trái; **xoay bằng bấm nhanh chuột trái lên miếng (+30° mỗi lần; nhấn giữ rồi kéo thì là di chuyển)**; đặt đúng mảnh và đúng góc (±16°) thì miếng hút khít vào và máu thấm hồng dần qua gạc. Dán đủ 7 → vợ vẫn mất máu quá nhiều và qua đời, nhân vật nói **"Tôi sẽ thay đổi mọi chuyện"**. Khi vợ chết, **bàn tay cô thõng khỏi giường chạm sàn** (ảnh phủ `vo_chet` cắt từ tư thế quằn quại, màu xám xanh; nền chuyển sang ảnh ống truyền tuột khỏi tay), máu nhỏ giọt từ đầu ngón tay xuống một vũng nhỏ. Cô đã **dùng chút sức cuối cùng viết xuống sàn bằng ngón tay dính máu** năm **1918** (năm quả bom nổ; cùng con số người chơi nhập vào máy thời gian). Bấm bàn tay/vũng máu → panel `Puddle_Panel` (nhìn từ trên xuống: vết quẹt ngón tay thành 1918, số cuối kéo lê rồi đứt; ảnh `panel/vung_mau_so.png`, Python hoặc Gemini) → mật khẩu **tủ ngăn kéo** (phòng B).
- Tủ ngăn kéo (mật khẩu **1918**) mở ra: **rada dò bom** (`rada`) và **máy đo áp suất** (`may_ap_suat`). (Đã bỏ máy nghe.)

## Phase 3 – du hành và gỡ bom
**Câu đố 1 – máy thời gian (`TimeMachinePanel`, nền `man_1/phong_trai/ban_dieu_kien.png` dùng lại):**
1. Nhập ngày giờ `11/11/1918 10:00`.
2. Máy đòi bản đồ → cầm **bản đồ cuộn** bấm khe máy.
3. Bản đồ châu Âu (`panel/ban_do_chau_au.png`) tách nước: kéo tên nước (danh sách ở bên **trái**, bản đồ bên phải) vào đúng lãnh thổ; đúng thì tên biến mất khỏi danh sách và hiện trên nước đó, sai thì quay về chỗ cũ.
4. Chọn điểm đến: nhân vật nói "sự kiện xảy ra ở Versailles, Pháp"; chỉ bấm được **Pháp** → ánh sáng trắng, sang phòng C.
- **Chặn trước khi đi:** nếu thiếu rada, máy đo áp suất hoặc **lọ tro cốt** (cần cho câu bom) thì nhân vật nói thiếu thiết bị, không du hành (thay cho "quay về màn trước", vì không về lại được sau khi đã đi).

**Câu đố 2 – dò mìn rada + đường ống (phòng C):**
1. Nhân vật nói "quét rada". Chọn **rada** trong túi → `RadarPanel`: dò mìn **8x8** (chuột trái mở ô, chuột phải cắm cờ, lần mở đầu luôn an toàn; trúng mìn = nhiễu sóng, làm lại ván). Thắng thì rada chỉ ra quả bom đầu tiên của chuỗi nổ dây chuyền, gần đường ống bên phải.
2. Cầm **máy đo áp suất** bấm từng đoạn ống: 2 đoạn kim bình thường, đoạn ống trụ giữa (có nắp) kim vọt lên.
3. Bấm đúng **van** của ống đó (bên phải) để tắt hơi (van sai: nhân vật nói không phải ống này).
4. Cầm **dao** bấm nắp kim loại (chưa tắt van thì nhân vật nói quá nóng) → mở nắp, chui vào → câu 3.

**Câu đố 3 – gỡ bom C4 (`BombPanel`):** bom C4 nối dây các quả khác; bấm **nút gỡ** → màn nhập mã 4 số (4 dấu gạch dưới), có đồng hồ đếm ngược. Cầm **lọ tro cốt** bấm bàn phím → rắc tro, hiện dấu vân tay ở phím **1 (hai lớp chồng), 8, 9**. Mã đúng **8191** (12 hoán vị của 1,1,8,9). Nhập sai → thời gian đếm ngược giảm nhanh; hết giờ → bom nổ (rung + trắng xóa) rồi vẫn sang Màn 3, không phải chơi lại. Đúng → gỡ bom, lịch sử đổi, chuyển sang Màn 3 (`GameManager.CompleteCurrentLevel`).

## Ảnh làm bằng Python (không dùng Gemini) / dùng lại
- Python (`tools/gen_man2_assets.py`): tách nền xanh + gấu bị rách + bông; ảnh phủ vợ khỏe/chết (cắt từ nền phòng A rồi chỉnh màu) + máu cổ tay + vũng máu; cửa sổ nứt zoom + khí vàng; dao, kim, máy đo áp suất (+ mặt đồng hồ), rada, lọ tro cốt, bản đồ cuộn; giấy báo/thư; hòm + tủ ngăn kéo (hoặc dùng lại `man_1/hom_khoa`, `ngan_keo`); nắp ống; bom C4 + bàn phím + dấu vân tay; cắt bản đồ theo nước (+ `Man2MapData.cs`).
- Dùng lại: `man_1/phong_trai/ban_dieu_kien.png` (bảng điều khiển máy thời gian), `LockBox` nếu hợp.

## Script (`Assets/Scripts/man_2`) – đã viết
`Man2Manager` (+ `.Phase2.cs`, `.Phase3.cs`: partial class, cờ trạng thái + dòng phụ đề), `Man2Hotspot` (+ `Man2Pickup`), `Man2Ui` (tiện ích dựng UI, `Man2Click`, `Man2Drag`), `Man2Graphics` (`Man2Line`, `Man2Poly`: đường kẻ/đa giác UI có vùng bấm theo hình), `TeddyPanel`, `WindowPanel`, `VeinPanel` (Mikado), `CodeLockPanel` (khóa số, dùng cho hòm + tủ), `CipherPanel`, `GauzePanel`, `TimeMachinePanel`, `RadarPanel`, `GaugePopup`, `BombPanel`, `Man2MapData` (sinh tự động). Tool dựng: `Editor/BuildMan2.cs` (+ `.Phase2.cs`, `.Phase3.cs`), `Editor/Man2Layout.cs` (sinh tự động).

Các panel dựng giao diện bằng code lúc mở lần đầu (như `SudokuPanel` của Màn 1); builder chỉ tạo khung panel + nút X + gán ảnh. Đã biên dịch thử toàn bộ script bằng Roslyn của Unity 6000.6 (0 lỗi) nhưng **chưa Play thử trong Unity**.

### Các chỗ ND/Claude tự chọn khi viết code (xem lại khi Play thử)
- Tên con gái **Elise**, nhãn gấu `1927 – 1936`. Thời gian: khí độc lọt vào ~6,5 s sau khi mở gấu lần đầu, ~5 s sau đó kim bung ra.
- Mikado: 6 mạch chết + 1 mạch sống (toạ độ trong `VeinPanel`); mạch bị chặn nếu có mạch nằm trên cắt ngang nó (z lớn hơn).
- Băng gạc: vết thương chia 5 ô (2 tứ giác, 2 tam giác, 1 ngũ giác) + 2 miếng nhiễu.
- Mã Caesar: `CipherPanel.Plain` (câu rút ngắn 87 chữ cái, kiểu cryptogram); mã do code sinh.
- Bản đồ: 11 nước (Bồ Đào Nha, Tây Ban Nha, Pháp, Anh, Đức, Ý, Áo-Hung, Nga, Na Uy, Thụy Điển, Ottoman) theo vùng liền nhau; Ireland và Balkan để trống.
- Dò mìn 8x8, 9 bom; quả bom đầu tiên = quả nằm xa nhất về bên phải. Bom C4: 300 s, sai mã mất 60 s, hết giờ thì bom nổ (trắng xóa) và vẫn sang Màn 3, không phải chơi lại; gỡ đúng cũng sang Màn 3.
- Ống có bom = ống trụ có nắp (`bombPipe = 2`), van đúng = van bên phải (`bombValve = 2`).
- Thiếu rada hoặc máy đo áp suất lúc du hành → không đi được (thay cho "quay về màn trước").
