using System.ComponentModel.DataAnnotations;

namespace DongYPharmacy.Web.Models;

// =========================================================================
// Các ViewModel dùng để nhận dữ liệu từ Form và truyền dữ liệu ra View
// =========================================================================

public class LoginViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
    public string TenDangNhap { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    public string MatKhau { get; set; } = string.Empty;
}

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
    public string MatKhauCu { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới phải có ít nhất 6 ký tự")]
    public string MatKhauMoi { get; set; } = string.Empty;

    [Compare("MatKhauMoi", ErrorMessage = "Mật khẩu xác nhận không khớp")]
    public string XacNhanMatKhau { get; set; } = string.Empty;
}

public class TaoPhieuKhoViewModel
{
    public string LoaiPhieu { get; set; } = "Nhap"; // "Nhap" hoặc "Xuat"
    public string? NhaCungCap { get; set; }
    public string? LyDo { get; set; }
    public List<PhieuKhoDongInput> Items { get; set; } = new();
}

public class PhieuKhoDongInput
{
    public int DuocLieuId { get; set; }
    public decimal SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public DateTime? HanSuDungMoi { get; set; }
}

public class TaoHoaDonViewModel
{
    public int? KhachHangId { get; set; }
    public string LoaiBan { get; set; } = "BanTheoThang"; // "BanTheoThang" hoặc "BanLe"
    public int SoThang { get; set; } = 1;
    public string? ChanDoan { get; set; }
    public string? CachSacThuoc { get; set; }
    public decimal GiamGia { get; set; }
    public string PhuongThucThanhToan { get; set; } = "TienMat"; // "TienMat" hoặc "ChuyenKhoan"
    public decimal? TienKhachDua { get; set; }
    public string? MaGiaoDich { get; set; }
    public DateTime? NgayHenTaiKham { get; set; }
    public List<HoaDonDongInput> Items { get; set; } = new();
}

public class HoaDonDongInput
{
    public int DuocLieuId { get; set; }
    // Nếu BanTheoThang: đây là liều lượng / 1 thang (hệ thống tự nhân với SoThang)
    // Nếu BanLe: đây là số lượng bán trực tiếp
    public decimal SoLuong { get; set; }
}

public class ThongKeViewModel
{
    public DateTime TuNgay { get; set; }
    public DateTime DenNgay { get; set; }
    public decimal TongDoanhThu { get; set; }
    public decimal TongGiaVon { get; set; }
    public decimal LoiNhuan => TongDoanhThu - TongGiaVon;
    public decimal TongTienNhapKho { get; set; }
    public int SoHoaDon { get; set; }

    public List<DoanhThuNgayRow> DoanhThuTheoNgay { get; set; } = new();
    public List<TopDuocLieuRow> TopDuocLieus { get; set; } = new();
    public List<ThanhToanRow> TheoPhuongThuc { get; set; } = new();
}

public class DoanhThuNgayRow
{
    public string Ngay { get; set; } = string.Empty;
    public int SoDon { get; set; }
    public decimal DoanhThu { get; set; }
    public decimal LoiNhuan { get; set; }
}

public class TopDuocLieuRow
{
    public string MaDuocLieu { get; set; } = string.Empty;
    public string TenDuocLieu { get; set; } = string.Empty;
    public string DonViTinh { get; set; } = string.Empty;
    public decimal SoLuongBan { get; set; }
    public decimal DoanhThu { get; set; }
}

public class ThanhToanRow
{
    public string TenPhuongThuc { get; set; } = string.Empty;
    public int SoDon { get; set; }
    public decimal TongTien { get; set; }
}
