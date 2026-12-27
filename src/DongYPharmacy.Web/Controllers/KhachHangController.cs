using DongYPharmacy.Web.Data;
using DongYPharmacy.Web.Helpers;
using DongYPharmacy.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DongYPharmacy.Web.Controllers;

/// <summary>
/// Quản lý và theo dõi Khách hàng / Bệnh nhân Đông y (Thể trạng, Dị ứng, Tái khám, Lịch sử đơn thuốc).
/// </summary>
[Authorize]
public class KhachHangController : Controller
{
    private readonly AppDbContext _db;

    public KhachHangController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? q, bool? taiKham)
    {
        var query = _db.KhachHangs.Include(k => k.HoaDons).AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            string tuKhoa = q.Trim().ToLower();
            query = query.Where(k =>
                k.HoTen.ToLower().Contains(tuKhoa) ||
                k.SoDienThoai.Contains(tuKhoa) ||
                k.MaKhachHang.ToLower().Contains(tuKhoa) ||
                (k.TheTrang != null && k.TheTrang.ToLower().Contains(tuKhoa)));
        }

        if (taiKham == true)
            query = query.Where(k => k.NgayHenTaiKham.HasValue && k.NgayHenTaiKham.Value >= DateTime.Today);

        ViewBag.Search = q;
        ViewBag.TaiKham = taiKham == true;

        var list = await query.OrderByDescending(k => k.NgayTao).ToListAsync();
        return View(list);
    }

    // Xem hồ sơ bệnh nhân kèm lịch sử các đơn thuốc đã bốc
    public async Task<IActionResult> Details(int id)
    {
        var kh = await _db.KhachHangs
            .Include(k => k.HoaDons.OrderByDescending(h => h.NgayLap))
            .ThenInclude(h => h.ChiTiets)
            .ThenInclude(c => c.DuocLieu)
            .FirstOrDefaultAsync(k => k.Id == id);

        if (kh == null) return NotFound();
        return View(kh);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var maHienCo = await _db.KhachHangs.Select(k => k.MaKhachHang).ToListAsync();
        return View(new KhachHang
        {
            MaKhachHang = SecurityHelper.TaoMaTiepTheo("KH", maHienCo),
            GioiTinh = "Nam"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(KhachHang model)
    {
        model.MaKhachHang = (model.MaKhachHang ?? string.Empty).Trim();
        model.HoTen = (model.HoTen ?? string.Empty).Trim();
        model.SoDienThoai = (model.SoDienThoai ?? string.Empty).Trim();

        if (await _db.KhachHangs.AnyAsync(k => k.MaKhachHang.ToLower() == model.MaKhachHang.ToLower()))
            ModelState.AddModelError("MaKhachHang", "Mã khách hàng đã tồn tại.");

        if (model.NamSinh.HasValue && model.NamSinh.Value > DateTime.Today.Year)
            ModelState.AddModelError("NamSinh", $"Năm sinh không được lớn hơn năm hiện tại ({DateTime.Today.Year}).");

        if (model.NgayHenTaiKham.HasValue && model.NgayHenTaiKham.Value.Date < DateTime.Today)
            ModelState.AddModelError("NgayHenTaiKham", $"Ngày hẹn tái khám không được trước ngày hôm nay ({DateTime.Today:dd/MM/yyyy}).");

        if (!ModelState.IsValid)
            return View(model);

        model.GioiTinh = model.GioiTinh == "Nữ" ? "Nữ" : "Nam";
        model.NgayTao = DateTime.Now;
        _db.KhachHangs.Add(model);
        await _db.SaveChangesAsync();

        await SecurityHelper.GhiNhatKyAsync(_db, User, "THEM_KHACH_HANG",
            $"Thêm hồ sơ khách hàng {model.MaKhachHang} - {model.HoTen}");

        TempData["Success"] = $"Đã thêm khách hàng '{model.HoTen}'.";
        return RedirectToAction("Details", new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var kh = await _db.KhachHangs.FindAsync(id);
        if (kh == null) return NotFound();
        return View(kh);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, KhachHang model)
    {
        if (id != model.Id) return BadRequest();

        model.HoTen = (model.HoTen ?? string.Empty).Trim();
        model.SoDienThoai = (model.SoDienThoai ?? string.Empty).Trim();

        if (model.NamSinh.HasValue && model.NamSinh.Value > DateTime.Today.Year)
            ModelState.AddModelError("NamSinh", $"Năm sinh không được lớn hơn năm hiện tại ({DateTime.Today.Year}).");

        if (model.NgayHenTaiKham.HasValue && model.NgayHenTaiKham.Value.Date < DateTime.Today)
            ModelState.AddModelError("NgayHenTaiKham", $"Ngày hẹn tái khám không được trước ngày hôm nay ({DateTime.Today:dd/MM/yyyy}).");

        if (!ModelState.IsValid) return View(model);

        var existing = await _db.KhachHangs.FindAsync(id);
        if (existing == null) return NotFound();

        existing.HoTen = model.HoTen;
        existing.SoDienThoai = model.SoDienThoai;
        existing.NamSinh = model.NamSinh;
        existing.GioiTinh = model.GioiTinh == "Nữ" ? "Nữ" : "Nam";
        existing.DiaChi = model.DiaChi?.Trim();
        existing.TheTrang = model.TheTrang?.Trim();
        existing.DiUng = model.DiUng?.Trim();
        existing.TienSuBenh = model.TienSuBenh?.Trim();
        existing.NgayHenTaiKham = model.NgayHenTaiKham;

        await _db.SaveChangesAsync();
        await SecurityHelper.GhiNhatKyAsync(_db, User, "SUA_KHACH_HANG",
            $"Cập nhật hồ sơ khách hàng {existing.MaKhachHang} - {existing.HoTen}");

        TempData["Success"] = $"Đã cập nhật hồ sơ '{existing.HoTen}'.";
        return RedirectToAction("Details", new { id = existing.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var kh = await _db.KhachHangs.FindAsync(id);
        if (kh == null) return NotFound();

        _db.KhachHangs.Remove(kh);
        await _db.SaveChangesAsync();

        await SecurityHelper.GhiNhatKyAsync(_db, User, "XOA_KHACH_HANG",
            $"Xóa hồ sơ khách hàng {kh.MaKhachHang} - {kh.HoTen}");

        TempData["Success"] = $"Đã xóa khách hàng '{kh.HoTen}'.";
        return RedirectToAction("Index");
    }
}
