using System.Security.Claims;
using DongYPharmacy.Web.Data;
using DongYPharmacy.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DongYPharmacy.Web.Helpers;

/// <summary>
/// Lớp tiện ích bảo mật:
/// 1. Băm và kiểm tra mật khẩu an toàn bằng thuật toán PBKDF2 (tích hợp sẵn của ASP.NET Core).
/// 2. Ghi nhật ký các thao tác quan trọng vào bảng nhat_ky_he_thong.
/// 3. Khởi tạo mật khẩu băm cho tài khoản mẫu khi chạy ứng dụng lần đầu.
/// </summary>
public static class SecurityHelper
{
    private static readonly PasswordHasher<NguoiDung> Hasher = new();

    /// <summary>Băm mật khẩu trước khi lưu vào CSDL.</summary>
    public static string HashPassword(NguoiDung user, string plainPassword)
    {
        return Hasher.HashPassword(user, plainPassword);
    }

    /// <summary>Kiểm tra mật khẩu người dùng nhập có khớp với mã băm trong CSDL không.</summary>
    public static bool VerifyPassword(NguoiDung user, string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(user.MatKhauHash) || user.MatKhauHash == "SEED_PENDING")
            return false;

        var result = Hasher.VerifyHashedPassword(user, user.MatKhauHash, plainPassword);
        return result != PasswordVerificationResult.Failed;
    }

    /// <summary>Lấy ID người dùng đang đăng nhập từ Cookie Claims.</summary>
    public static int GetCurrentUserId(ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out int id) ? id : 0;
    }

    /// <summary>Ghi một dòng nhật ký bảo mật vào bảng nhat_ky_he_thong.</summary>
    public static async Task GhiNhatKyAsync(AppDbContext db, ClaimsPrincipal currentUser, string hanhDong, string chiTiet)
    {
        int userId = GetCurrentUserId(currentUser);
        string username = currentUser.Identity?.Name ?? "anonymous";

        db.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            NguoiDungId = userId > 0 ? userId : null,
            TenDangNhap = username,
            HanhDong = hanhDong,
            ChiTiet = chiTiet,
            ThoiGian = DateTime.Now
        });

        await db.SaveChangesAsync();
    }

    /// <summary>Sinh mã chứng từ (HD, PN, PX, PXB) kèm hậu tố ngẫu nhiên tránh trùng khi thao tác trong cùng 1 giây.</summary>
    public static string TaoMaChungTu(string prefix)
    {
        return $"{prefix}-{DateTime.Now:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}";
    }

    /// <summary>Sinh mã tăng dần theo tiền tố (VD: DL001, KH001) dựa trên số lớn nhất hiện có để không bị trùng khi xóa bản ghi.</summary>
    public static string TaoMaTiepTheo(string prefix, IEnumerable<string> existingCodes)
    {
        int maxNumber = 0;
        foreach (var code in existingCodes)
        {
            if (code != null && code.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                string suffix = code[prefix.Length..];
                if (int.TryParse(suffix, out int num) && num > maxNumber)
                {
                    maxNumber = num;
                }
            }
        }
        return $"{prefix}{(maxNumber + 1):000}";
    }

    /// <summary>Tự động băm mật khẩu cho 2 tài khoản mẫu (admin / nhanvien) khi chạy ứng dụng lần đầu.</summary>
    public static async Task KhoiTaoTaiKhoanMauAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.EnsureCreatedAsync();

        var pendingUsers = await db.NguoiDungs
            .Where(u => u.MatKhauHash == "SEED_PENDING")
            .ToListAsync();

        foreach (var user in pendingUsers)
        {
            string defaultPass = user.TenDangNhap == "admin" ? "Admin@123" : "NhanVien@123";
            user.MatKhauHash = HashPassword(user, defaultPass);
        }

        if (pendingUsers.Count > 0)
        {
            await db.SaveChangesAsync();
        }
    }
}
