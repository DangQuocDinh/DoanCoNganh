using DongYPharmacy.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DongYPharmacy.Web.Controllers;

/// <summary>
/// Trang chủ Dashboard: Hiển thị số liệu tổng quan, cảnh báo kho và lịch hẹn tái khám.
/// </summary>
[Authorize]
public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var dauThang = new DateTime(today.Year, today.Month, 1);

        // 1. Doanh thu hôm nay và tháng này
        var hoaDonsThangNay = await _db.HoaDons
            .Where(h => h.NgayLap >= dauThang)
            .ToListAsync();

        ViewBag.DoanhThuHomNay = hoaDonsThangNay
            .Where(h => h.NgayLap.Date == today)
            .Sum(h => h.ThanhTien);

        ViewBag.SoDonHomNay = hoaDonsThangNay.Count(h => h.NgayLap.Date == today);
        ViewBag.DoanhThuThangNay = hoaDonsThangNay.Sum(h => h.ThanhTien);
        ViewBag.LoiNhuanThangNay = hoaDonsThangNay.Sum(h => h.ThanhTien - h.TongGiaVon);

        // 2. Dược liệu & Cảnh báo tồn kho, cận date
        var duocLieus = await _db.DuocLieus
            .Include(d => d.DanhMuc)
            .Where(d => d.TrangThai)
            .ToListAsync();

        ViewBag.TongDuocLieu = duocLieus.Count;
        ViewBag.GiaTriTonKho = duocLieus.Sum(d => d.SoLuongTon * d.GiaNhap);

        // Dược liệu có tồn kho <= mức tối thiểu
        ViewBag.SapHetHang = duocLieus
            .Where(d => d.SoLuongTon <= d.TonToiThieu)
            .OrderBy(d => d.SoLuongTon)
            .ToList();

        // Dược liệu sắp hết hạn trong vòng 45 ngày tới
        ViewBag.CanDate = duocLieus
            .Where(d => d.HanSuDung.HasValue && d.HanSuDung.Value <= today.AddDays(45) && d.SoLuongTon > 0)
            .OrderBy(d => d.HanSuDung)
            .ToList();

        // 3. Khách hàng & Lịch hẹn tái khám sắp tới
        ViewBag.TongKhachHang = await _db.KhachHangs.CountAsync();
        ViewBag.TongLichTaiKham = await _db.KhachHangs
            .CountAsync(k => k.NgayHenTaiKham.HasValue && k.NgayHenTaiKham.Value >= today);
        ViewBag.LichTaiKham = await _db.KhachHangs
            .Where(k => k.NgayHenTaiKham.HasValue && k.NgayHenTaiKham.Value >= today)
            .OrderBy(k => k.NgayHenTaiKham)
            .Take(5)
            .ToListAsync();

        // 4. Hóa đơn gần đây
        ViewBag.HoaDonGanDay = await _db.HoaDons
            .Include(h => h.KhachHang)
            .OrderByDescending(h => h.NgayLap)
            .Take(5)
            .ToListAsync();

        return View();
    }
}
