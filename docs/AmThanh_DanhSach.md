# Âm thanh Màn 1: danh sách file cần tải

## Cách dùng
1. Tải file theo bảng bên dưới:
   - Hiệu ứng: https://freesound.org (cần đăng nhập mới tải được).
   - Nhạc: https://pixabay.com/music/
2. **Đổi tên đúng như cột "Tên file"**, giữ nguyên đuôi (.wav / .mp3 / .ogg đều được), rồi thả vào:
   - hiệu ứng: `Assets/Audio/Resources/SFX/`
   - nhạc nền, âm thanh môi trường: `Assets/Audio/Resources/Music/`
3. Trong Unity bấm **Chronos > Am thanh > Kiem tra file am thanh** để xem còn thiếu file nào hay có file sai tên.
4. Bấm Play. Không cần kéo thả gì: `AudioManager` tự tạo khi chạy game và tự lấy file theo tên.
   - Ô AudioClip nào đã kéo tay trong Inspector thì giữ nguyên.
   - Thiếu file thì chỗ đó im lặng, không báo lỗi.

**Không cần tải đủ ngay.** Nhiều tên có tên dự phòng (cột "Thiếu thì dùng"). Chỉ cần **bộ tối thiểu** (★) là mọi đồ vật đã có tiếng; tải dần các file còn lại để tiếng hay hơn.

**Mẹo khi tải trên Freesound:**
- Lọc License = **Creative Commons 0** để khỏi phải ghi tên tác giả.
- Chọn file ngắn (dưới khoảng 2 giây với tiếng chạm hay tiếng bấm).
- Nếu file có khoảng lặng ở đầu, cắt bằng Audacity để tiếng phát đúng lúc bấm.

## Giấy phép (đọc kỹ trước khi tải)
| Nguồn | Loại giấy phép | Cần làm |
|---|---|---|
| Freesound **CC0** | Tự do | Không cần gì (vẫn nên ghi vào bảng credits) |
| Freesound **CC BY 4.0** (Attribution) | Dùng được, kể cả bán | **Bắt buộc** ghi tên tác giả + link vào credits của game |
| Freesound **CC BY-NC** (NonCommercial) | Chỉ dùng không thương mại | Tránh, nếu game có thể bán hoặc thi có giải |
| Pixabay Music | Pixabay Content License | Không cần ghi tên. Không bán lại file nhạc riêng lẻ |

Ghi mỗi file đã tải vào bảng **Credits** ở cuối tài liệu.

---

