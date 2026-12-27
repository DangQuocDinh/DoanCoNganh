using DongYPharmacy.Web.Data;
using DongYPharmacy.Web.Helpers;
using DongYPharmacy.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DongYPharmacy.Web.Controllers;

/// <summary>
/// Quản lý Nhập kho và Xuất kho dược liệu (cập nhật tồn kho trực tiếp trên bảng duoc_lieu).
/// </summary>
[Authorize]
public class KhoController : Controller
{
    private readonly AppDbContext _db;

    public KhoController(AppDbContext db)
    {
        _db = db;
    }

    // Danh sách tất cả phiếu nhập & phiếu xuất kho
    public async Task<IActionResult> Index(string? loai)
    {
        var query = _db.PhieuKhos
            .Include(p => p.NguoiLap)
            .Include(p => p.ChiTiets)
            .AsQueryable();

        if (loai == "Nhap" || loai == "Xuat")
            query = query.Where(p => p.LoaiPhieu == loai);

        ViewBag.Loai = loai;
        var list = await query.OrderByDescending(p => p.NgayLap).ToListAsync();
        return View(list);
    }

    // Xem chi tiết một phiếu nhập hoặc phiếu xuất
    public async Task<IActionResult> Details(int id)
    {
        var phieu = await _db.PhieuKhos
            .Include(p => p.NguoiLap)
            .Include(p => p.ChiTiets)
            .ThenInclude(c => c.DuocLieu)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (phieu == null) return NotFound();
        return View(phieu);
    }

