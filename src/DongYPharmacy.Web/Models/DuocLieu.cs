using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DongYPharmacy.Web.Models;

/// <summary>
/// Bảng danh_muc: Nhóm dược liệu Đông y (Bổ khí, Bổ huyết, Thanh nhiệt...).
/// </summary>
[Table("danh_muc")]
public class DanhMuc
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên danh mục")]
    [MaxLength(100)]
    [Column("ten_danh_muc")]
    public string TenDanhMuc { get; set; } = string.Empty;

    [MaxLength(255)]
    [Column("mo_ta")]
    public string? MoTa { get; set; }

    public List<DuocLieu> DuocLieus { get; set; } = new();
}

/// <summary>
/// Bảng duoc_lieu: Lưu thông tin vị thuốc/thành phẩm Đông y, số lượng tồn kho và hạn sử dụng.
/// </summary>
[Table("duoc_lieu")]
public class DuocLieu
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã dược liệu")]
    [MaxLength(20)]
    [Column("ma_duoc_lieu")]
    public string MaDuocLieu { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên dược liệu")]
    [MaxLength(150)]
    [Column("ten_duoc_lieu")]
    public string TenDuocLieu { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn danh mục hợp lệ")]
    [Column("danh_muc_id")]
    public int DanhMucId { get; set; }

    [MaxLength(100)]
    [Column("tinh_vi")]
    public string? TinhVi { get; set; }

    [MaxLength(100)]
    [Column("quy_kinh")]
    public string? QuyKinh { get; set; }

    [MaxLength(500)]
    [Column("cong_dung")]
    public string? CongDung { get; set; }

    [Required]
    [MaxLength(20)]
    [Column("don_vi_tinh")]
    public string DonViTinh { get; set; } = "gam";

    [Range(0, 1000000000, ErrorMessage = "Giá nhập phải lớn hơn hoặc bằng 0")]
    [Column("gia_nhap")]
    public decimal GiaNhap { get; set; }

    [Range(0, 1000000000, ErrorMessage = "Giá bán phải lớn hơn hoặc bằng 0")]
    [Column("gia_ban")]
    public decimal GiaBan { get; set; }

    [Range(0, 1000000000, ErrorMessage = "Số lượng tồn kho phải lớn hơn hoặc bằng 0")]
    [Column("so_luong_ton")]
    public decimal SoLuongTon { get; set; }

    [Range(0, 1000000000, ErrorMessage = "Mức tồn tối thiểu phải lớn hơn hoặc bằng 0")]
    [Column("ton_toi_thieu")]
    public decimal TonToiThieu { get; set; } = 500;

    [Column("han_su_dung")]
    public DateTime? HanSuDung { get; set; }

    [Column("trang_thai")]
    public bool TrangThai { get; set; } = true;

    [ForeignKey("DanhMucId")]
    public DanhMuc? DanhMuc { get; set; }
}
