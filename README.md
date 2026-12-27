# Hệ Thống Quản Lý Nhà Thuốc Đông Y - Đồ Án Cơ Sở Ngành

- **Đề tài:** Xây dựng ứng dụng quản lý nhà thuốc Đông y
- **Giảng viên hướng dẫn:** Nguyễn Thừa Phát Tài
- **Công nghệ:** ASP.NET Core MVC (.NET 10), Entity Framework Core, MySQL 8.4, Bootstrap 5, Chart.js.

---

## 1. Kiến trúc mã nguồn (Chuẩn mô hình MVC)

Mã nguồn được tổ chức ngắn gọn, trực quan, giúp dễ đọc hiểu và trình bày trong báo cáo kết thúc môn:

- `Database/dongy_pharmacy_db.sql`: Script tạo **9 bảng MySQL** chuẩn hóa và dữ liệu mẫu đặc thù Đông y.
- `src/DongYPharmacy.Web/`:
  - `Program.cs`: Cấu hình kết nối MySQL và xác thực Cookie Authentication (~40 dòng).
  - `Data/AppDbContext.cs`: Khai báo 9 `DbSet` ánh xạ tới 9 bảng CSDL (~25 dòng).
  - `Helpers/SecurityHelper.cs`: Băm mật khẩu PBKDF2, kiểm tra mật khẩu và ghi nhật ký bảo mật (~75 dòng).
  - `Models/`: 5 file thực thể (`NguoiDung`, `DuocLieu`, `PhieuKho`, `KhachHang`, `HoaDon`) + 1 file `ViewModels.cs`.
  - `Controllers/`: 8 Controller tương ứng trực tiếp với các phân hệ chức năng:
    1. `AccountController`: Đăng nhập, Đăng xuất, Đổi mật khẩu.
    2. `HomeController`: Bảng điều khiển tổng quan & cảnh báo kho.
    3. `DuocLieuController`: Quản lý danh mục dược liệu Đông y (CRUD + tìm kiếm/lọc).
    4. `KhoController`: Nhập kho (cộng tồn) & Xuất kho (trừ tồn).
    5. `BanHangController`: Bán hàng / Bốc thuốc theo thang, thanh toán, in hóa đơn.
    6. `KhachHangController`: Theo dõi bệnh nhân (thể trạng, dị ứng, lịch tái khám, lịch sử đơn thuốc).
    7. `ThongKeController`: Thống kê doanh thu, lợi nhuận, biểu đồ Chart.js, top dược liệu bán chạy.
    8. `BaoMatController`: Quản lý tài khoản, phân quyền (`Admin`/`NhanVien`) và xem nhật ký hệ thống.
  - `Views/`: Giao diện Bootstrap 5 gọn nhẹ, đồng nhất màu xanh Đông y.

---

## 2. Thiết kế Cơ sở dữ liệu (9 bảng — dễ vẽ ERD cho báo cáo)

| STT | Tên bảng | Mô tả chức năng | Quan hệ chính |
|---|---|---|---|
| 1 | `nguoi_dung` | Tài khoản nhân viên & vai trò (`Admin`, `NhanVien`) | 1-N với `nhat_ky_he_thong`, `phieu_kho`, `hoa_don` |
| 2 | `nhat_ky_he_thong` | Ghi lại lịch sử đăng nhập và thao tác quan trọng | N-1 với `nguoi_dung` |
| 3 | `danh_muc` | Nhóm dược liệu Đông y (Bổ khí, Bổ huyết, Thanh nhiệt...) | 1-N với `duoc_lieu` |
| 4 | `duoc_lieu` | Thông tin vị thuốc (Tính vị, Quy kinh, Công dụng, Giá, Tồn kho, HSD) | N-1 với `danh_muc` |
| 5 | `phieu_kho` | Dùng chung cho Phiếu Nhập (`Nhap`) và Phiếu Xuất (`Xuat`) | 1-N với `chi_tiet_phieu_kho` |
| 6 | `chi_tiet_phieu_kho` | Danh sách dược liệu trong mỗi phiếu nhập/xuất | N-1 với `phieu_kho`, `duoc_lieu` |
| 7 | `khach_hang` | Hồ sơ bệnh nhân (Thể trạng Đông y, Dị ứng, Tiền sử, Ngày tái khám) | 1-N với `hoa_don` |
| 8 | `hoa_don` | Hóa đơn bán lẻ / bốc thuốc theo thang & thông tin thanh toán | 1-N với `chi_tiet_hoa_don` |
| 9 | `chi_tiet_hoa_don` | Danh sách vị thuốc/sản phẩm đã bán trong hóa đơn | N-1 với `hoa_don`, `duoc_lieu` |

