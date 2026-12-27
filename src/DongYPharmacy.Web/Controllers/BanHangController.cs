using DongYPharmacy.Web.Data;
using DongYPharmacy.Web.Helpers;
using DongYPharmacy.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DongYPharmacy.Web.Controllers;

/// <summary>
/// Quản lý Bán hàng, Bốc thuốc Đông y theo thang và Thanh toán.
/// </summary>
[Authorize]
public class BanHangController : Controller
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public BanHangController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    // Danh sách hóa đơn đã lập
    public async Task<IActionResult> Index(string? q)
    {
        var query = _db.HoaDons
            .Include(h => h.KhachHang)
            .Include(h => h.NguoiLap)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            string tuKhoa = q.Trim().ToLower();
            query = query.Where(h =>
                h.MaHoaDon.ToLower().Contains(tuKhoa) ||
                (h.KhachHang != null && (h.KhachHang.HoTen.ToLower().Contains(tuKhoa) || h.KhachHang.SoDienThoai.Contains(tuKhoa))));
        }

        ViewBag.Search = q;
        var list = await query.OrderByDescending(h => h.NgayLap).ToListAsync();
        return View(list);
    }

    // Màn hình Lập hóa đơn bán hàng / Bốc thuốc
    [HttpGet]
    public async Task<IActionResult> Create(int? khachHangId)
    {
        await NapDuLieuBanHangAsync();
        return View(new TaoHoaDonViewModel
        {
            KhachHangId = khachHangId,
            LoaiBan = "BanTheoThang",
            SoThang = 5,
            CachSacThuoc = "Đổ 3 chén nước sắc nhỏ lửa còn 8 phân, uống ấm sau ăn 30 phút."
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TaoHoaDonViewModel model)
    {
        var dongHopLe = (model.Items ?? new()).Where(i => i.DuocLieuId > 0 && i.SoLuong > 0).ToList();
        if (dongHopLe.Count == 0)
        {
            TempData["Error"] = "Vui lòng chọn ít nhất 1 vị thuốc hoặc thành phẩm với số lượng lớn hơn 0.";
            await NapDuLieuBanHangAsync();
            return View(model);
        }

        if (model.NgayHenTaiKham.HasValue && model.NgayHenTaiKham.Value.Date < DateTime.Today)
        {
            TempData["Error"] = $"Ngày hẹn tái khám không được trước ngày hôm nay ({DateTime.Today:dd/MM/yyyy}).";
            await NapDuLieuBanHangAsync();
            return View(model);
        }

        bool laBocThang = model.LoaiBan == "BanTheoThang";
        int soThang = laBocThang ? Math.Max(1, model.SoThang) : 1;

        // Dùng Transaction để đảm bảo: Lưu hóa đơn + Trừ kho + Tạo phiếu xuất bán cùng thành công
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            int nguoiLapId = SecurityHelper.GetCurrentUserId(User);
            string maHoaDon = SecurityHelper.TaoMaChungTu("HD");
            while (await _db.HoaDons.AnyAsync(h => h.MaHoaDon == maHoaDon))
                maHoaDon = SecurityHelper.TaoMaChungTu("HD");

            string maPhieuXuat = SecurityHelper.TaoMaChungTu("PXB");
            while (await _db.PhieuKhos.AnyAsync(p => p.MaPhieu == maPhieuXuat))
                maPhieuXuat = SecurityHelper.TaoMaChungTu("PXB");

            var hoaDon = new HoaDon
            {
                MaHoaDon = maHoaDon,
                KhachHangId = model.KhachHangId,
                NguoiLapId = nguoiLapId,
                LoaiBan = laBocThang ? "BanTheoThang" : "BanLe",
                SoThang = soThang,
                ChanDoan = model.ChanDoan,
                CachSacThuoc = laBocThang ? model.CachSacThuoc : null,
                PhuongThucThanhToan = model.PhuongThucThanhToan == "ChuyenKhoan" ? "ChuyenKhoan" : "TienMat",
                MaGiaoDich = model.PhuongThucThanhToan == "ChuyenKhoan" ? model.MaGiaoDich : null,
                NgayLap = DateTime.Now
            };

            // Đồng thời tạo phiếu xuất kho tự động tương ứng với hóa đơn bán
            var phieuXuat = new PhieuKho
            {
                MaPhieu = maPhieuXuat,
                LoaiPhieu = "Xuat",
                NguoiLapId = nguoiLapId,
                LyDo = $"Xuất bán theo hóa đơn {maHoaDon}",
                NgayLap = DateTime.Now
            };

            decimal tongTienHang = 0;
            decimal tongGiaVon = 0;
            DateTime homNay = DateTime.Today;

            // Gộp các dòng chọn trùng cùng 1 vị thuốc
            var nhomItems = dongHopLe
                .GroupBy(x => x.DuocLieuId)
                .Select(g => new { DuocLieuId = g.Key, SoLuongDon = g.Sum(x => x.SoLuong) })
                .ToList();

            foreach (var item in nhomItems)
            {
                var duocLieu = await _db.DuocLieus.FindAsync(item.DuocLieuId);
                if (duocLieu == null || !duocLieu.TrangThai)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = "Có dược liệu không tồn tại hoặc đã ngừng kinh doanh, vui lòng chọn lại.";
                    await NapDuLieuBanHangAsync();
                    return View(model);
                }

                // Chặn bán dược liệu đã hết hạn sử dụng
                if (duocLieu.HanSuDung.HasValue && duocLieu.HanSuDung.Value.Date < homNay)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = $"Vị thuốc '{duocLieu.TenDuocLieu}' đã hết hạn sử dụng ({duocLieu.HanSuDung:dd/MM/yyyy}), không thể bán.";
                    await NapDuLieuBanHangAsync();
                    return View(model);
                }

                // Nếu bốc theo thang: Tổng số lượng = Liều 1 thang * Số thang
                decimal tongSoLuong = laBocThang ? item.SoLuongDon * soThang : item.SoLuongDon;

                if (duocLieu.SoLuongTon < tongSoLuong)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = $"Vị thuốc '{duocLieu.TenDuocLieu}' không đủ tồn kho (cần {tongSoLuong:N0}, còn {duocLieu.SoLuongTon:N0} {duocLieu.DonViTinh}).";
                    await NapDuLieuBanHangAsync();
                    return View(model);
                }

                // Trừ tồn kho
                duocLieu.SoLuongTon -= tongSoLuong;

                decimal thanhTien = tongSoLuong * duocLieu.GiaBan;
                decimal giaVon = tongSoLuong * duocLieu.GiaNhap;
                tongTienHang += thanhTien;
                tongGiaVon += giaVon;

                hoaDon.ChiTiets.Add(new ChiTietHoaDon
                {
                    DuocLieuId = duocLieu.Id,
                    SoLuong = tongSoLuong,
                    DonGia = duocLieu.GiaBan,
                    GiaVon = giaVon,
                    ThanhTien = thanhTien
                });

                phieuXuat.ChiTiets.Add(new ChiTietPhieuKho
                {
                    DuocLieuId = duocLieu.Id,
                    SoLuong = tongSoLuong,
                    DonGia = duocLieu.GiaNhap,
                    ThanhTien = giaVon
                });
            }

            if (hoaDon.ChiTiets.Count == 0)
            {
                await tx.RollbackAsync();
                TempData["Error"] = "Hóa đơn không có dòng dược liệu hợp lệ nào.";
                await NapDuLieuBanHangAsync();
                return View(model);
            }

            if (model.GiamGia < 0 || model.GiamGia > tongTienHang)
            {
                await tx.RollbackAsync();
                TempData["Error"] = $"Số tiền giảm giá không hợp lệ (chỉ được từ 0 đến {tongTienHang:N0} đ).";
                await NapDuLieuBanHangAsync();
                return View(model);
            }

            decimal giamGia = model.GiamGia;
            decimal thanhTienCuoi = tongTienHang - giamGia;

            hoaDon.TongTienHang = tongTienHang;
            hoaDon.GiamGia = giamGia;
            hoaDon.ThanhTien = thanhTienCuoi;
            hoaDon.TongGiaVon = tongGiaVon;
            phieuXuat.TongTien = tongGiaVon;

            // Xử lý thanh toán: Tiền mặt hoặc Chuyển khoản
            if (hoaDon.PhuongThucThanhToan == "TienMat")
            {
                // Nếu để trống ô Tiền khách đưa thì mặc định khách đưa đúng số tiền cần thanh toán
                decimal khachDua = model.TienKhachDua ?? thanhTienCuoi;
                if (khachDua < 0 || khachDua < thanhTienCuoi)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = $"Số tiền khách đưa ({khachDua:N0} đ) nhỏ hơn tổng tiền cần thanh toán ({thanhTienCuoi:N0} đ).";
                    await NapDuLieuBanHangAsync();
                    return View(model);
                }
                hoaDon.TienKhachDua = khachDua;
                hoaDon.TienThua = khachDua - thanhTienCuoi;
            }
            else
            {
                hoaDon.TienKhachDua = thanhTienCuoi;
                hoaDon.TienThua = 0;
            }

            // Cập nhật lịch hẹn tái khám cho bệnh nhân nếu có
            if (model.KhachHangId.HasValue && model.NgayHenTaiKham.HasValue)
            {
                var kh = await _db.KhachHangs.FindAsync(model.KhachHangId.Value);
                if (kh != null) kh.NgayHenTaiKham = model.NgayHenTaiKham;
            }

            _db.HoaDons.Add(hoaDon);
            _db.PhieuKhos.Add(phieuXuat);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            await SecurityHelper.GhiNhatKyAsync(_db, User, "BAN_HANG",
                $"Lập hóa đơn {hoaDon.MaHoaDon} ({hoaDon.ThanhTien:N0} đ - {hoaDon.PhuongThucThanhToan})");

            TempData["Success"] = $"Thanh toán thành công hóa đơn {hoaDon.MaHoaDon}!";
            return RedirectToAction("Details", new { id = hoaDon.Id });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            TempData["Error"] = "Lỗi khi lập hóa đơn: " + ex.Message;
            await NapDuLieuBanHangAsync();
            return View(model);
        }
    }

    // Xem chi tiết & In hóa đơn / Đơn thuốc
    public async Task<IActionResult> Details(int id)
    {
        var hoaDon = await _db.HoaDons
            .Include(h => h.KhachHang)
            .Include(h => h.NguoiLap)
            .Include(h => h.ChiTiets)
            .ThenInclude(c => c.DuocLieu)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hoaDon == null) return NotFound();

        ViewBag.TenNhaThuoc = _config["PharmacyInfo:TenNhaThuoc"];
        ViewBag.DiaChi = _config["PharmacyInfo:DiaChi"];
        ViewBag.SoDienThoai = _config["PharmacyInfo:SoDienThoai"];
        return View(hoaDon);
    }

    private async Task NapDuLieuBanHangAsync()
    {
        var homNay = DateTime.Today;
        ViewBag.DuocLieus = await _db.DuocLieus
            .Where(d => d.TrangThai && d.SoLuongTon > 0 && (!d.HanSuDung.HasValue || d.HanSuDung.Value >= homNay))
            .OrderBy(d => d.TenDuocLieu)
            .ToListAsync();

        ViewBag.KhachHangs = await _db.KhachHangs
            .OrderBy(k => k.HoTen)
            .ToListAsync();

        ViewBag.TaiKhoanNganHang = _config["PharmacyInfo:TaiKhoanNganHang"];
    }
}
