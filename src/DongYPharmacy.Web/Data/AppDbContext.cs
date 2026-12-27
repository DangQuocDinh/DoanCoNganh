using DongYPharmacy.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace DongYPharmacy.Web.Data;

/// <summary>
/// Lớp cầu nối giữa ứng dụng ASP.NET Core MVC và 9 bảng trong CSDL MySQL (Entity Framework Core).
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<NguoiDung> NguoiDungs { get; set; }
    public DbSet<NhatKyHeThong> NhatKyHeThongs { get; set; }
    public DbSet<DanhMuc> DanhMucs { get; set; }
    public DbSet<DuocLieu> DuocLieus { get; set; }
    public DbSet<PhieuKho> PhieuKhos { get; set; }
    public DbSet<ChiTietPhieuKho> ChiTietPhieuKhos { get; set; }
    public DbSet<KhachHang> KhachHangs { get; set; }
    public DbSet<HoaDon> HoaDons { get; set; }
    public DbSet<ChiTietHoaDon> ChiTietHoaDons { get; set; }
}
