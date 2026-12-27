using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DongYPharmacy.Web.Models;

/// <summary>
/// Bảng khach_hang: Hồ sơ theo dõi khách hàng / bệnh nhân Đông y.
/// </summary>
[Table("khach_hang")]
public class KhachHang
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã khách hàng")]
    [MaxLength(20)]
    [Column("ma_khach_hang")]
    public string MaKhachHang { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    [MaxLength(100)]
    [Column("ho_ten")]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
    [RegularExpression(@"^0[0-9]{9,10}$", ErrorMessage = "Số điện thoại phải gồm 10–11 chữ số và bắt đầu bằng số 0")]
    [MaxLength(20)]
    [Column("so_dien_thoai")]
    public string SoDienThoai { get; set; } = string.Empty;

    [Range(1900, 2030, ErrorMessage = "Năm sinh phải nằm trong khoảng từ 1900 đến 2030")]
    [Column("nam_sinh")]
    public int? NamSinh { get; set; }

    [MaxLength(10)]
    [Column("gioi_tinh")]
    public string? GioiTinh { get; set; }

    [MaxLength(255)]
    [Column("dia_chi")]
    public string? DiaChi { get; set; }

    [MaxLength(100)]
    [Column("the_trang")]
    public string? TheTrang { get; set; }

    [MaxLength(255)]
    [Column("di_ung")]
    public string? DiUng { get; set; }

    [MaxLength(500)]
    [Column("tien_su_benh")]
    public string? TienSuBenh { get; set; }

    [Column("ngay_hen_tai_kham")]
    public DateTime? NgayHenTaiKham { get; set; }

    [Column("ngay_tao")]
    public DateTime NgayTao { get; set; } = DateTime.Now;

    public List<HoaDon> HoaDons { get; set; } = new();
}
