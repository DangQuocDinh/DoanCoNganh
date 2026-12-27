using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DongYPharmacy.Web.Models;

/// <summary>
/// Bảng nguoi_dung: Lưu tài khoản đăng nhập và phân quyền (Admin / NhanVien).
/// </summary>
[Table("nguoi_dung")]
public class NguoiDung
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
    [MaxLength(50)]
    [Column("ten_dang_nhap")]
    public string TenDangNhap { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    [Column("mat_khau_hash")]
    public string MatKhauHash { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    [MaxLength(100)]
    [Column("ho_ten")]
    public string HoTen { get; set; } = string.Empty;

    [MaxLength(20)]
    [Column("so_dien_thoai")]
    public string? SoDienThoai { get; set; }

    [Required]
    [MaxLength(20)]
    [Column("vai_tro")]
    public string VaiTro { get; set; } = "NhanVien"; // "Admin" hoặc "NhanVien"

    [Column("trang_thai")]
    public bool TrangThai { get; set; } = true; // true: Hoạt động, false: Đã khóa

    [Column("ngay_tao")]
    public DateTime NgayTao { get; set; } = DateTime.Now;
}

/// <summary>
/// Bảng nhat_ky_he_thong: Ghi lại các thao tác quan trọng (đăng nhập, nhập/xuất kho, bán hàng...).
/// </summary>
[Table("nhat_ky_he_thong")]
public class NhatKyHeThong
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("nguoi_dung_id")]
    public int? NguoiDungId { get; set; }

    [MaxLength(50)]
    [Column("ten_dang_nhap")]
    public string TenDangNhap { get; set; } = string.Empty;

    [MaxLength(50)]
    [Column("hanh_dong")]
    public string HanhDong { get; set; } = string.Empty;

    [MaxLength(500)]
    [Column("chi_tiet")]
    public string? ChiTiet { get; set; }

    [Column("thoi_gian")]
    public DateTime ThoiGian { get; set; } = DateTime.Now;

    [ForeignKey("NguoiDungId")]
    public NguoiDung? NguoiDung { get; set; }
}
