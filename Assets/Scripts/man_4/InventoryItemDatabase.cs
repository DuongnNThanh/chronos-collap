using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cơ sở dữ liệu Tên hiển thị (khi di chuột vào ô túi đồ) và Chi tiết vật phẩm (khi click chuột phải).
/// </summary>
public static class InventoryItemDatabase
{
    public struct ItemMeta
    {
        public string displayName;
        public string description;

        public ItemMeta(string name, string desc)
        {
            displayName = name;
            description = desc;
        }
    }

    private static readonly Dictionary<string, ItemMeta> Items = new Dictionary<string, ItemMeta>
    {
        { "kinh_lup", new ItemMeta("Kính lúp cổ", "Chiếc kính lúp dùng để soi các chi tiết nhỏ và dòng chữ ẩn trên vật thể.") },
        { "manh_kinh", new ItemMeta("Mảnh kính vỡ", "Mảnh kính sắc nhọn rơi ra từ khung ảnh con gái Elias. Có thể dùng để cắt dây hoặc chỉ buộc.") },
        { "chia_khoa_nho", new ItemMeta("Chìa khóa đồng nhỏ", "Chiếc chìa khóa nhỏ rơi ra sau khi bức ảnh ngừng nhiễu. Vừa với ổ khóa trên tủ thuốc y tế.") },
        { "con_y_te", new ItemMeta("Cồn y tế", "Cồn sát khuẩn nồng độ cao lấy từ tủ thuốc. Nguyên liệu dung môi cần thiết để đun chiết xuất thuốc giải.") },
        { "ong_tiem", new ItemMeta("Ống tiêm rỗng", "Ống tiêm thủy tinh chia vạch ml. Dùng để rút mẫu máu ở vùng cổ người nhiễm hoặc hút đúng liều 4ml Vaccine.") },
        { "cai_keo", new ItemMeta("Cái kéo y tế", "Chiếc kéo kim loại sắc bén trong tủ thuốc. Dùng để cắt lớp vải áo dày khi cần thiết.") },
        { "lam_kinh_trang", new ItemMeta("Lam kính trắng (Chưa có mẫu)", "Tấm kính tiêu bản sạch thu được trong túi áo xác bác sĩ. Hãy đặt lên Kính hiển vi rồi nhỏ mẫu máu vào.") },
        { "ong_tiem_mau", new ItemMeta("Ống tiêm chứa mẫu máu", "Ống tiêm đã rút gần đầy máu nhiễm X-1912 từ cổ xác bác sĩ. Hãy nhỏ mẫu máu này lên Lam kính trắng trên Kính hiển vi.") },
        { "cuon_phim", new ItemMeta("Cuộn phim chưa rửa", "Cuộn phim thu được từ túi áo xác bác sĩ bảo hộ. Hãy cho vào Máy phim ảnh trong Buồng tối (Darkroom).") },
        { "kep_gap_phim", new ItemMeta("Kẹp gắp phim", "Kẹp sắt chuyên dụng cứng cáp trong buồng tối. Dùng để gắp giấy ảnh khỏi khay hóa chất hoặc gõ vào thanh sắt mục.") },
        { "key_lab", new ItemMeta("Chìa khóa mật thất", "Chiếc chìa khóa lấy từ dưới cống thoát nước phòng bệnh nhân. Vừa khít với ổ khóa ẩn dưới gầm ga giường nhà Elias!") },
        { "giay_anh_trang", new ItemMeta("Giấy ảnh đã rọi (Chưa hiện hình)", "Tờ giấy ảnh vừa in ra từ Máy phim ảnh. Hãy nhúng vào Khay A (Hiện hình) trong khoảng 3 giây rồi dùng Kẹp gắp vớt lên.") },
        { "giay_anh_buoc1", new ItemMeta("Giấy ảnh mờ (Đã qua Khay A)", "Các mảng tối bắt đầu xuất hiện lờ mờ. Tiếp theo hãy nhúng vào Khay B (Nước sạch) khoảng 1 giây rồi dùng Kẹp gắp vớt lên.") },
        { "giay_anh_buoc2", new ItemMeta("Giấy ảnh hiện nhẹ (Đã qua Khay B)", "Chuỗi xoắn ADN và bông hoa đỏ đã hiện mờ. Bước cuối: nhúng vào Khay C (Cố định) khoảng 2 giây rồi dùng Kẹp gắp vớt lên.") },
        { "giay_anh", new ItemMeta("Giấy ảnh hoàn thiện", "Ảnh chụp rõ xoắn kép ADN của virus X-1912, bông hoa rễ đỏ trên ngực, dòng chữ 'Người đầu tiên: VOSS, E.' và 4 mũi tên góc trên: Xuống - Phải - Lên - Trái.") },
        { "lam_kinh_mau", new ItemMeta("Lam kính mẫu máu", "Mẫu máu nhiễm virus X-1912. Đặt lên Kính hiển vi để phân tích số gai protein.") },
        { "num_xoay_tho", new ItemMeta("Núm xoay tiêu cự thô", "Bánh răng cưa sắt gỉ của Kính hiển vi. Lắp vào ổ bên TRÁI để chỉnh tiêu cự bước lớn.") },
        { "num_xoay_tinh", new ItemMeta("Núm xoay tiêu cự tinh", "Núm đồng chia vạch mịn của Kính hiển vi. Lắp vào ổ bên PHẢI để tinh chỉnh tiêu cự sắc nét.") },
        { "chay_gia", new ItemMeta("Cái chày sứ", "Chiếc chày sứ nặng tay. Dùng để giã nhuyễn Hoa Rễ Đỏ trong cối thành bột mịn.") },
        { "bot_hoa_do", new ItemMeta("Bột Hoa Rễ Đỏ", "Bột thảo dược đỏ mịn thu được sau khi giã Hoa Rễ Đỏ. Cho vào Ống nghiệm đun cùng Cồn y tế.") },
        { "dung_dich_chiet_xuat", new ItemMeta("Dung dịch chiết xuất (Đã đun)", "Hỗn hợp kháng thể đun sôi từ Bột hoa và Cồn y tế. Kéo rót vào Phễu lọc đủ 4 lần (4ml) để thu Vaccine.") },
        { "bao_cao_gen", new ItemMeta("Báo cáo phân tích Gen", "Báo cáo của Elias: 'Số gai: 4 gai. Vậy thì, liều vaccine phải: 4ml/người.'") },
        { "hoa_re_do", new ItemMeta("Bông Hoa Rễ Đỏ", "Loài hoa ký sinh mọc xuyên qua lồng ngực người nhiễm bệnh, rễ của nó chứa kháng thể gốc để giã và điều chế Vaccine.") },
        { "ong_tiem_vaccine", new ItemMeta("Ống tiêm Vaccine (4ml)", "Chứa đúng 4ml huyết thanh điều chế từ Hoa Rễ Đỏ và Cồn y tế. Hãy bơm vào Hệ thống thông gió để phát tán!") },
    };

