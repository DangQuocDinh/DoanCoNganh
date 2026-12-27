using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DongYPharmacy.Web.Models;

/// <summary>
/// Bảng phieu_kho: Dùng chung cho cả Phiếu Nhập kho (LoaiPhieu = "Nhap") và Phiếu Xuất kho (LoaiPhieu = "Xuat").
/// </summary>
[Table("phieu_kho")]
public class PhieuKho
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [MaxLength(30)]
    [Column("ma_phieu")]
    public string MaPhieu { get; set; } = string.Empty;

    [Required]
    [MaxLength(10)]
    [Column("loai_phieu")]
    public string LoaiPhieu { get; set; } = "Nhap"; // "Nhap" hoặc "Xuat"

    [Column("nguoi_lap_id")]
    public int NguoiLapId { get; set; }

    [MaxLength(150)]
    [Column("nha_cung_cap")]
    public string? NhaCungCap { get; set; }

    [MaxLength(255)]
    [Column("ly_do")]
    public string? LyDo { get; set; }

    [Column("tong_tien")]
    public decimal TongTien { get; set; }

    [Column("ngay_lap")]
    public DateTime NgayLap { get; set; } = DateTime.Now;

    [ForeignKey("NguoiLapId")]
    public NguoiDung? NguoiLap { get; set; }

    public List<ChiTietPhieuKho> ChiTiets { get; set; } = new();
}

/// <summary>
/// Bảng chi_tiet_phieu_kho: Danh sách các dược liệu trong mỗi phiếu nhập/xuất kho.
/// </summary>
[Table("chi_tiet_phieu_kho")]
public class ChiTietPhieuKho
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("phieu_kho_id")]
    public int PhieuKhoId { get; set; }

    [Column("duoc_lieu_id")]
    public int DuocLieuId { get; set; }

    [Column("so_luong")]
    public decimal SoLuong { get; set; }

    [Column("don_gia")]
    public decimal DonGia { get; set; }

    [Column("thanh_tien")]
    public decimal ThanhTien { get; set; }

    [ForeignKey("PhieuKhoId")]
    public PhieuKho? PhieuKho { get; set; }

    [ForeignKey("DuocLieuId")]
    public DuocLieu? DuocLieu { get; set; }
}