    // Form lập Phiếu Nhập kho
    [HttpGet]
    public async Task<IActionResult> NhapKho()
    {
        await NapDuocLieuNhapAsync();
        return View(new TaoPhieuKhoViewModel { LoaiPhieu = "Nhap" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NhapKho(TaoPhieuKhoViewModel model)
    {
        var dongHopLe = (model.Items ?? new()).Where(i => i.DuocLieuId > 0 && i.SoLuong > 0).ToList();
        if (dongHopLe.Count == 0)
        {
            TempData["Error"] = "Vui lòng chọn ít nhất 1 dược liệu với số lượng lớn hơn 0 để nhập kho.";
            await NapDuocLieuNhapAsync();
            return View(model);
        }

        if (dongHopLe.Any(i => i.DonGia < 0))
        {
            TempData["Error"] = "Đơn giá nhập không được nhỏ hơn 0.";
            await NapDuocLieuNhapAsync();
            return View(model);
        }

        // Gộp các dòng chọn trùng cùng 1 dược liệu
        var nhomItems = dongHopLe
            .GroupBy(x => x.DuocLieuId)
            .Select(g =>
            {
                decimal tongSl = g.Sum(x => x.SoLuong);
                decimal tongTt = g.Sum(x => x.SoLuong * x.DonGia);
                decimal donGiaBq = tongSl > 0 ? Math.Round(tongTt / tongSl, 2) : 0;
                DateTime? hsdGanNhat = g
                    .Where(x => x.HanSuDungMoi.HasValue)
                    .Select(x => x.HanSuDungMoi!.Value.Date)
                    .OrderBy(d => d)
                    .Cast<DateTime?>()
                    .FirstOrDefault();

                return new
                {
                    DuocLieuId = g.Key,
                    SoLuong = tongSl,
                    DonGia = donGiaBq,
                    ThanhTien = tongTt,
                    HanSuDungMoi = hsdGanNhat
                };
            })
            .ToList();

        // Dùng Transaction để đảm bảo lưu phiếu và cộng tồn kho diễn ra đồng thời
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            string maPhieu = SecurityHelper.TaoMaChungTu("PN");
            while (await _db.PhieuKhos.AnyAsync(p => p.MaPhieu == maPhieu))
                maPhieu = SecurityHelper.TaoMaChungTu("PN");

            var phieu = new PhieuKho
            {
                MaPhieu = maPhieu,
                LoaiPhieu = "Nhap",
                NguoiLapId = SecurityHelper.GetCurrentUserId(User),
                NhaCungCap = model.NhaCungCap,
                LyDo = string.IsNullOrWhiteSpace(model.LyDo) ? "Nhập bổ sung dược liệu" : model.LyDo,
                NgayLap = DateTime.Now
            };

            decimal tongTien = 0;
            var canhBaoHsd = new List<string>();

            foreach (var item in nhomItems)
            {
                var duocLieu = await _db.DuocLieus.FindAsync(item.DuocLieuId);
                if (duocLieu == null || !duocLieu.TrangThai)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = "Có dược liệu không tồn tại hoặc đã ngừng kinh doanh.";
                    await NapDuocLieuNhapAsync();
                    return View(model);
                }

                tongTien += item.ThanhTien;
                decimal tonTruocNhap = duocLieu.SoLuongTon;

                // Cộng tồn kho và cập nhật giá nhập
                duocLieu.SoLuongTon += item.SoLuong;
                if (item.DonGia > 0) duocLieu.GiaNhap = item.DonGia;

                // Bảo toàn cảnh báo lô cũ: nếu còn tồn kho cũ có HSD sớm hơn lô mới thì giữ HSD gần nhất (FIFO)
                if (item.HanSuDungMoi.HasValue)
                {
                    if (tonTruocNhap > 0 && duocLieu.HanSuDung.HasValue && duocLieu.HanSuDung.Value.Date < item.HanSuDungMoi.Value.Date)
                    {
                        canhBaoHsd.Add($"{duocLieu.TenDuocLieu} (giữ HSD lô cũ {duocLieu.HanSuDung:dd/MM/yyyy})");
                    }
                    else
                    {
                        duocLieu.HanSuDung = item.HanSuDungMoi;
                    }
                }

                phieu.ChiTiets.Add(new ChiTietPhieuKho
                {
                    DuocLieuId = duocLieu.Id,
                    SoLuong = item.SoLuong,
                    DonGia = item.DonGia,
                    ThanhTien = item.ThanhTien
                });
            }

            phieu.TongTien = tongTien;
            _db.PhieuKhos.Add(phieu);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            await SecurityHelper.GhiNhatKyAsync(_db, User, "NHAP_KHO",
                $"Lập phiếu nhập {phieu.MaPhieu} - Tổng tiền {tongTien:N0} đ");

            TempData["Success"] = $"Đã nhập kho thành công (Mã phiếu: {phieu.MaPhieu}).";
            if (canhBaoHsd.Count > 0)
            {
                TempData["Warning"] = "Lưu ý hạn sử dụng: Một số vị thuốc vẫn còn tồn lô cũ nên hệ thống giữ hạn gần nhất để ưu tiên xuất trước — "
                    + string.Join("; ", canhBaoHsd) + ".";
            }
            return RedirectToAction("Details", new { id = phieu.Id });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            TempData["Error"] = "Lỗi khi nhập kho: " + ex.Message;
            await NapDuocLieuNhapAsync();
            return View(model);
        }
    }

    // Form lập Phiếu Xuất kho (Xuất hủy hết hạn/hỏng hoặc xuất nội bộ)
    [HttpGet]
    public async Task<IActionResult> XuatKho()
    {
        await NapDuocLieuXuatAsync();
        return View(new TaoPhieuKhoViewModel { LoaiPhieu = "Xuat" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XuatKho(TaoPhieuKhoViewModel model)
    {
        var dongHopLe = (model.Items ?? new()).Where(i => i.DuocLieuId > 0 && i.SoLuong > 0).ToList();
        if (dongHopLe.Count == 0)
        {
            TempData["Error"] = "Vui lòng chọn ít nhất 1 dược liệu với số lượng lớn hơn 0 để xuất kho.";
            await NapDuocLieuXuatAsync();
            return View(model);
        }

        // Gộp các dòng chọn trùng cùng 1 dược liệu
        var nhomItems = dongHopLe
            .GroupBy(x => x.DuocLieuId)
            .Select(g => new { DuocLieuId = g.Key, SoLuong = g.Sum(x => x.SoLuong) })
            .ToList();

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            string maPhieu = SecurityHelper.TaoMaChungTu("PX");
            while (await _db.PhieuKhos.AnyAsync(p => p.MaPhieu == maPhieu))
                maPhieu = SecurityHelper.TaoMaChungTu("PX");

            var phieu = new PhieuKho
            {
                MaPhieu = maPhieu,
                LoaiPhieu = "Xuat",
                NguoiLapId = SecurityHelper.GetCurrentUserId(User),
                LyDo = string.IsNullOrWhiteSpace(model.LyDo) ? "Xuất hủy / Xuất nội bộ" : model.LyDo,
                NgayLap = DateTime.Now
            };

            decimal tongTien = 0;
            foreach (var item in nhomItems)
            {
                var duocLieu = await _db.DuocLieus.FindAsync(item.DuocLieuId);
                if (duocLieu == null || !duocLieu.TrangThai)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = "Có dược liệu không tồn tại hoặc đã ngừng kinh doanh.";
                    await NapDuocLieuXuatAsync();
                    return View(model);
                }

                if (duocLieu.SoLuongTon < item.SoLuong)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = $"Dược liệu '{duocLieu.TenDuocLieu}' không đủ tồn kho (cần xuất {item.SoLuong:N0}, còn {duocLieu.SoLuongTon:N0} {duocLieu.DonViTinh}).";
                    await NapDuocLieuXuatAsync();
                    return View(model);
                }

                // Trừ tồn kho
                duocLieu.SoLuongTon -= item.SoLuong;
                decimal thanhTien = item.SoLuong * duocLieu.GiaNhap;
                tongTien += thanhTien;

                phieu.ChiTiets.Add(new ChiTietPhieuKho
                {
                    DuocLieuId = duocLieu.Id,
                    SoLuong = item.SoLuong,
                    DonGia = duocLieu.GiaNhap,
                    ThanhTien = thanhTien
                });
            }

            phieu.TongTien = tongTien;
            _db.PhieuKhos.Add(phieu);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            await SecurityHelper.GhiNhatKyAsync(_db, User, "XUAT_KHO",
                $"Lập phiếu xuất {phieu.MaPhieu} - Lý do: {phieu.LyDo}");

            TempData["Success"] = $"Đã xuất kho thành công (Mã phiếu: {phieu.MaPhieu}).";
            return RedirectToAction("Details", new { id = phieu.Id });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            TempData["Error"] = "Lỗi khi xuất kho: " + ex.Message;
            await NapDuocLieuXuatAsync();
            return View(model);
        }
    }

    private async Task NapDuocLieuNhapAsync()
    {
        ViewBag.DuocLieus = await _db.DuocLieus
            .Where(d => d.TrangThai)
            .OrderBy(d => d.TenDuocLieu)
            .ToListAsync();
    }

    private async Task NapDuocLieuXuatAsync()
    {
        ViewBag.DuocLieus = await _db.DuocLieus
            .Where(d => d.TrangThai && d.SoLuongTon > 0)
            .OrderBy(d => d.TenDuocLieu)
            .ToListAsync();
    }
}