    public static ItemMeta GetMeta(string itemID)
    {
        if (string.IsNullOrEmpty(itemID))
            return new ItemMeta("", "");

        if (itemID == "bao_cao_gen")
        {
            if (Man4GameState.HasGenReport)
            {
                return new ItemMeta(
                    "Báo cáo phân tích Gen (Hoàn chỉnh)",
                    "Virus X-1912. Gen gốc: Hoa Rễ Đỏ.\nThuốc giải: chiết xuất rễ + cồn y tế.\nSố gai: 4 gai.\nLiều chuẩn: 4ml/người.");
            }
            return new ItemMeta(
                "Báo cáo Gen (Chưa đủ số liệu)",
                "Virus X-1912. Gen gốc: Hoa Rễ Đỏ.\nThuốc giải: chiết xuất rễ + cồn y tế.\nSố gai: [ ... ] gai.\nLiều chuẩn: ... ml (cần soi mẫu máu trên Kính hiển vi để đếm số gai).");
        }

        if (Items.TryGetValue(itemID, out ItemMeta meta))
            return meta;

        // Fallback đẹp cho các item từ màn khác nếu có
        string formatted = itemID.Replace("_", " ");
        return new ItemMeta(char.ToUpper(formatted[0]) + formatted.Substring(1), "Vật phẩm thu thập được trong hành trình xuyên thời gian.");
    }
}
