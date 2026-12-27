using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DongYPharmacy.Web.Models;

/// <summary>
/// Bảng hoa_don: Lưu thông tin hóa đơn bán hàng / bốc thuốc theo thang và thanh toán.
/// </summary>
[Table("hoa_don")]
public class HoaDon
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [MaxLength(30)]
    [Column("ma_hoa_don")]
    public string MaHoaDon { get; set; } = string.Empty;

    [Column("khach_hang_id")]
    public int? KhachHangId { get; set; }

    [Column("nguoi_lap_id")]
    public int NguoiLapId { get; set; }

    [Required]
    [MaxLength(20)]
    [Column("loai_ban")]
    public string LoaiBan { get; set; } = "BanTheoThang"; // "BanTheoThang" hoặc "BanLe"

    [Column("so_thang")]
    public int SoThang { get; set; } = 1;

    [MaxLength(255)]
    [Column("chan_doan")]
    public string? ChanDoan { get; set; }

    [MaxLength(500)]
    [Column("cach_sac_thuoc")]
    public string? CachSacThuoc { get; set; }

    [Column("tong_tien_hang")]
    public decimal TongTienHang { get; set; }

    [Column("giam_gia")]
    public decimal GiamGia { get; set; }

    [Column("thanh_tien")]
    public decimal ThanhTien { get; set; }

    [Column("tong_gia_von")]
    public decimal TongGiaVon { get; set; }

    [Required]
    [MaxLength(20)]
    [Column("phuong_thuc_thanh_toan")]
    public string PhuongThucThanhToan { get; set; } = "TienMat"; // "TienMat" hoặc "ChuyenKhoan"

    [Column("tien_khach_dua")]
    public decimal TienKhachDua { get; set; }

    [Column("tien_thua")]
    public decimal TienThua { get; set; }

    [MaxLength(100)]
    [Column("ma_giao_dich")]
    public string? MaGiaoDich { get; set; }

    [Column("ngay_lap")]
    public DateTime NgayLap { get; set; } = DateTime.Now;

    [ForeignKey("KhachHangId")]
    public KhachHang? KhachHang { get; set; }

    [ForeignKey("NguoiLapId")]
    public NguoiDung? NguoiLap { get; set; }

    public List<ChiTietHoaDon> ChiTiets { get; set; } = new();
}

/// <summary>
/// Bảng chi_tiet_hoa_don: Các vị thuốc / thành phẩm đã bán trong hóa đơn.
/// </summary>
[Table("chi_tiet_hoa_don")]
public class ChiTietHoaDon
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("hoa_don_id")]
    public int HoaDonId { get; set; }

    [Column("duoc_lieu_id")]
    public int DuocLieuId { get; set; }

    [Column("so_luong")]
    public decimal SoLuong { get; set; }

    [Column("don_gia")]
    public decimal DonGia { get; set; }

    /// <summary>Tổng giá vốn của dòng chi tiết (= SoLuong * GiaNhap tại thời điểm bán).</summary>
    [Column("gia_von")]
    public decimal GiaVon { get; set; }

    [Column("thanh_tien")]
    public decimal ThanhTien { get; set; }

    [ForeignKey("HoaDonId")]
    public HoaDon? HoaDon { get; set; }

    [ForeignKey("DuocLieuId")]
    public DuocLieu? DuocLieu { get; set; }
}