---

## 3. Ánh xạ đầy đủ yêu cầu đề tài

1. **Nghiệp vụ hiệu thuốc Đông y:** Quản lý vị thuốc có *Tính vị, Quy kinh, Công dụng, Đơn vị tính (gam/hộp)*; hỗ trợ **bốc thuốc theo thang** (tự động nhân liều lượng × số thang, lưu chẩn đoán và hướng dẫn sắc thuốc).
2. **Nhập / Xuất dược liệu:** Lập phiếu nhập kho (cộng `so_luong_ton`, cập nhật giá nhập & hạn sử dụng), lập phiếu xuất hủy/nội bộ (kiểm tra & trừ `so_luong_ton`), tự động sinh phiếu xuất bán khi lập hóa đơn; dùng **Database Transaction** đảm bảo toàn vẹn dữ liệu.
3. **Bán hàng & Thanh toán:** Chọn hình thức bán (*Bốc theo thang* / *Bán lẻ*), tính giảm giá, thanh toán bằng **Tiền mặt** (tự tính tiền thừa) hoặc **Chuyển khoản**, in hóa đơn & đơn thuốc trực tiếp.
4. **Theo dõi Khách hàng / Bệnh nhân:** Lưu thể trạng Đông y, tiền sử dị ứng, lịch hẹn tái khám và theo dõi toàn bộ lịch sử đơn thuốc đã mua.
5. **Bảo mật thông tin:**
   - **Xác thực:** Cookie Authentication (`HttpOnly`, `SameSite=Lax`, hết hạn sau 8 giờ).
   - **Mã hóa mật khẩu:** PBKDF2 qua `PasswordHasher<NguoiDung>` (không lưu mật khẩu dạng văn bản thuần).
   - **Phân quyền (RBAC):** 2 vai trò `Admin` và `NhanVien` (kiểm soát bằng `[Authorize]` và `[Authorize(Roles = "Admin")]`).
   - **Chống tấn công Web:** `[ValidateAntiForgeryToken]` chống CSRF, Entity Framework Core (Parameterized Query) chống SQL Injection, Razor tự mã hóa HTML chống XSS.
   - **Nhật ký bảo mật:** Ghi nhận mọi thao tác đăng nhập, nhập/xuất kho, bán hàng, thay đổi phân quyền vào bảng `nhat_ky_he_thong`.
6. **Thống kê & Báo cáo:** Dashboard tổng quan (cảnh báo sắp hết hàng, cận date, lịch tái khám) + Trang Thống kê lọc theo khoảng ngày (Doanh thu, Giá vốn, Lợi nhuận ước tính, Chi phí nhập, Biểu đồ cột Chart.js, Cơ cấu thanh toán, Top 10 dược liệu bán chạy, In báo cáo).

---

## 4. Tài khoản đăng nhập mẫu

| Vai trò | Tên đăng nhập | Mật khẩu | Quyền hạn |
|---|---|---|---|
| Quản trị viên | `admin` | `Admin@123` | Toàn quyền + Quản lý tài khoản & Nhật ký bảo mật |
| Nhân viên | `nhanvien` | `NhanVien@123` | Dược liệu, Nhập/Xuất kho, Bán hàng, Khách hàng, Thống kê |

---

## 5. Hướng dẫn chạy

- **Cách nhanh nhất:** Nháy đúp file `Scripts\run-app.bat` → truy cập `http://localhost:5089`.
- **Nạp lại dữ liệu mẫu CSDL:** Nháy đúp file `Scripts\reset-db.bat`.
- **Chạy bằng dòng lệnh:**
  ```powershell
  dotnet run --project src\DongYPharmacy.Web\DongYPharmacy.Web.csproj --urls http://localhost:5089
  ```
# DoAnCoSoNganh
