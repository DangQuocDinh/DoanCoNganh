-- HỆ THỐNG QUẢN LÝ NHÀ THUỐC ĐÔNG Y
-- Database: MySQL 8.x 


CREATE DATABASE IF NOT EXISTS dongy_pharmacy_db
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE dongy_pharmacy_db;

SET FOREIGN_KEY_CHECKS = 0;
DROP TABLE IF EXISTS chi_tiet_hoa_don;
DROP TABLE IF EXISTS hoa_don;
DROP TABLE IF EXISTS chi_tiet_phieu_kho;
DROP TABLE IF EXISTS phieu_kho;
DROP TABLE IF EXISTS duoc_lieu;
DROP TABLE IF EXISTS danh_muc;
DROP TABLE IF EXISTS khach_hang;
DROP TABLE IF EXISTS nhat_ky_he_thong;
DROP TABLE IF EXISTS nguoi_dung;
SET FOREIGN_KEY_CHECKS = 1;

-- 1. Bảng Người dùng & Phân quyền (Admin, NhanVien)
CREATE TABLE nguoi_dung (
    id INT AUTO_INCREMENT PRIMARY KEY,
    ten_dang_nhap VARCHAR(50) NOT NULL UNIQUE,
    mat_khau_hash VARCHAR(255) NOT NULL,
    ho_ten VARCHAR(100) NOT NULL,
    so_dien_thoai VARCHAR(20) NULL,
    vai_tro VARCHAR(20) NOT NULL DEFAULT 'NhanVien' COMMENT 'Admin, NhanVien',
    trang_thai TINYINT(1) NOT NULL DEFAULT 1 COMMENT '1: Hoat dong, 0: Da khoa',
    ngay_tao DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 2. Bảng Nhật ký bảo mật & Thao tác hệ thống
CREATE TABLE nhat_ky_he_thong (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nguoi_dung_id INT NULL,
    ten_dang_nhap VARCHAR(50) NOT NULL,
    hanh_dong VARCHAR(50) NOT NULL,
    chi_tiet VARCHAR(500) NULL,
    thoi_gian DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_nk_nguoi_dung FOREIGN KEY (nguoi_dung_id) REFERENCES nguoi_dung(id) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 3. Bảng Danh mục Dược liệu Đông y
CREATE TABLE danh_muc (
    id INT AUTO_INCREMENT PRIMARY KEY,
    ten_danh_muc VARCHAR(100) NOT NULL,
    mo_ta VARCHAR(255) NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 4. Bảng Dược liệu / Vị thuốc Đông y (lưu trực tiếp tồn kho & hạn sử dụng)
CREATE TABLE duoc_lieu (
    id INT AUTO_INCREMENT PRIMARY KEY,
    ma_duoc_lieu VARCHAR(20) NOT NULL UNIQUE,
    ten_duoc_lieu VARCHAR(150) NOT NULL,
    danh_muc_id INT NOT NULL,
    tinh_vi VARCHAR(100) NULL COMMENT 'VD: On - Ngot, Han - Dang...',
    quy_kinh VARCHAR(100) NULL COMMENT 'VD: Tam, Can, Ty, Phe, Than...',
    cong_dung VARCHAR(500) NULL,
    don_vi_tinh VARCHAR(20) NOT NULL DEFAULT 'gam',
    gia_nhap DECIMAL(18,2) NOT NULL DEFAULT 0,
    gia_ban DECIMAL(18,2) NOT NULL DEFAULT 0,
    so_luong_ton DECIMAL(18,2) NOT NULL DEFAULT 0,
    ton_toi_thieu DECIMAL(18,2) NOT NULL DEFAULT 500,
    han_su_dung DATE NULL,
    trang_thai TINYINT(1) NOT NULL DEFAULT 1,
    CONSTRAINT fk_dl_danh_muc FOREIGN KEY (danh_muc_id) REFERENCES danh_muc(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 5. Bảng Phiếu kho (dùng chung cho cả Phiếu Nhập và Phiếu Xuất)
CREATE TABLE phieu_kho (
    id INT AUTO_INCREMENT PRIMARY KEY,
    ma_phieu VARCHAR(30) NOT NULL UNIQUE,
    loai_phieu VARCHAR(10) NOT NULL COMMENT 'Nhap, Xuat',
    nguoi_lap_id INT NOT NULL,
    nha_cung_cap VARCHAR(150) NULL COMMENT 'Ghi ten NCC khi nhap kho',
    ly_do VARCHAR(255) NULL,
    tong_tien DECIMAL(18,2) NOT NULL DEFAULT 0,
    ngay_lap DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_pk_nguoi_lap FOREIGN KEY (nguoi_lap_id) REFERENCES nguoi_dung(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 6. Bảng Chi tiết Phiếu kho
CREATE TABLE chi_tiet_phieu_kho (
    id INT AUTO_INCREMENT PRIMARY KEY,
    phieu_kho_id INT NOT NULL,
    duoc_lieu_id INT NOT NULL,
    so_luong DECIMAL(18,2) NOT NULL,
    don_gia DECIMAL(18,2) NOT NULL,
    thanh_tien DECIMAL(18,2) NOT NULL,
    CONSTRAINT fk_ctpk_phieu FOREIGN KEY (phieu_kho_id) REFERENCES phieu_kho(id) ON DELETE CASCADE,
    CONSTRAINT fk_ctpk_duoc_lieu FOREIGN KEY (duoc_lieu_id) REFERENCES duoc_lieu(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 7. Bảng Khách hàng / Bệnh nhân Đông y
CREATE TABLE khach_hang (
    id INT AUTO_INCREMENT PRIMARY KEY,
    ma_khach_hang VARCHAR(20) NOT NULL UNIQUE,
    ho_ten VARCHAR(100) NOT NULL,
    so_dien_thoai VARCHAR(20) NOT NULL,
    nam_sinh INT NULL,
    gioi_tinh VARCHAR(10) NULL,
    dia_chi VARCHAR(255) NULL,
    the_trang VARCHAR(100) NULL COMMENT 'Khi hu, Huyet hu, Than am hu...',
    di_ung VARCHAR(255) NULL,
    tien_su_benh VARCHAR(500) NULL,
    ngay_hen_tai_kham DATE NULL,
    ngay_tao DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 8. Bảng Hóa đơn bán hàng & Bốc thuốc Đông y
CREATE TABLE hoa_don (
    id INT AUTO_INCREMENT PRIMARY KEY,
    ma_hoa_don VARCHAR(30) NOT NULL UNIQUE,
    khach_hang_id INT NULL,
    nguoi_lap_id INT NOT NULL,
    loai_ban VARCHAR(20) NOT NULL DEFAULT 'BanTheoThang' COMMENT 'BanTheoThang, BanLe',
    so_thang INT NOT NULL DEFAULT 1,
    chan_doan VARCHAR(255) NULL,
    cach_sac_thuoc VARCHAR(500) NULL,
    tong_tien_hang DECIMAL(18,2) NOT NULL DEFAULT 0,
    giam_gia DECIMAL(18,2) NOT NULL DEFAULT 0,
    thanh_tien DECIMAL(18,2) NOT NULL DEFAULT 0,
    tong_gia_von DECIMAL(18,2) NOT NULL DEFAULT 0,
    phuong_thuc_thanh_toan VARCHAR(20) NOT NULL DEFAULT 'TienMat' COMMENT 'TienMat, ChuyenKhoan',
    tien_khach_dua DECIMAL(18,2) NOT NULL DEFAULT 0,
    tien_thua DECIMAL(18,2) NOT NULL DEFAULT 0,
    ma_giao_dich VARCHAR(100) NULL,
    ngay_lap DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_hd_khach_hang FOREIGN KEY (khach_hang_id) REFERENCES khach_hang(id) ON DELETE SET NULL,
    CONSTRAINT fk_hd_nguoi_lap FOREIGN KEY (nguoi_lap_id) REFERENCES nguoi_dung(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 9. Bảng Chi tiết Hóa đơn
CREATE TABLE chi_tiet_hoa_don (
    id INT AUTO_INCREMENT PRIMARY KEY,
    hoa_don_id INT NOT NULL,
    duoc_lieu_id INT NOT NULL,
    so_luong DECIMAL(18,2) NOT NULL,
    don_gia DECIMAL(18,2) NOT NULL,
    gia_von DECIMAL(18,2) NOT NULL DEFAULT 0 COMMENT 'Tong gia von dong = so_luong * gia_nhap',
    thanh_tien DECIMAL(18,2) NOT NULL,
    CONSTRAINT fk_cthd_hoa_don FOREIGN KEY (hoa_don_id) REFERENCES hoa_don(id) ON DELETE CASCADE,
    CONSTRAINT fk_cthd_duoc_lieu FOREIGN KEY (duoc_lieu_id) REFERENCES duoc_lieu(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;


-- Dữ liệu cho nhà thuốc


-- Tài khoản mặc định
-- admin / Admin@123 | nhanvien / NhanVien@123)
INSERT INTO nguoi_dung (id, ten_dang_nhap, mat_khau_hash, ho_ten, so_dien_thoai, vai_tro, trang_thai) VALUES
(1, 'admin', 'SEED_PENDING', 'Đặng Quốc Định (Quản trị)', '0327159418', 'Admin', 1),
(2, 'nhanvien', 'SEED_PENDING', 'Đặng Quốc Định1 (Nhân viên)', '0988088762', 'NhanVien', 1);

-- 5 Danh mục dược liệu Đông y
INSERT INTO danh_muc (id, ten_danh_muc, mo_ta) VALUES
(1, 'Thuốc Bổ khí', 'Kiện tỳ ích khí, tăng sức đề kháng (Đảng sâm, Hoàng kỳ, Bạch truật...)'),
(2, 'Thuốc Bổ huyết & Bổ âm', 'Dưỡng huyết, tư âm bổ thận (Đương quy, Thục địa, Kỷ tử...)'),
(3, 'Thuốc Hoạt huyết & An thần', 'Hoạt huyết hóa ứ, dưỡng tâm an thần (Xuyên khung, Toan táo nhân...)'),
(4, 'Thuốc Thanh nhiệt', 'Thanh nhiệt giải độc, điều hòa các vị thuốc (Kim ngân hoa, Cam thảo...)'),
(5, 'Thành phẩm Đông y', 'Hoàn tán, trà thảo dược đóng hộp sẵn');

-- 12 Vị thuốc & Thành phẩm Đông y (có sẵn 2 vị sắp hết & 2 vị cận date để hiện cảnh báo)
INSERT INTO duoc_lieu (id, ma_duoc_lieu, ten_duoc_lieu, danh_muc_id, tinh_vi, quy_kinh, cong_dung, don_vi_tinh, gia_nhap, gia_ban, so_luong_ton, ton_toi_thieu, han_su_dung) VALUES
(1,  'DL001', 'Đảng sâm',         1, 'Bình - Ngọt',       'Tỳ, Phế',       'Bổ trung ích khí, kiện tỳ dưỡng huyết.',            'gam',   450,   800, 4200, 1000, DATE_ADD(CURDATE(), INTERVAL 300 DAY)),
(2,  'DL002', 'Hoàng kỳ',         1, 'Hơi ôn - Ngọt',     'Tỳ, Phế',       'Bổ khí cố biểu, tăng cường đề kháng.',              'gam',   500,   900, 3500, 1000, DATE_ADD(CURDATE(), INTERVAL 320 DAY)),
(3,  'DL003', 'Bạch truật',       1, 'Ôn - Ngọt, Đắng',   'Tỳ, Vị',        'Kiện tỳ ích khí, táo thấp lợi thủy.',               'gam',   420,   750, 2400,  800, DATE_ADD(CURDATE(), INTERVAL 250 DAY)),
(4,  'DL004', 'Cam thảo bắc',     4, 'Bình - Ngọt',       'Tâm, Tỳ, Phế',  'Thanh nhiệt giải độc, điều hòa các vị thuốc.',      'gam',   320,   600, 3500, 1000, DATE_ADD(CURDATE(), INTERVAL 360 DAY)),
(5,  'DL005', 'Phục linh',        1, 'Bình - Ngọt, Nhạt', 'Tâm, Tỳ, Thận', 'Kiện tỳ hòa trung, ninh tâm an thần.',              'gam',   400,   700, 2900,  800, DATE_ADD(CURDATE(), INTERVAL 310 DAY)),
(6,  'DL006', 'Đương quy',        2, 'Ôn - Ngọt, Cay',    'Tâm, Can, Tỳ',  'Bổ huyết, hoạt huyết, điều kinh chỉ thống.',        'gam',   550,   950, 3300, 1000, DATE_ADD(CURDATE(), INTERVAL 280 DAY)),
(7,  'DL007', 'Thục địa',         2, 'Hơi ôn - Ngọt',     'Can, Thận',     'Tư âm dưỡng huyết, bổ thận ích tinh tủy.',          'gam',   380,   680, 3800, 1000, DATE_ADD(CURDATE(), INTERVAL 350 DAY)),
(8,  'DL008', 'Xuyên khung',      3, 'Ôn - Cay',          'Can, Đởm',      'Hoạt huyết hành khí, giảm đau đầu.',                'gam',   440,   780, 2100,  800, DATE_ADD(CURDATE(), INTERVAL 270 DAY)),
(9,  'DL009', 'Kỷ tử',            2, 'Bình - Ngọt',       'Can, Thận',     'Tư bổ can thận, sáng mắt.',                         'gam',   480,   850, 1400,  800, DATE_ADD(CURDATE(), INTERVAL 20 DAY)),
(10, 'DL010', 'Kim ngân hoa',     4, 'Hàn - Ngọt',        'Phế, Vị, Tâm',  'Thanh nhiệt giải độc, mát gan, trị mụn nhọt.',      'gam',   650,  1200,  380,  500, DATE_ADD(CURDATE(), INTERVAL 15 DAY)),
(11, 'DL011', 'Toan táo nhân',    3, 'Bình - Ngọt, Chua', 'Tâm, Can',      'Dưỡng tâm an thần, hỗ trợ trị mất ngủ.',            'gam',   750,  1350,  320,  500, DATE_ADD(CURDATE(), INTERVAL 260 DAY)),
(12, 'TP001', 'Lục vị địa hoàng hoàn (Hộp)', 5, 'Bình - Ngọt', 'Can, Thận', 'Tư âm bổ thận, giảm đau lưng mỏi gối.',             'hộp', 85000, 135000, 25,   10, DATE_ADD(CURDATE(), INTERVAL 500 DAY));

-- 4 Khách hàng / Bệnh nhân mẫu
INSERT INTO khach_hang (id, ma_khach_hang, ho_ten, so_dien_thoai, nam_sinh, gioi_tinh, dia_chi, the_trang, di_ung, tien_su_benh, ngay_hen_tai_kham) VALUES
(1, 'KH001', 'Nguyễn Nhật Duy', '0908123456', 2006, 'Nam',  'Ngã Ba lộ mới, Hoà Lợi, Vĩnh Long',  'Khí huyết lưỡng hư', 'Không có',              'Hoa mắt chóng mặt, tay chân lạnh, ăn ngủ kém.', DATE_ADD(CURDATE(), INTERVAL 5 DAY)),
(2, 'KH002', 'Trần Gia Khải',        '0918654321', 2006, 'Nam', 'Mậu Thân, P2, Vĩnh Long',        'Thận âm hư',         'Dị ứng nhẹ phấn hoa',   'Đau mỏi thắt lưng, ù tai, tiểu đêm nhiều.',     DATE_ADD(CURDATE(), INTERVAL 3 DAY)),
(3, 'KH003', 'Phạm Minh Châu',       '0938777888', 2006, 'Nam',  'Vĩnh Long',  'Tâm tỳ hư',          'Không có',              'Mất ngủ kéo dài, hay hồi hộp do áp lực.',       DATE_ADD(CURDATE(), INTERVAL 10 DAY)),
(4, 'KH004', 'Lê Quốc Huyền Thanh',          '0945111222', 2006, 'Nam', 'Vĩnh Long',         'Tỳ vị hư hàn',       'Không có',              'Đầy bụng chậm tiêu, mệt mỏi sau ăn.',           NULL);

-- Phiếu nhập / xuất kho mẫu (bao gồm 5 phiếu xuất bán đối ứng với 5 hóa đơn mẫu)
INSERT INTO phieu_kho (id, ma_phieu, loai_phieu, nguoi_lap_id, nha_cung_cap, ly_do, tong_tien, ngay_lap) VALUES
(1, 'PN-2026-001',   'Nhap', 1, 'Công ty Dược liệu Sapa Xanh',   'Nhập dược liệu bổ khí, bổ huyết đợt đầu',      7818000, DATE_SUB(NOW(), INTERVAL 15 DAY)),
(2, 'PN-2026-002',   'Nhap', 2, 'Công ty Đông Dược Trường Sinh', 'Nhập thành phẩm Lục vị hoàn & Kim ngân hoa',   2775000, DATE_SUB(NOW(), INTERVAL 7 DAY)),
(3, 'PX-2026-001',   'Xuat', 2, NULL,                            'Xuất hủy 100g Kim ngân hoa bị ẩm mốc',           65000, DATE_SUB(NOW(), INTERVAL 4 DAY)),
(4, 'PXB-2026-0001', 'Xuat', 2, NULL,                            'Xuất bán theo hóa đơn HD-2026-0001',            160500, DATE_SUB(NOW(), INTERVAL 4 DAY)),
(5, 'PXB-2026-0002', 'Xuat', 1, NULL,                            'Xuất bán theo hóa đơn HD-2026-0002',            167720, DATE_SUB(NOW(), INTERVAL 3 DAY)),
(6, 'PXB-2026-0003', 'Xuat', 2, NULL,                            'Xuất bán theo hóa đơn HD-2026-0003',            170000, DATE_SUB(NOW(), INTERVAL 2 DAY)),
(7, 'PXB-2026-0004', 'Xuat', 2, NULL,                            'Xuất bán theo hóa đơn HD-2026-0004',             95750, DATE_SUB(NOW(), INTERVAL 1 DAY)),
(8, 'PXB-2026-0005', 'Xuat', 1, NULL,                            'Xuất bán theo hóa đơn HD-2026-0005',            179820, NOW());

INSERT INTO chi_tiet_phieu_kho (phieu_kho_id, duoc_lieu_id, so_luong, don_gia, thanh_tien) VALUES
(1, 1, 5000,   450, 2250000),
(1, 2, 4000,   500, 2000000),
(1, 6, 4000,   550, 2200000),
(1, 7, 3600,   380, 1368000),
(2, 10, 1000,  650,  650000),
(2, 12,   25, 85000, 2125000),
(3, 10,  100,  650,   65000),
-- Chi tiết xuất bán đối ứng HD-2026-0001
(4, 1,  60,  450,  27000),
(4, 3,  60,  420,  25200),
(4, 5,  60,  400,  24000),
(4, 6,  60,  550,  33000),
(4, 7,  75,  380,  28500),
(4, 4,  30,  320,   9600),
(4, 8,  30,  440,  13200),
-- Chi tiết xuất bán đối ứng HD-2026-0002
(5, 7, 140,  380,  53200),
(5, 5,  70,  400,  28000),
(5, 9,  84,  480,  40320),
(5, 6,  84,  550,  46200),
-- Chi tiết xuất bán đối ứng HD-2026-0003
(6, 12,  2, 85000, 170000),
-- Chi tiết xuất bán đối ứng HD-2026-0004
(7, 1,  75,  450,  33750),
(7, 3,  60,  420,  25200),
(7, 5,  60,  400,  24000),
(7, 4,  40,  320,  12800),
-- Chi tiết xuất bán đối ứng HD-2026-0005
(8, 11, 90,  750,  67500),
(8, 1,  72,  450,  32400),
(8, 6,  72,  550,  39600),
(8, 5,  72,  400,  28800),
(8, 4,  36,  320,  11520);

-- 5 Hóa đơn bán hàng mẫu (trong 5 ngày gần nhất để biểu đồ thống kê hiển thị đẹp ngay)
INSERT INTO hoa_don (id, ma_hoa_don, khach_hang_id, nguoi_lap_id, loai_ban, so_thang, chan_doan, cach_sac_thuoc, tong_tien_hang, giam_gia, thanh_tien, tong_gia_von, phuong_thuc_thanh_toan, tien_khach_dua, tien_thua, ma_giao_dich, ngay_lap) VALUES
(1, 'HD-2026-0001', 1, 2, 'BanTheoThang', 5, 'Khí huyết lưỡng hư, hay chóng mặt', 'Đổ 4 chén nước sắc còn 1 chén, uống ấm sau ăn.', 284400,     0, 284400, 160500, 'TienMat',     300000, 15600, NULL,           DATE_SUB(NOW(), INTERVAL 4 DAY)),
(2, 'HD-2026-0002', 2, 1, 'BanTheoThang', 7, 'Thận âm hư, đau lưng mỏi gối',      'Ngâm thuốc 20 phút, sắc 3 chén còn 1 chén.',     295400, 10000, 285400, 167720, 'ChuyenKhoan', 285400,     0, 'VCB-991827',   DATE_SUB(NOW(), INTERVAL 3 DAY)),
(3, 'HD-2026-0003', 3, 2, 'BanLe',        1, 'Bồi bổ thận âm',                     NULL,                                             270000,     0, 270000, 170000, 'ChuyenKhoan', 270000,     0, 'VCB-992014',   DATE_SUB(NOW(), INTERVAL 2 DAY)),
(4, 'HD-2026-0004', 4, 2, 'BanTheoThang', 5, 'Tỳ vị khí hư, đầy bụng chậm tiêu',  'Sắc nhỏ lửa 3 chén còn 8 phân, uống ấm.',        171000,     0, 171000,  95750, 'TienMat',     200000, 29000, NULL,           DATE_SUB(NOW(), INTERVAL 1 DAY)),
(5, 'HD-2026-0005', 3, 1, 'BanTheoThang', 6, 'Mất ngủ kéo dài, tâm tỳ hư',        'Sắc 2 nước, uống sáng và tối trước ngủ 1 giờ.',  319500,     0, 319500, 179820, 'TienMat',     350000, 30500, NULL,           NOW());

INSERT INTO chi_tiet_hoa_don (hoa_don_id, duoc_lieu_id, so_luong, don_gia, gia_von, thanh_tien) VALUES
-- HD 1 (5 thang Bát trân rút gọn)
(1, 1,  60,  800,  27000,  48000),
(1, 3,  60,  750,  25200,  45000),
(1, 5,  60,  700,  24000,  42000),
(1, 6,  60,  950,  33000,  57000),
(1, 7,  75,  680,  28500,  51000),
(1, 4,  30,  600,   9600,  18000),
(1, 8,  30,  780,  13200,  23400),
-- HD 2 (7 thang Bổ thận)
(2, 7, 140,  680,  53200,  95200),
(2, 5,  70,  700,  28000,  49000),
(2, 9,  84,  850,  40320,  71400),
(2, 6,  84,  950,  46200,  79800),
-- HD 3 (Bán lẻ 2 hộp Lục vị hoàn)
(3, 12,  2, 135000, 170000, 270000),
-- HD 4 (5 thang Kiện tỳ)
(4, 1,  75,  800,  33750,  60000),
(4, 3,  60,  750,  25200,  45000),
(4, 5,  60,  700,  24000,  42000),
(4, 4,  40,  600,  12800,  24000),
-- HD 5 (6 thang An thần)
(5, 11, 90, 1350,  67500, 121500),
(5, 1,  72,  800,  32400,  57600),
(5, 6,  72,  950,  39600,  68400),
(5, 5,  72,  700,  28800,  50400),
(5, 4,  36,  600,  11520,  21600);

-- Nhật ký hoạt động mẫu
INSERT INTO nhat_ky_he_thong (nguoi_dung_id, ten_dang_nhap, hanh_dong, chi_tiet, thoi_gian) VALUES
(1, 'admin',    'KHOI_TAO', 'Khởi tạo cơ sở dữ liệu Nhà thuốc Đông Y 84', DATE_SUB(NOW(), INTERVAL 15 DAY)),
(1, 'admin',    'NHAP_KHO', 'Lập phiếu nhập PN-2026-001 (7,818,000 đ)',         DATE_SUB(NOW(), INTERVAL 15 DAY)),
(2, 'nhanvien', 'XUAT_KHO', 'Lập phiếu xuất PX-2026-001 (Xuất hủy Kim ngân hoa)', DATE_SUB(NOW(), INTERVAL 4 DAY)),
(1, 'admin',    'BAN_HANG', 'Lập hóa đơn HD-2026-0005 - 6 thang An thần (319,500 đ)', NOW());
