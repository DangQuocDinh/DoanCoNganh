using DongYPharmacy.Web.Data;
using DongYPharmacy.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DongYPharmacy.Web.Controllers;

/// <summary>
/// Thống kê doanh thu, chi phí nhập kho, lợi nhuận ước tính, phương thức thanh toán và top dược liệu bán chạy.
/// </summary>
[Authorize]
public class ThongKeController : Controller
{
    private readonly AppDbContext _db;

    public ThongKeController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(DateTime? tuNgay, DateTime? denNgay)
    {
        var from = (tuNgay ?? DateTime.Today.AddDays(-29)).Date;
        var to = (denNgay ?? DateTime.Today).Date;
        if (to < from) (from, to) = (to, from);
        var toEnd = to.AddDays(1);

        // Lấy các hóa đơn trong khoảng thời gian đã chọn
        var hoaDons = await _db.HoaDons
            .Include(h => h.ChiTiets)
            .ThenInclude(c => c.DuocLieu)
            .Where(h => h.NgayLap >= from && h.NgayLap < toEnd)
            .ToListAsync();

        // Tổng chi phí nhập kho trong kỳ
        decimal tongNhapKho = await _db.PhieuKhos
            .Where(p => p.LoaiPhieu == "Nhap" && p.NgayLap >= from && p.NgayLap < toEnd)
            .SumAsync(p => p.TongTien);

        var vm = new ThongKeViewModel
        {
            TuNgay = from,
            DenNgay = to,
            TongDoanhThu = hoaDons.Sum(h => h.ThanhTien),
            TongGiaVon = hoaDons.Sum(h => h.TongGiaVon),
            TongTienNhapKho = tongNhapKho,
            SoHoaDon = hoaDons.Count,

            // Gom doanh thu theo từng ngày để vẽ biểu đồ Chart.js
            DoanhThuTheoNgay = hoaDons
                .GroupBy(h => h.NgayLap.Date)
                .OrderBy(g => g.Key)
                .Select(g => new DoanhThuNgayRow
                {
                    Ngay = g.Key.ToString("dd/MM/yyyy"),
                    SoDon = g.Count(),
                    DoanhThu = g.Sum(x => x.ThanhTien),
                    LoiNhuan = g.Sum(x => x.ThanhTien - x.TongGiaVon)
                })
                .ToList(),

            // Top 10 dược liệu bán chạy theo doanh thu
            TopDuocLieus = hoaDons
                .SelectMany(h => h.ChiTiets)
                .GroupBy(c => new
                {
                    Ma = c.DuocLieu?.MaDuocLieu ?? "",
                    Ten = c.DuocLieu?.TenDuocLieu ?? "",
                    Dvt = c.DuocLieu?.DonViTinh ?? ""
                })
                .Select(g => new TopDuocLieuRow
                {
                    MaDuocLieu = g.Key.Ma,
                    TenDuocLieu = g.Key.Ten,
                    DonViTinh = g.Key.Dvt,
                    SoLuongBan = g.Sum(x => x.SoLuong),
                    DoanhThu = g.Sum(x => x.ThanhTien)
                })
                .OrderByDescending(x => x.DoanhThu)
                .Take(10)
                .ToList(),

            // Thống kê theo phương thức thanh toán
            TheoPhuongThuc = hoaDons
                .GroupBy(h => h.PhuongThucThanhToan)
                .Select(g => new ThanhToanRow
                {
                    TenPhuongThuc = g.Key == "TienMat" ? "Tiền mặt" : "Chuyển khoản",
                    SoDon = g.Count(),
                    TongTien = g.Sum(x => x.ThanhTien)
                })
                .ToList()
        };

        return View(vm);
    }
}