## Nhạc nền (Pixabay Music): `Assets/Audio/Resources/Music/`
| Tên file | Dùng ở | Tìm trên Pixabay Music | Gợi ý |
|---|---|---|---|
| `bgm_man1_phong` ★ | Man_1_Chem: căn phòng điều tra, phòng hóa chất, phòng trái | [mystery ambient](https://pixabay.com/music/search/mystery%20ambient/) · [dark investigation](https://pixabay.com/music/search/dark%20investigation/) · [victorian mystery](https://pixabay.com/music/search/victorian%20mystery/) · [detective piano](https://pixabay.com/music/search/detective%20piano/) | Chậm, bí ẩn, ít giai điệu, lặp lại không bị chán, dài trên 2 phút |
| `bgm_man1_1914` ★ | Man_1_1914: Sarajevo 28/06/1914 | [suspense orchestral](https://pixabay.com/music/search/suspense%20orchestral/) · [tension strings](https://pixabay.com/music/search/tension%20strings/) · [historical drama](https://pixabay.com/music/search/historical%20drama/) · [dramatic cinematic](https://pixabay.com/music/search/dramatic%20cinematic/) | Căng dần, có dây hoặc trống trầm. Tránh nhạc hiện đại, điện tử |
| `amb_man1_1914_duong_pho` | Man_1_1914, phát chồng dưới nhạc (tùy chọn) | Freesound: [crowd street ambience](https://freesound.org/search/?q=crowd+street+ambience&f=license%3A%22Creative+Commons+0%22) · [crowd murmur outdoor](https://freesound.org/search/?q=crowd+murmur+outdoor&f=license%3A%22Creative+Commons+0%22) · [old town crowd](https://freesound.org/search/?q=old+town+crowd&f=license%3A%22Creative+Commons+0%22) | Tiếng đám đông xôn xao, không có xe ô tô hiện đại |

- Trên Pixabay: bấm ▶ nghe thử, chọn bài thì bấm **Download** (cần đăng nhập miễn phí), đổi tên rồi thả vào thư mục Music.
- Chuyển scene thì nhạc tự mờ dần sang bài mới.
- Sau tiếng súng, nhạc lặng xuống trong 5 giây.
- Âm lượng mặc định: nhạc 0.55, hiệu ứng 1.0. Đổi trong code bằng `AudioManager.MusicVolume` và `AudioManager.SfxVolume` (được lưu lại).

---

## Hiệu ứng (Freesound): `Assets/Audio/Resources/SFX/`
- Link **"Tìm"** mở sẵn danh sách đã lọc: chỉ CC0 (không cần ghi tên tác giả) và đúng độ dài. Bấm **Sort > Downloads** để file nhiều người dùng (thường chất lượng tốt) lên đầu.
- Cột **"File cụ thể"** là các file mình đã tìm được. Trước khi tải, vẫn mở trang xem ô **License** bên phải, phải là *Creative Commons 0*.
- Một số file dài hơn cần dùng (ví dụ tiếng giấy 9 giây): cắt lấy 0.5–1 giây bằng Audacity.

### A. Tiếng chung: mọi đồ vật bấm vào được (★ = bộ tối thiểu)
| Tên file | Khi nào | Thiếu thì dùng | Tìm trên Freesound (đã lọc CC0 + thời lượng) | File cụ thể đã tìm |
|---|---|---|---|---|
| `ui_click` ★ | Nút UI; dự phòng cho mọi tiếng khác | – | [ui click](https://freesound.org/search/?q=ui+click&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+2%5D) · [button click soft](https://freesound.org/search/?q=button+click+soft&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+2%5D) | – |
| `nhat_do` ★ | Nhặt đồ vào túi | ui_click | [pickup item](https://freesound.org/search/?q=pickup+item&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [inventory pickup](https://freesound.org/search/?q=inventory+pickup&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `chon_do` | Chọn đồ trong túi | ui_click | [ui select](https://freesound.org/search/?q=ui+select&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+2%5D) · [ui tick](https://freesound.org/search/?q=ui+tick&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+2%5D) | – |
| `ui_mo_can_canh` | Mở cận cảnh (ngăn kéo, hòm, áo...) | ui_click | [whoosh soft](https://freesound.org/search/?q=whoosh+soft&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+2%5D) · [paper slide](https://freesound.org/search/?q=paper+slide&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+2%5D) | – |
| `ui_dong` | Đóng panel / nút X / bấm ra ngoài tờ giấy | ui_click | [ui close](https://freesound.org/search/?q=ui+close&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+2%5D) · [whoosh short](https://freesound.org/search/?q=whoosh+short&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+2%5D) | – |
| `chuyen_phong` | Mũi tên xoay sang phòng khác | ui_click | [footsteps wood](https://freesound.org/search/?q=footsteps+wood&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+4%5D) · [footstep wooden floor](https://freesound.org/search/?q=footstep+wooden+floor&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+4%5D) | – |
| `cham_chung` | Vật không khớp loại nào | ui_click | [tap](https://freesound.org/search/?q=tap&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+2%5D) · [knock soft](https://freesound.org/search/?q=knock+soft&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+2%5D) | – |
| `cham_giay` ★ | Tờ báo, giấy, đơn thuốc, phiếu, giấy phác họa | – | [paper handling](https://freesound.org/search/?q=paper+handling&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [paper rustle](https://freesound.org/search/?q=paper+rustle&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | [Rustling Packing Paper - NinjaSharkStudios](https://freesound.org/people/NinjaSharkStudios/sounds/592607/)<br>[PaperRustling01 - nickyg11p](https://freesound.org/people/nickyg11p/sounds/390863/) |
| `cham_sach` | Cuốn sách | cham_giay | [book page flip](https://freesound.org/search/?q=book+page+flip&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [book open](https://freesound.org/search/?q=book+open&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | [Page flip - cameronpride](https://freesound.org/people/cameronpride/sounds/676674/)<br>[Turning a page in a book - pierreluclandry](https://freesound.org/people/pierreluclandry/sounds/840192/) |
| `cham_thuy_tinh` ★ | Bình, ống thủy tinh, lọ, khung bướm, khay | – | [glass clink](https://freesound.org/search/?q=glass+clink&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [glass bottle tap](https://freesound.org/search/?q=glass+bottle+tap&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `cham_go` ★ | Hòm, tranh, bàn, bảng điều tra | – | [wood knock](https://freesound.org/search/?q=wood+knock&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [wooden box](https://freesound.org/search/?q=wooden+box&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `mo_ngan_keo` | Ngăn kéo | cham_go | [drawer open](https://freesound.org/search/?q=drawer+open&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+4%5D) · [wooden drawer](https://freesound.org/search/?q=wooden+drawer&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+4%5D) | – |
| `cham_vai` ★ | Ruy băng, áo y tá, người trong đám đông 1914 | – | [cloth rustle](https://freesound.org/search/?q=cloth+rustle&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [fabric](https://freesound.org/search/?q=fabric&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | [foley cloth rustle - martian](https://freesound.org/people/martian/sounds/19291/) |
| `cham_kim_loai` ★ | Dao mổ, mảnh đạn, ghim, kẹp tóc, bánh răng, đồng hồ, van, đèn cồn, lõi | – | [metal clink](https://freesound.org/search/?q=metal+clink&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [metal tap](https://freesound.org/search/?q=metal+tap&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `sai` ★ | Dùng sai đồ / không được | – | [wrong buzzer](https://freesound.org/search/?q=wrong+buzzer&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [error](https://freesound.org/search/?q=error&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `thanh_cong` ★ | Giải xong một bước | – | [success chime](https://freesound.org/search/?q=success+chime&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+4%5D) · [chime](https://freesound.org/search/?q=chime&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+4%5D) | – |

### B. Phòng trái (Phase 2)
| Tên file | Khi nào | Thiếu thì dùng | Tìm trên Freesound (đã lọc CC0 + thời lượng) | File cụ thể đã tìm |
|---|---|---|---|---|
| `co_may_nang` | Cánh tay máy nâng lên | go_ken_ket | [mechanical servo](https://freesound.org/search/?q=mechanical+servo&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) · [machine lift](https://freesound.org/search/?q=machine+lift&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) | – |
| `go_ken_ket` | (dự phòng) + bảng điều tra căng sắp đổ | – | [wood creak](https://freesound.org/search/?q=wood+creak&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) · [wooden creak](https://freesound.org/search/?q=wooden+creak&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) | – |
| `dao_rach` | Rạch tay | – | [knife cut](https://freesound.org/search/?q=knife+cut&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [flesh cut](https://freesound.org/search/?q=flesh+cut&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `mau_vao_ong` | Máu chảy vào ống | rot_chat_long | [liquid fill](https://freesound.org/search/?q=liquid+fill&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) · [drip](https://freesound.org/search/?q=drip&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) | – |
| `rot_chat_long` ★ | Rót máu, rót axit, rót thuốc | – | [pour liquid](https://freesound.org/search/?q=pour+liquid&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) · [pouring water](https://freesound.org/search/?q=pouring+water&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) | – |
| `rot_dau` | Rót dầu | rot_chat_long | [oil pour](https://freesound.org/search/?q=oil+pour&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+6%5D) · [thick liquid pour](https://freesound.org/search/?q=thick+liquid+pour&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+6%5D) | – |
| `tim_dap` ★ | Tiếng tim đập | – | [heartbeat](https://freesound.org/search/?q=heartbeat&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+10%5D) · [heart beat](https://freesound.org/search/?q=heart+beat&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+10%5D) | – |
| `kinh_nut` | Kính nứt | – | [glass crack](https://freesound.org/search/?q=glass+crack&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [ice crack](https://freesound.org/search/?q=ice+crack&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `do_roi_nhe` | Con bướm rơi | cham_giay | [paper drop](https://freesound.org/search/?q=paper+drop&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [light object fall](https://freesound.org/search/?q=light+object+fall&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `loi_nang_luong` ★ | Lấy lõi / gắn lõi năng lượng | – | [power up](https://freesound.org/search/?q=power+up&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) · [energy hum](https://freesound.org/search/?q=energy+hum&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) | – |
| `xuyen_thoi_gian` ★ | Xuyên thời gian sang 1914 | – | [time warp](https://freesound.org/search/?q=time+warp&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+8%5D) · [portal](https://freesound.org/search/?q=portal&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+8%5D) · [whoosh magic](https://freesound.org/search/?q=whoosh+magic&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+8%5D) | – |

### C. Phòng hóa chất, câu đố sốt
| Tên file | Khi nào | Thiếu thì dùng | Tìm trên Freesound (đã lọc CC0 + thời lượng) | File cụ thể đã tìm |
|---|---|---|---|---|
| `lua_bat` | Bật đèn cồn / đun | – | [lighter ignite](https://freesound.org/search/?q=lighter+ignite&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [match strike](https://freesound.org/search/?q=match+strike&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | [Zippo lighter ignite - RSSC](https://freesound.org/people/RSSC/sounds/838149/)<br>[Lighter Ignite/Release - RealSquink](https://freesound.org/people/RealSquink/sounds/787500/) |
| `khi_xi` | Dẫn khí | – | [gas hiss](https://freesound.org/search/?q=gas+hiss&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+4%5D) · [steam hiss](https://freesound.org/search/?q=steam+hiss&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+4%5D) | – |
| `dat_kim_loai` | Đặt vỏ đạn | cham_kim_loai | [metal put down](https://freesound.org/search/?q=metal+put+down&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [metal object table](https://freesound.org/search/?q=metal+object+table&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `kim_loai_vo` | Vỏ đạn bị ăn mòn, vỡ | kinh_nut | [metal break](https://freesound.org/search/?q=metal+break&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [metal crack](https://freesound.org/search/?q=metal+crack&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `dat_thuy_tinh` | Đặt lọ sáp | cham_thuy_tinh | [glass jar put down](https://freesound.org/search/?q=glass+jar+put+down&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [glass on table](https://freesound.org/search/?q=glass+on+table&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `nac_van` | Nút lên / xuống (vặn van) | ui_click | [valve turn](https://freesound.org/search/?q=valve+turn&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [ratchet click](https://freesound.org/search/?q=ratchet+click&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | [Leaky_Pipe_Valve_Turn - mickyman5000](https://freesound.org/people/mickyman5000/sounds/340643/)<br>[Air compressor valve - soneproject](https://freesound.org/people/soneproject/sounds/185515/) |
| `sap_chay` | Sáp chảy | lua_bat | [sizzle](https://freesound.org/search/?q=sizzle&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) · [melting](https://freesound.org/search/?q=melting&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) | – |

### D. Bảng điều tra, hòm khóa số, tranh treo tường
| Tên file | Khi nào | Thiếu thì dùng | Tìm trên Freesound (đã lọc CC0 + thời lượng) | File cụ thể đã tìm |
|---|---|---|---|---|
| `treo_do` | Treo kỷ vật lên ghim | cham_kim_loai | [hang hook](https://freesound.org/search/?q=hang+hook&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [pin board](https://freesound.org/search/?q=pin+board&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `day_cang` | Nối chỉ đỏ | – | [rope tighten](https://freesound.org/search/?q=rope+tighten&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [string pluck](https://freesound.org/search/?q=string+pluck&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `bang_do_sap` | Bảng đổ sập | – | [wood collapse](https://freesound.org/search/?q=wood+collapse&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) · [wood crash](https://freesound.org/search/?q=wood+crash&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) | – |
| `banh_xe_so` | Xoay bánh xe số khóa | – | [combination lock](https://freesound.org/search/?q=combination+lock&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [dial click](https://freesound.org/search/?q=dial+click&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `mo_khoa` | Mở khóa đúng mã | – | [padlock unlock](https://freesound.org/search/?q=padlock+unlock&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [lock open](https://freesound.org/search/?q=lock+open&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `mo_ruong` | Mở nắp hòm | cham_go | [chest open](https://freesound.org/search/?q=chest+open&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+4%5D) · [wooden box open](https://freesound.org/search/?q=wooden+box+open&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+4%5D) | – |
| `nhac_khung_tranh` | Nhấc bức tranh | cham_go | [picture frame](https://freesound.org/search/?q=picture+frame&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [wood scrape](https://freesound.org/search/?q=wood+scrape&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `dat_khung_tranh` | Tranh rơi xuống sàn | cham_go | [wood thud](https://freesound.org/search/?q=wood+thud&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [wood drop](https://freesound.org/search/?q=wood+drop&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |

### E. Màn 1914
| Tên file | Khi nào | Thiếu thì dùng | Tìm trên Freesound (đã lọc CC0 + thời lượng) | File cụ thể đã tìm |
|---|---|---|---|---|
| `kim_loai_roi` | Đồng hồ và bánh răng rơi xuống đất | cham_kim_loai | [small metal drop](https://freesound.org/search/?q=small+metal+drop&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [coin drop](https://freesound.org/search/?q=coin+drop&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `banh_rang_truot` | Kéo bánh răng | cham_kim_loai | [metal slide](https://freesound.org/search/?q=metal+slide&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [metal scrape](https://freesound.org/search/?q=metal+scrape&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `banh_rang_khop` | Bánh răng lắp khớp | dong_ho_tach | [gear click](https://freesound.org/search/?q=gear+click&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+2%5D) · [mechanism click](https://freesound.org/search/?q=mechanism+click&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+2%5D) | – |
| `dong_ho_tach` | Đồng hồ chạy lại | – | [clock ticking](https://freesound.org/search/?q=clock+ticking&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+10%5D) · [pocket watch](https://freesound.org/search/?q=pocket+watch&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+10%5D) | – |
| `buoc_chan` | Đổi chỗ 2 người | cham_vai | [footsteps cobblestone](https://freesound.org/search/?q=footsteps+cobblestone&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+4%5D) · [footsteps street](https://freesound.org/search/?q=footsteps+street&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+4%5D) | – |
| `rut_sung` | Tên sát thủ rút súng | – | [gun cock](https://freesound.org/search/?q=gun+cock&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) · [revolver cock](https://freesound.org/search/?q=revolver+cock&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+3%5D) | – |
| `sung_ban` ★ | Tiếng súng | – | [pistol shot](https://freesound.org/search/?q=pistol+shot&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+4%5D) · [revolver shot](https://freesound.org/search/?q=revolver+shot&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+4%5D) | [Pistol Shot - LeMudCrab](https://freesound.org/people/LeMudCrab/sounds/163456/)<br>[Gun (Pistol) Shot - synth2](https://freesound.org/people/synth2/sounds/844540/) |
| `vat_lon` | Cảnh sát khống chế tên sát thủ | buoc_chan | [scuffle](https://freesound.org/search/?q=scuffle&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) · [struggle](https://freesound.org/search/?q=struggle&f=license%3A%22Creative+Commons+0%22+duration%3A%5B0+TO+5%5D) | [Skin contact grab - avainquin](https://freesound.org/people/avainquin/sounds/812359/)<br>[Shuffle - katarina.bubalo](https://freesound.org/people/katarina.bubalo/sounds/737594/) |

---

## Màn 2 (boong-ke, Versailles)
**Dùng lại file của Màn 1** (không cần tải thêm): `ui_click` (bấm số/phím, gõ chữ mật mã, mở ô dò mìn, đếm ngược bom, kim rơi), `cham_giay` (nhét bông, rạch gấu, dán băng gạc, rắc tro, đặt bản đồ), `dao_rach` (rạch da, cắt mạch), `ui_mo_can_canh` (mỗi lần mở một panel). Ngoài ra Man_2 bật "tiếng bấm chung" như Màn 1 (nhặt đồ, đóng panel, chạm vật).

**Tiếng riêng Màn 2** (Màn 1 không có): tự sinh sẵn bằng `python tools/gen_man2_sfx.py` (tổng hợp, không bản quyền) trong `SFX/`, tên có tiền tố `m2_` để không lẫn sang Màn 1. Thiếu file thì tự dùng tiếng bấm `ui_click`. Nhạc nền: `Music/bgm_man2.wav` (u ám, lặp 48 s, cũng tổng hợp). **Muốn thay bằng file thật** (Freesound / Pixabay): xóa file `.wav` cùng tên rồi thả file mới (cùng tên, đuôi .wav/.ogg/.mp3) vào đúng thư mục; script không ghi đè file đã có.

| Tên file (SFX/) | Khi nào |
|---|---|
| `m2_khi_xi` | khí độc bắt đầu lọt qua cửa sổ nứt |
| `m2_tim_dap` | vợ ho, cựa quậy, kim truyền nước bung ra |
| `m2_sai` | cắt mạch bị đè, gõ sai chữ mật mã, miếng băng không vừa, thả sai nước, bấm sai nước, nhập sai ngày giờ / mã bom |
| `m2_thanh_cong` | cắm kim thành công, giải xong mật mã, nhập đúng ngày giờ |
| `m2_mo_khoa` | mở được khóa số của hòm và tủ ngăn kéo |
| `m2_mo_ruong` | hòm / tủ mở ra |
| `m2_giot_mau` | vợ bắt đầu chảy máu cổ tay |
| `m2_tim_ngung` | vợ qua đời |
| `m2_xuyen_thoi_gian` | du hành; cuối Màn 1 bị kéo về thực tại; gỡ xong bom |
| `m2_radar_nhieu` / `m2_radar_ping` | trúng bom (nhiễu) / dò xong, chỉ ra bom đầu tiên |
| `m2_kim_ap_suat` | áp máy đo áp suất lên ống, kim quay |
| `m2_van_xoay` | vặn van tắt hơi |
| `m2_nap_bat_ra` | cạy nắp ống bằng dao |
| `m2_no_bom` | hết giờ, bom kích hoạt lại |
| `m2_bom_vo_hieu` | nhập đúng mã 8191 |

## Màn 3 (văn phòng nhà độc tài)
**Tiếng riêng Màn 3**: tự sinh sẵn bằng `python tools/gen_man3_sfx.py` (tổng hợp numpy, không bản quyền), tên có tiền tố `m3_` trong `SFX/`. Script màn 3 phát qua `AudioManager.Play` (lớp `M3Sound`), mỗi tên có tên dự phòng (VD `m3_sung|sung_ban`): thiếu file `m3_` thì dùng file của Màn 1/2. Man_3 cũng bật "tiếng bấm chung" (mũi tên chuyển phòng, ô túi đồ). Nhạc nền `Music/bgm_man3.wav` (trống trận chậm, nốt trầm Rê thứ, lặp 62 s) + môi trường `Music/amb_man3.wav` (quạt trần, còi báo động xa, bước chân lính gác, lặp 38 s). **Thay bằng file thật**: xóa `.wav` cùng tên rồi thả file mới cùng tên vào; chạy lại script không ghi đè (thêm `--force` để tạo lại toàn bộ).

| Tên file (SFX/) | Khi nào |
|---|---|
| `m3_xuyen_thoi_gian` | vào màn (Elias rơi xuống dòng thời gian mới) |
| `m3_cham` | chạm vật không có chất liệu riêng (dự phòng chung) |
| `m3_sai` | dùng sai vật phẩm |
| `m3_mo_panel` / `m3_dong_panel` | mở / đóng ngăn kéo, bản đồ, két, kệ sách, bảng chi tiết vật phẩm |
| `m3_nhat_do` | nhặt ảnh gia đình, kính lúp, Hiệp ước |
| `m3_xe_vai` | rạch bức chân dung, rạch túi áo khoác |
| `m3_chia_khoa_roi` | chìa khóa rơi ra từ túi áo |
| `m3_mo_ngan_keo` | mở khóa và kéo ngăn kéo bàn |
| `m3_mat_chop` | con mắt lộ ra / nhắm lại / bấm vào con mắt |
| `m3_mat_co_giat`, `m3_tim_dap`, `m3_giot_mau` | con mắt co giật, tim đập, từng giọt máu rơi tạo số La Mã |
| `m3_kinh_lup` | soi bản đồ bằng kính lúp |
| `m3_phim_ket`, `m3_ket_sai`, `m3_ket_mo` | bấm phím két, nhập sai mã, két mở |
| `m3_go_cua` | lính gác đập cửa |
| `m3_buoc_chan` | bóng đen lướt qua cửa sổ |
| `m3_lat_trang` | mở sổ tay, lật trang nhật ký |
| `m3_ghi_chep`, `m3_muc_tieu` | sổ tay có ghi chép mới, mục tiêu mới |
| `m3_thanh_tuu` | mở khóa thành tựu |
| `m3_tich_tac` | đồng hồ treo tường (mỗi giây, khi ở phòng giữa) |
| `m3_lua_xanh`, `m3_rung_chuyen`, `m3_cua_bat`, `m3_sung`, `m3_nga`, `m3_bo_cap`, `m3_sup_do` | cảnh kết: lửa xanh, phòng rung, cửa bật, súng nổ, em trai ngã, bọ cạp bò, căn phòng sụp đổ |

Tiếng chạm theo chất liệu dùng lại file Màn 1: `cham_giay` (biên bản, báo, bản đồ, hồ sơ), `cham_go` (cửa, tẩu), `cham_kim_loai` (biển đồng), `cham_vai` (cờ, chân dung, áo), `cham_sach` (kệ sách), `cham_thuy_tinh` (cửa sổ).

## Đặt tiếng riêng cho một đồ vật
Nếu tiếng tự đoán theo tên chưa hợp, gắn component **ObjectSound** lên đồ vật đó:
- kéo file vào ô `Clip`, hoặc gõ tên file vào ô `Sound Name`;
- bật `Mute` nếu vật đó không nên kêu.

Bảng đoán theo tên vật nằm ở `AudioManager.NameSoundTable` trong [AudioManager.cs](../Assets/Scripts/core/AudioManager.cs).

## Credits (điền khi tải)
| Tên file | File gốc ND tải | Tác giả | Link gốc | Giấy phép |
|---|---|---|---|---|
| `Music/bgm_man1_phong.mp3` | Phase1,2theme.mp3 | | | |
| `Music/bgm_man1_1914.mp3` | Phase3-theme.mp3 | | | |
| `SFX/ui_click.ogg` | item_click.ogg | | | |
| `SFX/ui_mo_can_canh.wav` | open_a_panel_not_paper.wav | | | |
| `SFX/cham_giay.wav` | paper_open.wav | | | |
| `SFX/sung_ban.wav` | pistol_shot.wav | | | |
| `SFX/dao_rach.wav` | rach_tay.wav (đã cắt 0.36 s im lặng đầu) | | | |
