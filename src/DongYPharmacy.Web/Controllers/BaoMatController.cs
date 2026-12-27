using System.Text.RegularExpressions;
using DongYPharmacy.Web.Data;
using DongYPharmacy.Web.Helpers;
using DongYPharmacy.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DongYPharmacy.Web.Controllers;

/// <summary>
/// Quản trị Bảo mật: Chỉ tài khoản vai trò "Admin" mới được phép truy cập.
/// Chức năng: Quản lý tài khoản nhân viên, phân quyền (Admin/NhanVien), khóa/mở tài khoản và xem Nhật ký hệ thống.
/// </summary>
[Authorize(Roles = "Admin")]
public class BaoMatController : Controller
{
    private readonly AppDbContext _db;

    public BaoMatController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? tab)
    {
        ViewBag.Tab = tab ?? "users";
        ViewBag.Users = await _db.NguoiDungs.OrderBy(u => u.Id).ToListAsync();
        ViewBag.Logs = await _db.NhatKyHeThongs.OrderByDescending(l => l.ThoiGian).Take(50).ToListAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoTaiKhoan(string tenDangNhap, string hoTen, string matKhau, string vaiTro, string? soDienThoai)
    {
        if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrWhiteSpace(hoTen) || string.IsNullOrWhiteSpace(matKhau) || matKhau.Length < 6)
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ thông tin (mật khẩu tối thiểu 6 ký tự).";
            return RedirectToAction("Index");
        }

        if (!string.IsNullOrWhiteSpace(soDienThoai) && !Regex.IsMatch(soDienThoai.Trim(), @"^0[0-9]{9,10}$"))
        {
            TempData["Error"] = "Số điện thoại không hợp lệ (phải gồm 10–11 chữ số, bắt đầu bằng số 0).";
            return RedirectToAction("Index");
        }

        string username = tenDangNhap.Trim();
        if (await _db.NguoiDungs.AnyAsync(u => u.TenDangNhap.ToLower() == username.ToLower()))
        {
            TempData["Error"] = $"Tên đăng nhập '{username}' đã tồn tại.";
            return RedirectToAction("Index");
        }

        var user = new NguoiDung
        {
            TenDangNhap = username,
            HoTen = hoTen.Trim(),
            SoDienThoai = soDienThoai?.Trim(),
            VaiTro = vaiTro == "Admin" ? "Admin" : "NhanVien",
            TrangThai = true,
            NgayTao = DateTime.Now
        };
        user.MatKhauHash = SecurityHelper.HashPassword(user, matKhau);

        _db.NguoiDungs.Add(user);
        await _db.SaveChangesAsync();

        await SecurityHelper.GhiNhatKyAsync(_db, User, "TAO_TAI_KHOAN",
            $"Tạo tài khoản '{user.TenDangNhap}' với vai trò {user.VaiTro}");

        TempData["Success"] = $"Đã tạo tài khoản '{user.TenDangNhap}' thành công.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiVaiTro(int id, string vaiTro)
    {
        string vaiTroMoi = vaiTro == "Admin" ? "Admin" : "NhanVien";

        if (id == SecurityHelper.GetCurrentUserId(User) && vaiTroMoi != "Admin")
        {
            TempData["Error"] = "Không thể tự hạ quyền quản trị của tài khoản đang đăng nhập.";
            return RedirectToAction("Index");
        }

        var user = await _db.NguoiDungs.FindAsync(id);
        if (user == null) return NotFound();

        if (user.VaiTro == "Admin" && vaiTroMoi != "Admin")
        {
            int soAdminHoatDong = await _db.NguoiDungs.CountAsync(u => u.VaiTro == "Admin" && u.TrangThai);
            if (soAdminHoatDong <= 1)
            {
                TempData["Error"] = "Hệ thống phải có ít nhất 1 tài khoản Quản trị viên (Admin) đang hoạt động.";
                return RedirectToAction("Index");
            }
        }

        user.VaiTro = vaiTroMoi;
        await _db.SaveChangesAsync();

        await SecurityHelper.GhiNhatKyAsync(_db, User, "DOI_PHAN_QUYEN",
            $"Đổi vai trò tài khoản '{user.TenDangNhap}' sang {user.VaiTro}");

        TempData["Success"] = $"Đã cập nhật quyền cho '{user.TenDangNhap}'.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KhoaMoTaiKhoan(int id)
    {
        if (id == SecurityHelper.GetCurrentUserId(User))
        {
            TempData["Error"] = "Không thể tự khóa tài khoản đang đăng nhập.";
            return RedirectToAction("Index");
        }

        var user = await _db.NguoiDungs.FindAsync(id);
        if (user == null) return NotFound();

        if (user.TrangThai && user.VaiTro == "Admin")
        {
            int soAdminHoatDong = await _db.NguoiDungs.CountAsync(u => u.VaiTro == "Admin" && u.TrangThai);
            if (soAdminHoatDong <= 1)
            {
                TempData["Error"] = "Không thể khóa tài khoản Quản trị viên (Admin) hoạt động cuối cùng.";
                return RedirectToAction("Index");
            }
        }

        user.TrangThai = !user.TrangThai;
        await _db.SaveChangesAsync();

        string trangThaiMoi = user.TrangThai ? "Mở khóa" : "Khóa";
        await SecurityHelper.GhiNhatKyAsync(_db, User, "TRANG_THAI_TAI_KHOAN",
            $"{trangThaiMoi} tài khoản '{user.TenDangNhap}'");

        TempData["Success"] = $"Đã {trangThaiMoi.ToLower()} tài khoản '{user.TenDangNhap}'.";
        return RedirectToAction("Index");
    }
}
