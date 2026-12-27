using DongYPharmacy.Web.Data;
using DongYPharmacy.Web.Helpers;
using DongYPharmacy.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DongYPharmacy.Web.Controllers;

/// <summary>
/// Quản lý danh mục Dược liệu / Vị thuốc Đông y (Thêm, Xem, Sửa, Xóa, Tìm kiếm).
/// </summary>
[Authorize]
public class DuocLieuController : Controller
{
    private readonly AppDbContext _db;

    public DuocLieuController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? q, int? danhMucId)
    {
        var query = _db.DuocLieus
            .Include(d => d.DanhMuc)
            .Where(d => d.TrangThai);

        if (!string.IsNullOrWhiteSpace(q))
        {
            string tuKhoa = q.Trim().ToLower();
            query = query.Where(d =>
                d.TenDuocLieu.ToLower().Contains(tuKhoa) ||
                d.MaDuocLieu.ToLower().Contains(tuKhoa) ||
                (d.TinhVi != null && d.TinhVi.ToLower().Contains(tuKhoa)) ||
                (d.QuyKinh != null && d.QuyKinh.ToLower().Contains(tuKhoa)));
        }

        if (danhMucId.HasValue && danhMucId > 0)
            query = query.Where(d => d.DanhMucId == danhMucId.Value);

        ViewBag.Search = q;
        ViewBag.DanhMucId = danhMucId;
        ViewBag.DanhMucs = await _db.DanhMucs.OrderBy(c => c.TenDanhMuc).ToListAsync();

        var danhSach = await query.OrderBy(d => d.MaDuocLieu).ToListAsync();
        return View(danhSach);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await NapDanhMucAsync();
        var maHienCo = await _db.DuocLieus.Select(d => d.MaDuocLieu).ToListAsync();
        return View(new DuocLieu
        {
            MaDuocLieu = SecurityHelper.TaoMaTiepTheo("DL", maHienCo),
            DonViTinh = "gam",
            TonToiThieu = 500,
            HanSuDung = DateTime.Today.AddMonths(12)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DuocLieu model)
    {
        model.MaDuocLieu = (model.MaDuocLieu ?? string.Empty).Trim();
        model.TenDuocLieu = (model.TenDuocLieu ?? string.Empty).Trim();
        model.DonViTinh = (model.DonViTinh ?? string.Empty).Trim();

        if (await _db.DuocLieus.AnyAsync(d => d.MaDuocLieu.ToLower() == model.MaDuocLieu.ToLower()))
            ModelState.AddModelError("MaDuocLieu", "Mã dược liệu này đã tồn tại.");

        if (!await _db.DanhMucs.AnyAsync(c => c.Id == model.DanhMucId))
            ModelState.AddModelError("DanhMucId", "Danh mục được chọn không tồn tại.");

        if (!ModelState.IsValid)
        {
            await NapDanhMucAsync();
            return View(model);
        }

        model.TrangThai = true;
        _db.DuocLieus.Add(model);
        await _db.SaveChangesAsync();

        await SecurityHelper.GhiNhatKyAsync(_db, User, "THEM_DUOC_LIEU",
            $"Thêm dược liệu {model.MaDuocLieu} - {model.TenDuocLieu}");

        TempData["Success"] = $"Đã thêm dược liệu '{model.TenDuocLieu}'.";
        if (model.GiaBan < model.GiaNhap)
        {
            TempData["Warning"] = $"Lưu ý: Giá bán ({model.GiaBan:N0} đ) của '{model.TenDuocLieu}' đang thấp hơn giá nhập ({model.GiaNhap:N0} đ).";
        }
        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _db.DuocLieus.FindAsync(id);
        if (item == null) return NotFound();

        await NapDanhMucAsync();
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DuocLieu model)
    {
        if (id != model.Id) return BadRequest();

        model.TenDuocLieu = (model.TenDuocLieu ?? string.Empty).Trim();
        model.DonViTinh = (model.DonViTinh ?? string.Empty).Trim();

        if (!await _db.DanhMucs.AnyAsync(c => c.Id == model.DanhMucId))
            ModelState.AddModelError("DanhMucId", "Danh mục được chọn không tồn tại.");

        if (!ModelState.IsValid)
        {
            await NapDanhMucAsync();
            return View(model);
        }

        var existing = await _db.DuocLieus.FindAsync(id);
        if (existing == null) return NotFound();

        existing.TenDuocLieu = model.TenDuocLieu;
        existing.DanhMucId = model.DanhMucId;
        existing.TinhVi = model.TinhVi?.Trim();
        existing.QuyKinh = model.QuyKinh?.Trim();
        existing.CongDung = model.CongDung?.Trim();
        existing.DonViTinh = model.DonViTinh;
        existing.GiaNhap = model.GiaNhap;
        existing.GiaBan = model.GiaBan;
        existing.TonToiThieu = model.TonToiThieu;
        existing.HanSuDung = model.HanSuDung;

        await _db.SaveChangesAsync();
        await SecurityHelper.GhiNhatKyAsync(_db, User, "SUA_DUOC_LIEU",
            $"Cập nhật dược liệu {existing.MaDuocLieu} - {existing.TenDuocLieu}");

        TempData["Success"] = $"Đã cập nhật dược liệu '{existing.TenDuocLieu}'.";
        if (existing.GiaBan < existing.GiaNhap)
        {
            TempData["Warning"] = $"Lưu ý: Giá bán ({existing.GiaBan:N0} đ) của '{existing.TenDuocLieu}' đang thấp hơn giá nhập ({existing.GiaNhap:N0} đ).";
        }
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _db.DuocLieus.FindAsync(id);
        if (item == null) return NotFound();

        // Xóa mềm (đổi TrangThai = false) để giữ nguyên lịch sử hóa đơn và phiếu kho cũ
        item.TrangThai = false;
        await _db.SaveChangesAsync();

        await SecurityHelper.GhiNhatKyAsync(_db, User, "XOA_DUOC_LIEU",
            $"Ngừng kinh doanh dược liệu {item.MaDuocLieu} - {item.TenDuocLieu}");

        TempData["Success"] = $"Đã xóa dược liệu '{item.TenDuocLieu}' khỏi danh sách kinh doanh.";
        return RedirectToAction("Index");
    }

    private async Task NapDanhMucAsync()
    {
        var danhMucs = await _db.DanhMucs.OrderBy(c => c.TenDanhMuc).ToListAsync();
        ViewBag.DanhMucList = new SelectList(danhMucs, "Id", "TenDanhMuc");
    }
}
