using System.Security.Claims;
using DongYPharmacy.Web.Data;
using DongYPharmacy.Web.Helpers;
using DongYPharmacy.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DongYPharmacy.Web.Controllers;

/// <summary>
/// Quản lý xác thực người dùng: Đăng nhập, Đăng xuất, Đổi mật khẩu.
/// </summary>
public class AccountController : Controller
{
    private readonly AppDbContext _db;

    public AccountController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new LoginViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var tenDangNhap = model.TenDangNhap.Trim().ToLower();
        var user = await _db.NguoiDungs.FirstOrDefaultAsync(u => u.TenDangNhap.ToLower() == tenDangNhap);

        // Kiểm tra tồn tại và mật khẩu băm (PBKDF2)
        if (user == null || !SecurityHelper.VerifyPassword(user, model.MatKhau))
        {
            ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không chính xác.");
            return View(model);
        }

        if (!user.TrangThai)
        {
            ModelState.AddModelError("", "Tài khoản này đã bị quản trị viên khóa.");
            return View(model);
        }

        // Tạo thông tin định danh (Claims) lưu trong Cookie
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.TenDangNhap),
            new Claim(ClaimTypes.GivenName, user.HoTen),
            new Claim(ClaimTypes.Role, user.VaiTro)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        // Ghi nhật ký đăng nhập
        _db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            NguoiDungId = user.Id,
            TenDangNhap = user.TenDangNhap,
            HanhDong = "DANG_NHAP",
            ChiTiet = $"Đăng nhập hệ thống (Vai trò: {user.VaiTro})",
            ThoiGian = DateTime.Now
        });
        await _db.SaveChangesAsync();

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await SecurityHelper.GhiNhatKyAsync(_db, User, "DANG_XUAT", "Đăng xuất khỏi hệ thống");
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }

    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        int userId = SecurityHelper.GetCurrentUserId(User);
        var user = await _db.NguoiDungs.FindAsync(userId);
        if (user == null)
            return RedirectToAction("Login");

        if (!SecurityHelper.VerifyPassword(user, model.MatKhauCu))
        {
            ModelState.AddModelError("MatKhauCu", "Mật khẩu hiện tại không đúng.");
            return View(model);
        }

        user.MatKhauHash = SecurityHelper.HashPassword(user, model.MatKhauMoi);
        await _db.SaveChangesAsync();
        await SecurityHelper.GhiNhatKyAsync(_db, User, "DOI_MAT_KHAU", "Người dùng tự đổi mật khẩu");

        TempData["Success"] = "Đổi mật khẩu thành công!";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
