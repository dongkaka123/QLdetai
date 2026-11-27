-- =============================================================================
-- File 03: Dữ liệu mẫu Học viện Kỹ thuật Quân sự (Năm học 2024-2025 & 2025-2026)
-- Bao phủ vừa đủ toàn bộ 45 bảng, 10 vai trò, quy tắc R1–R10, các trạng thái vòng đời và 16 mẫu biểu/báo cáo
-- Mật khẩu mặc định cho các tài khoản mẫu: 123456
-- =============================================================================

USE QL_DeTai_NCKH;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- 1. CÂY ĐƠN VỊ (Khoa, Viện, Bộ môn, Tiểu đoàn, Đại đội, Lớp)
INSERT INTO DonVi (MaDonVi, TenDonVi, LoaiDonVi, MaDonViCha) VALUES
('HVKTQS', N'Học viện Kỹ thuật Quân sự',         N'Học viện',   NULL),
('PKHQS',  N'Phòng Khoa học quân sự',            N'Phòng',      'HVKTQS'),
('PDT',    N'Phòng Đào tạo',                     N'Phòng',      'HVKTQS'),
-- Các Khoa, Viện chuyên môn
('V4',     N'Viện Công nghệ thông tin và TT',    N'Viện',       'HVKTQS'),
('K1',     N'Khoa Hóa – Lý kỹ thuật',            N'Khoa',       'HVKTQS'),
('K2',     N'Khoa Cơ khí',                       N'Khoa',       'HVKTQS'),
('K11',    N'Khoa Vũ khí',                       N'Khoa',       'HVKTQS'),
-- Các Bộ môn thuộc Viện CNTT & TT (V4) và Khoa Vũ khí (K11), Hóa Lý (K1), Cơ khí (K2)
('BM_HTTT',N'Bộ môn Hệ thống thông tin',         N'Bộ môn',     'V4'),
('BM_KHMT',N'Bộ môn Khoa học máy tính',          N'Bộ môn',     'V4'),
('BM_CNPM',N'Bộ môn Công nghệ phần mềm',         N'Bộ môn',     'V4'),
('BM_VK',  N'Bộ môn Vũ khí bộ binh',             N'Bộ môn',     'K11'),
('BM_DAN', N'Bộ môn Đạn và Ngòi đạn',            N'Bộ môn',     'K11'),
('BM_HL',  N'Bộ môn Hóa học ứng dụng',           N'Bộ môn',     'K1'),
('BM_CK',  N'Bộ môn Chế tạo máy',                N'Bộ môn',     'K2'),
-- Các Tiểu đoàn & Hệ quản lý học viên
('TD1',    N'Tiểu đoàn 1',                       N'Tiểu đoàn',  'HVKTQS'),
('TD2',    N'Tiểu đoàn 2',                       N'Tiểu đoàn',  'HVKTQS'),
('HE4',    N'Hệ 4 (Học viên Quốc tế)',           N'Hệ',         'HVKTQS'),
-- Đại đội
('C155',   N'Đại đội 155',                       N'Đại đội',    'TD1'),
('C156',   N'Đại đội 156',                       N'Đại đội',    'TD1'),
('C257',   N'Đại đội 257',                       N'Đại đội',    'TD2'),
('C401',   N'Đại đội Lưu học sinh 401',          N'Đại đội',    'HE4'),
-- Các Lớp học viên
('CNTT59A',N'Lớp CNTT59A',                       N'Lớp',        'C155'),
('CNTT59B',N'Lớp CNTT59B',                       N'Lớp',        'C155'),
('CNTT59C',N'Lớp CNTT59C',                       N'Lớp',        'C156'),
('VK59A',  N'Lớp Vũ khí 59A',                    N'Lớp',        'C257'),
('CK59A',  N'Lớp Cơ khí 59A',                    N'Lớp',        'C257'),
('HL59A',  N'Lớp Hóa lý 59A',                    N'Lớp',        'C156'),
('QT59A',  N'Lớp CNTT Quốc tế 59A',              N'Lớp',        'C401');

-- 2. THAM SỐ NĂM HỌC
INSERT INTO NamHoc (
    MaNamHoc, NguongCTThuong, NguongCTQT, NguongTVThuong, NguongTVQT,
    SoDeTaiToiDaHV, SoChuTriToiDaHV, SoHVToiDa, SoCBHDToiDa, SoHDChinhToiDa,
    NguongTienDo1, NguongTienDo2, TyLeBangKhen, TyLeGiayKhen, VanBanCanCu
) VALUES
('2024-2025', 7.00, 6.50, 6.50, 6.00, 2, 1, 5, 2, 3, 30, 70, 10, 15, N'Quy định 3217/QyĐ-HV ngày 21/06/2024'),
('2025-2026', 7.00, 6.50, 6.50, 6.00, 2, 1, 5, 2, 3, 30, 70, 10, 15, N'Quy định 3217/QyĐ-HV & Hướng dẫn năm học 2025-2026');

-- 3. 6 TIÊU CHÍ ĐÁNH GIÁ NGHIỆM THU (thang 100: 10 / 20 / 15 / 40 / 5 / 10)
INSERT INTO TieuChiDanhGia (MaTieuChi, TenTieuChi, DiemToiDa) VALUES
(1, N'Tính cấp thiết, ý nghĩa khoa học và thực tiễn',              10.0),
(2, N'Mục tiêu, nội dung và phương pháp nghiên cứu',                20.0),
(3, N'Khối lượng thực hiện so với thuyết minh đăng ký',             15.0),
(4, N'Kết quả nghiên cứu, sản phẩm khoa học và giá trị ứng dụng',   40.0),
(5, N'Hình thức trình bày báo cáo tổng kết và tài liệu kèm theo',   5.0),
(6, N'Kỹ năng trình bày báo cáo và trả lời câu hỏi trước tiểu ban', 10.0);

-- 4. GIẢI THƯỞNG & MỨC GIẢI
INSERT INTO GiaiThuong (MaGiai, TenGiai, CoQuanXet) VALUES
('BGD',  N'Giải thưởng KH&CN dành cho sinh viên các cơ sở GDĐH', N'Bộ Giáo dục và Đào tạo'),
('TTST', N'Giải thưởng Tuổi trẻ sáng tạo trong Quân đội',        N'Hội đồng Giải thưởng TTST Bộ Quốc phòng');

INSERT INTO MucGiai (MaGiai, MucGiai, DiemCong) VALUES
('BGD',  N'Nhất',         4.0),
('BGD',  N'Nhì',          3.0),
('BGD',  N'Ba',           2.0),
('BGD',  N'Khuyến khích', 1.0),
('TTST', N'Nhất',         3.0),
('TTST', N'Nhì',          2.0),
('TTST', N'Ba',           1.0),
('TTST', N'Khuyến khích', 0.5);

-- 5. MỨC THƯỞNG NĂM HỌC
INSERT INTO MucThuong (MaNamHoc, LoaiDoiTuong, HinhThuc, MucTien) VALUES
('2024-2025', N'Đề tài',  N'Bằng khen', 1500000),
('2024-2025', N'Đề tài',  N'Giấy khen', 1000000),
('2024-2025', N'Cán bộ',  N'Bằng khen', 1200000),
('2024-2025', N'Cán bộ',  N'Giấy khen',  800000),
('2024-2025', N'Tập thể', N'Bằng khen', 2000000),
('2024-2025', N'Tập thể', N'Giấy khen', 1500000),
('2025-2026', N'Đề tài',  N'Bằng khen', 1500000),
('2025-2026', N'Đề tài',  N'Giấy khen', 1000000),
('2025-2026', N'Cán bộ',  N'Bằng khen', 1200000),
('2025-2026', N'Cán bộ',  N'Giấy khen',  800000),
('2025-2026', N'Tập thể', N'Bằng khen', 2000000),
('2025-2026', N'Tập thể', N'Giấy khen', 1500000);

-- 6. DANH MỤC CÁN BỘ (có đủ cán bộ đang HD 2/3, cán bộ chạm trần 3/3 và cán bộ chưa liên kết CB0425)
INSERT INTO CanBo (MaCanBo, HoTen, CapBac, HocHam, HocVi, MaDonVi) VALUES
('CB0412', N'Nguyễn Văn Minh',  N'Trung tá',   NULL,   N'Tiến sĩ', 'BM_HTTT'), -- HD chính 2/3 đề tài năm 2025-2026
('CB0418', N'Trần Quốc Tuấn',   N'Thượng tá',  N'PGS', N'Tiến sĩ', 'BM_KHMT'), -- HD chính 1/3 đề tài
('CB0425', N'Lê Thu Hà',        N'Thiếu tá',   NULL,   N'Thạc sĩ', 'BM_CNPM'), -- Chưa có liên kết -> nút Xóa mở!
('CB0430', N'Phạm Đức Anh',     N'Đại úy',     NULL,   N'Tiến sĩ', 'BM_HTTT'), -- Thư ký tiểu ban
('CB0501', N'Hoàng Trọng Nghĩa',N'Đại tá',     N'PGS', N'Tiến sĩ', 'BM_VK'),
('CB0502', N'Vũ Đình Khôi',     N'Trung tá',   NULL,   N'Tiến sĩ', 'BM_DAN'),
('CB0503', N'Đặng Quang Huy',   N'Thiếu tá',   NULL,   N'Tiến sĩ', 'BM_VK'),
('CB0504', N'Bùi Thanh Tùng',   N'Thượng tá',  NULL,   N'Tiến sĩ', 'BM_HL'),
('CB0505', N'Ngô Mạnh Cường',   N'Trung tá',   NULL,   N'Tiến sĩ', 'BM_CK'),   -- Chạm trần HD chính 3/3 đề tài năm 2025-2026!
('CB0601', N'Đỗ Văn Thắng',     N'Thiếu tá',   NULL,   N'Thạc sĩ', 'V4'),      -- Trợ lý Viện CNTT (TK)
('CB0602', N'Lý Hải Nam',       N'Đại úy',     NULL,   N'Kỹ sư',   'TD1'),     -- Trợ lý Tiểu đoàn 1 (TĐ)
('CB0701', N'Trịnh Xuân Bách',  N'Trung tá',   NULL,   N'Tiến sĩ', 'PKHQS'),   -- Trợ lý Ban QLKHQS (QL)
('CB0801', N'Phan Văn Hùng',    N'Thiếu tướng',N'GS',  N'Tiến sĩ', 'HVKTQS'),  -- Thủ trưởng Học viện (LĐ)
('CB0802', N'Lương Minh Đức',   N'Đại tá',     NULL,   N'Tiến sĩ', 'PDT');     -- Phòng Đào tạo (ĐT)

-- 7. DANH MỤC HỌC VIÊN (đủ Học viên/Sinh viên, Thường/Quốc tế, dưới ngưỡng TBC, nợ môn, vi phạm kỷ luật)
INSERT INTO HocVien (MaHocVien, HoTen, NgaySinh, LoaiDaoTao, HeDaoTao, MaDonVi) VALUES
('20210012', N'Nguyễn Hoàng Nam',   '2003-04-15', N'Học viên',  N'Thường',  'CNTT59C'),
('20210045', N'Trần Minh Quân',     '2003-08-22', N'Học viên',  N'Thường',  'CNTT59C'),
('20210089', N'Lê Văn Dũng',        '2003-11-05', N'Học viên',  N'Thường',  'CNTT59B'), -- Điểm TBC 6.20 < 6.50 (chặn bởi R1b)
('20210102', N'Phạm Thị Mai',       '2003-02-18', N'Sinh viên', N'Thường',  'CNTT59A'),
('20210115', N'Vũ Quốc Bảo',        '2003-06-30', N'Học viên',  N'Thường',  'CNTT59A'),
('20210128', N'Đặng Minh Hiếu',     '2003-05-14', N'Học viên',  N'Thường',  'CNTT59B'),
('20210136', N'Bùi Thu Trang',      '2003-10-08', N'Sinh viên', N'Thường',  'CNTT59C'),
('20210201', N'Đinh Công Trứ',      '2003-01-12', N'Học viên',  N'Thường',  'VK59A'),
('20210205', N'Hoàng Xuân Vinh',    '2003-09-09', N'Học viên',  N'Thường',  'VK59A'),
('20210301', N'Trương Gia Huy',     '2003-07-19', N'Học viên',  N'Thường',  'CK59A'),
('20210306', N'Ngô Quang Hải',      '2003-03-25', N'Học viên',  N'Thường',  'CK59A'),
('20210308', N'Mai Tuấn Kiệt',      '2003-12-01', N'Học viên',  N'Thường',  'HL59A'),   -- Có vi phạm kỷ luật (chặn khen thưởng bởi R9)
('20210309', N'Phan Quốc Khánh',    '2003-09-17', N'Học viên',  N'Thường',  'CK59A'),   -- Điểm TBC 7.40 nhưng Nợ môn = 1 (chặn bởi R1a!)
('20210312', N'Đỗ Thanh Bình',      '2003-11-28', N'Học viên',  N'Thường',  'HL59A'),
('20210401', N'Somsak Chanthavong', '2002-05-20', N'Học viên',  N'Quốc tế', 'QT59A');   -- Hệ Quốc tế điểm 6.20 >= 6.00 (Đạt TV!)

-- 8. 10 VAI TRÒ & 12 TÀI KHOẢN MẪU (Mật khẩu băm SHA-256 của 'MTA_2026:123456')
INSERT INTO VaiTro (MaVaiTro, TenVaiTro) VALUES
('HV',   N'Học viên chủ trì'),
('CB',   N'Cán bộ hướng dẫn'),
('TK',   N'Trợ lý Khoa, Viện, Trung tâm'),
('TD',   N'Trợ lý đơn vị quản lý học viên'),
('TB',   N'Thư ký tiểu ban nghiệm thu'),
('QL',   N'Trợ lý Ban Quản lý KHQS'),
('LD',   N'Thủ trưởng Học viện / Chỉ huy Phòng KHQS'),
('DT',   N'Trợ lý Phòng Đào tạo'),
('QTND', N'Quản trị người dùng'),
('QTDL', N'Quản trị dữ liệu');

DECLARE @PwdHash NVARCHAR(255) = CONVERT(NVARCHAR(255), HASHBYTES('SHA2_256', 'MTA_2026:123456'), 2);

INSERT INTO TaiKhoan (MaTaiKhoan, TenDangNhap, MatKhauBam, MaCanBo, MaHocVien, TrangThai) VALUES
('TK_HV01', 'hv.nam',     @PwdHash, NULL,     '20210012', N'Hoạt động'),
('TK_HV02', 'hv.tru',     @PwdHash, NULL,     '20210201', N'Hoạt động'),
('TK_CB01', 'cb.minh',    @PwdHash, 'CB0412', NULL,       N'Hoạt động'),
('TK_CB02', 'cb.tuan',    @PwdHash, 'CB0418', NULL,       N'Hoạt động'),
('TK_TKV4', 'tk.v4',      @PwdHash, 'CB0601', NULL,       N'Hoạt động'),
('TK_TD01', 'td.td1',     @PwdHash, 'CB0602', NULL,       N'Hoạt động'),
('TK_TB05', 'tb.tb05',    @PwdHash, 'CB0430', NULL,       N'Hoạt động'),
('TK_QL01', 'ql.khqs',    @PwdHash, 'CB0701', NULL,       N'Hoạt động'),
('TK_LD01', 'ld.hv',      @PwdHash, 'CB0801', NULL,       N'Hoạt động'),
('TK_DT01', 'dt.daotao',  @PwdHash, 'CB0802', NULL,       N'Hoạt động'),
('TK_QTND', 'admin.user', @PwdHash, 'CB0701', NULL,       N'Hoạt động'),
('TK_QTDL', 'admin.data', @PwdHash, 'CB0412', NULL,       N'Hoạt động');

INSERT INTO TaiKhoanVaiTro (MaTaiKhoan, MaVaiTro, MaDonVi, NgayCap) VALUES
('TK_HV01', 'HV',   'CNTT59C', '2025-08-15'),
('TK_HV02', 'HV',   'VK59A',   '2025-08-15'),
('TK_CB01', 'CB',   'V4',      '2025-08-15'),
('TK_CB02', 'CB',   'V4',      '2025-08-15'),
('TK_TKV4', 'TK',   'V4',      '2025-08-15'),
('TK_TD01', 'TD',   'TD1',     '2025-08-15'),
('TK_TB05', 'TB',   'V4',      '2025-08-15'),
('TK_QL01', 'QL',   'HVKTQS',  '2025-08-15'),
('TK_LD01', 'LD',   'HVKTQS',  '2025-08-15'),
('TK_DT01', 'DT',   'HVKTQS',  '2025-08-15'),
('TK_QTND', 'QTND', 'HVKTQS',  '2025-08-15'),
('TK_QTDL', 'QTDL', 'HVKTQS',  '2025-08-15');

-- 9. HỒ SƠ HỌC TẬP & QUÂN SỐ ĐƠN VỊ (đầy đủ cả TD1, TD2, HE4, V4, K1, K2, K11 và cả 2 năm học)
INSERT INTO HoSoHocTap (MaNamHoc, MaHocVien, DiemTBC, NoMon, LuuBan, ViPhamKyLuat, HoanThanhNhiemVu, NgayCapNhat) VALUES
('2024-2025', '20210012', 7.55, 0, 0, 0, 1, '2024-08-20'),
('2024-2025', '20210045', 6.85, 0, 0, 0, 1, '2024-08-20'),
('2025-2026', '20210012', 7.60, 0, 0, 0, 1, '2025-08-20'),
('2025-2026', '20210045', 6.90, 0, 0, 0, 1, '2025-08-20'),
('2025-2026', '20210089', 6.20, 0, 0, 0, 1, '2025-08-20'), -- Dưới ngưỡng 6.5 hệ Thường (R1b)
('2025-2026', '20210102', 8.15, 0, 0, 0, 1, '2025-08-20'),
('2025-2026', '20210115', 7.35, 0, 0, 0, 1, '2025-08-20'),
('2025-2026', '20210128', 7.45, 0, 0, 0, 1, '2025-08-20'),
('2025-2026', '20210136', 7.75, 0, 0, 0, 1, '2025-08-20'),
('2025-2026', '20210201', 8.40, 0, 0, 0, 1, '2025-08-20'),
('2025-2026', '20210205', 7.20, 0, 0, 0, 1, '2025-08-20'),
('2025-2026', '20210301', 7.90, 0, 0, 0, 1, '2025-08-20'),
('2025-2026', '20210306', 7.25, 0, 0, 0, 1, '2025-08-20'),
('2025-2026', '20210308', 7.80, 0, 0, 1, 1, '2025-08-20'), -- Có vi phạm kỷ luật (R9)
('2025-2026', '20210309', 7.40, 1, 0, 0, 1, '2025-08-20'), -- Điểm TBC đạt 7.40 nhưng Nợ môn = 1 (R1a)
('2025-2026', '20210312', 7.15, 0, 0, 0, 1, '2025-08-20'),
('2025-2026', '20210401', 6.20, 0, 0, 0, 1, '2025-08-20'); -- Hệ Quốc tế (>= 6.0 -> Đạt TV!)

INSERT INTO QuanSoDonVi (MaNamHoc, MaDonVi, QuanSo) VALUES
('2024-2025', 'TD1', 132), ('2024-2025', 'TD2', 68), ('2024-2025', 'HE4', 42),
('2025-2026', 'CNTT59A', 35), ('2025-2026', 'CNTT59B', 34), ('2025-2026', 'CNTT59C', 36),
('2025-2026', 'VK59A',   32), ('2025-2026', 'CK59A',   38), ('2025-2026', 'HL59A',   30), ('2025-2026', 'QT59A', 45),
('2025-2026', 'C155',    69), ('2025-2026', 'C156',    66), ('2025-2026', 'C257',    70), ('2025-2026', 'C401',  45),
('2025-2026', 'TD1',    135), ('2025-2026', 'TD2',     70), ('2025-2026', 'HE4',     45),
('2025-2026', 'V4',      45), ('2025-2026', 'K1',      28), ('2025-2026', 'K2',      36), ('2025-2026', 'K11',   32);

-- 10. CÁC MỐC CHỐT NĂM HỌC 2025-2026 (Mặc định đang Mở để thao tác nghiệp vụ)
INSERT INTO MocChot (MaNamHoc, LoaiMoc, ThoiDiemChot, MaTaiKhoan, TrangThai) VALUES
('2024-2025', 'CHOT_DANH_MUC',    '2024-09-25T17:00:00', 'TK_QL01', N'Đã khóa'),
('2024-2025', 'CHOT_KHEN_THUONG', '2025-05-20T17:00:00', 'TK_QL01', N'Đã khóa'),
('2025-2026', 'CHOT_DANH_MUC',    NULL, NULL, N'Mở'),
('2025-2026', 'CHOT_TIEN_DO_1',   NULL, NULL, N'Mở'),
('2025-2026', 'CHOT_TIEN_DO_2',   NULL, NULL, N'Mở'),
('2025-2026', 'CHOT_NGHIEM_THU',  NULL, NULL, N'Mở'),
('2025-2026', 'CHOT_KHEN_THUONG', NULL, NULL, N'Mở');

-- 11. PHIẾU ĐỀ XUẤT, QUYẾT ĐỊNH PHÊ DUYỆT & 3 TIỂU BAN NGHIỆM THU
INSERT INTO PhieuDeXuat (SoPhieuDX, NgayDeXuat, MaCanBo, NguoiTao) VALUES
('PDX-24-01', '2024-08-12', 'CB0412', 'TK_CB01'),
('PDX-25-01', '2025-08-10', 'CB0412', 'TK_CB01'),
('PDX-25-02', '2025-08-11', 'CB0418', 'TK_CB02'),
('PDX-25-03', '2025-08-12', 'CB0501', 'TK_QL01'),
('PDX-25-04', '2025-08-14', 'CB0504', 'TK_QL01'),
('PDX-25-05', '2025-08-15', 'CB0505', 'TK_QL01'),
('PDX-25-06', '2025-08-16', 'CB0430', 'TK_CB01');

INSERT INTO QDPheDuyet (SoQD, NgayKy, NguoiKy, TepBanKy, NguoiTao) VALUES
(N'1850/QĐ-HVKTQS', '2024-09-20', N'Thiếu tướng Phan Văn Hùng', N'scan/qd_1850_2024.pdf', 'TK_QL01'),
(N'1920/QĐ-HVKTQS', '2025-09-25', N'Thiếu tướng Phan Văn Hùng', N'scan/qd_1920_2025.pdf', 'TK_QL01');

INSERT INTO QDThanhLapTieuBan (SoQD, NgayKy, NguoiKy, TepBanKy, NguoiTao) VALUES
(N'815/QĐ-HVKTQS', '2025-04-02', N'Thiếu tướng Phan Văn Hùng', N'scan/qd_tltb_815.pdf', 'TK_QL01');

INSERT INTO TieuBan (MaTieuBan, SoTieuBan, LinhVuc, ThoiGian, DiaDiem, SoQD, NguoiTao) VALUES
('TB25_01', 1, N'Công nghệ thông tin & An toàn thông tin', '2026-04-20', N'Phòng họp H9-302', N'815/QĐ-HVKTQS', 'TK_QL01'),
('TB25_02', 2, N'Cơ khí chế tạo & Hóa – Lý kỹ thuật',      '2026-04-21', N'Phòng họp H3-105', N'815/QĐ-HVKTQS', 'TK_QL01'),
('TB25_05', 5, N'Vũ khí, Đạn & Cơ điện tử quân sự',        '2026-04-22', N'Phòng họp H4-201', N'815/QĐ-HVKTQS', 'TK_QL01');

INSERT INTO ThanhVienTieuBan (MaTieuBan, MaCanBo, ChucDanh, NguoiTao) VALUES
-- Tiểu ban 01 (V4)
('TB25_01', 'CB0418', N'Trưởng tiểu ban', 'TK_QL01'),
('TB25_01', 'CB0412', N'Phó tiểu ban',    'TK_QL01'),
('TB25_01', 'CB0430', N'Thư ký',          'TK_QL01'),
('TB25_01', 'CB0504', N'Ủy viên',         'TK_QL01'),
('TB25_01', 'CB0505', N'Ủy viên',         'TK_QL01'),
-- Tiểu ban 02 (K1 & K2 - chứng minh phân tách phạm vi Tiểu ban với tb.tb05)
('TB25_02', 'CB0504', N'Trưởng tiểu ban', 'TK_QL01'),
('TB25_02', 'CB0505', N'Phó tiểu ban',    'TK_QL01'),
('TB25_02', 'CB0502', N'Thư ký',          'TK_QL01'),
('TB25_02', 'CB0501', N'Ủy viên',         'TK_QL01'),
('TB25_02', 'CB0503', N'Ủy viên',         'TK_QL01'),
-- Tiểu ban 05 (K11)
('TB25_05', 'CB0501', N'Trưởng tiểu ban', 'TK_QL01'),
('TB25_05', 'CB0502', N'Phó tiểu ban',    'TK_QL01'),
('TB25_05', 'CB0430', N'Thư ký',          'TK_QL01'),
('TB25_05', 'CB0503', N'Ủy viên',         'TK_QL01'),
('TB25_05', 'CB0505', N'Ủy viên',         'TK_QL01');

-- 12. ĐỀ TÀI NCKH (bao phủ đủ 5 trạng thái: Đề xuất / Đăng ký / Đang thực hiện / Dừng / Đã nghiệm thu & 3 trạng thái xét chọn Khoa)
INSERT INTO DeTai (
    IdDeTai, MaDeTai, TenDeTai, LinhVuc, MucTieu, NoiDung, SanPhamDuKien, YeuCauHocVien,
    TrangThai, PhienToanThe, MaNamHoc, MaDonVi, SoPhieuDX, SoQDPheDuyet, MaTieuBan, MucDoMat, KetQuaXetChon, NguoiTao
) VALUES
-- Năm trước 2024-2025
(1001, '24.V4.01', N'Nghiên cứu ứng dụng học sâu phát hiện xâm nhập mạng nội bộ quân sự',
 N'An toàn thông tin', N'Xây dựng mô hình phát hiện bất thường lưu lượng mạng nội bộ với độ chính xác trên 95%',
 N'Thu thập tập dữ liệu mạng, huấn luyện mô hình LSTM-CNN và xây dựng module cảnh báo thời gian thực.',
 N'Phần mềm cảnh báo xâm nhập + 01 bài báo khoa học', N'Nắm vững Python, mạng máy tính',
 N'Đã nghiệm thu', 1, '2024-2025', 'V4', 'PDX-24-01', N'1850/QĐ-HVKTQS', NULL, N'Hạn chế', N'Đạt', 'TK_QL01'),

-- Năm 2025-2026: Các đề tài đã phê duyệt theo 1920/QĐ-HVKTQS
(2001, '25.V4.01', N'Xây dựng hệ thống giám sát và phát hiện tấn công mạng nội bộ bằng học máy',
 N'Công nghệ thông tin', N'Tự động phân tích gói tin và cảnh báo sớm tấn công DDoS, dò quét cổng trong mạng LAN',
 N'Thiết kế kiến trúc thu thập log tập trung, huấn luyện bộ phân loại Random Forest và giao diện trực quan.',
 N'Chương trình thử nghiệm + Báo cáo tổng kết', N'Thành thạo C#, Python, phân tích dữ liệu',
 N'Đã nghiệm thu', 1, '2025-2026', 'V4', 'PDX-25-01', N'1920/QĐ-HVKTQS', 'TB25_01', N'Thường', N'Đạt', 'TK_CB01'),

(2002, '25.V4.02', N'Nghiên cứu nhận dạng ảnh viễn thám độ phân giải cao phục vụ trinh sát địa hình',
 N'Trí tuệ nhân tạo', N'Phân đoạn đối tượng đường giao thông, công trình trên ảnh vệ tinh quang học',
 N'Xây dựng mạng U-Net cải tiến và công cụ hiển thị bản đồ số.',
 N'Bộ công cụ phần mềm + 01 bài báo trong nước', N'Biết xử lý ảnh số, PyTorch',
 N'Đang thực hiện', 0, '2025-2026', 'V4', 'PDX-25-02', N'1920/QĐ-HVKTQS', 'TB25_01', N'Hạn chế', N'Đạt', 'TK_CB02'),

(2003, '25.V4.03', N'Phát triển phần mềm quản lý trang bị phòng thí nghiệm bằng mã QR nội bộ',
 N'Hệ thống thông tin', N'Số hóa sổ theo dõi mượn trả và kiểm kê định kỳ thiết bị thực hành tại khoa',
 N'Phân tích thiết kế CSDL, xây dựng Web API và ứng dụng quét mã QR.',
 N'Phần mềm hoàn chỉnh triển khai thử nghiệm tại V4', N'Biết SQL Server, React, ASP.NET Core',
 N'Đang thực hiện', 0, '2025-2026', 'V4', 'PDX-25-01', N'1920/QĐ-HVKTQS', 'TB25_01', N'Thường', N'Đạt', 'TK_CB01'),

(2004, '25.K11.03', N'Nghiên cứu mô phỏng động lực học cơ cấu tự động súng bộ binh thế hệ mới',
 N'Vũ khí – Đạn', N'Xây dựng mô hình tính toán vận tốc, gia tốc khâu dẫn và tối ưu lò xo đẩy về',
 N'Thiết lập hệ phương trình vi phân chuyển động, mô phỏng số trên MATLAB/ADAMS và đối chiếu thực nghiệm.',
 N'Chương trình mô phỏng + Bản vẽ kỹ thuật + Báo cáo', N'Nắm vững cơ học máy, MATLAB',
 N'Đang thực hiện', 0, '2025-2026', 'K11', 'PDX-25-03', N'1920/QĐ-HVKTQS', 'TB25_05', N'Mật', N'Đạt', 'TK_QL01'),

(2005, '25.K1.01', N'Nghiên cứu tổng hợp vật liệu hấp phụ xử lý kim loại nặng trong nước thải trạm xưởng',
 N'Hóa – Lý kỹ thuật', N'Chế tạo vật liệu nano từ tính hấp phụ chì và cadimi hiệu suất cao',
 N'Tổng hợp mẫu, đo phổ XRD/SEM và thử nghiệm hấp phụ theo pH, thời gian.',
 N'Mẫu vật liệu + Quy trình công nghệ', N'Kỹ năng thí nghiệm hóa phân tích',
 N'Đã nghiệm thu', 0, '2025-2026', 'K1', 'PDX-25-04', N'1920/QĐ-HVKTQS', 'TB25_02', N'Thường', N'Đạt', 'TK_QL01'),

(2006, '25.K2.01', N'Thiết kế tay máy gắp phôi tự động cho máy phay CNC cỡ nhỏ phục vụ huấn luyện',
 N'Cơ khí – Tự động hóa', N'Thiết kế kết cấu cơ khí 4 bậc tự do và mạch điều khiển PLC',
 N'Tính toán động học, dựng mô hình 3D SolidWorks và lập trình điều khiển chu trình cấp phôi.',
 N'Mô hình tay máy + Tài liệu hướng dẫn thực hành', N'Biết SolidWorks, PLC Mitsubishi',
 N'Đang thực hiện', 0, '2025-2026', 'K2', 'PDX-25-05', N'1920/QĐ-HVKTQS', 'TB25_02', N'Thường', N'Đạt', 'TK_QL01'),

-- Đề tài đã có phiếu đăng ký gửi nộp (trạng thái 'Đăng ký') & Đề tài ở trạng thái 'Đề xuất'
(2007, NULL, N'Nghiên cứu xây dựng trợ lý hỏi đáp quy chế đào tạo nội bộ dựa trên mô hình ngôn ngữ nhỏ',
 N'Trí tuệ nhân tạo', N'Hỗ trợ học viên tra cứu nhanh quy chế học vụ, NCKH hoàn toàn ngoại tuyến trong mạng LAN',
 N'Chuẩn hóa kho văn bản quy chế, xây dựng pipeline RAG cục bộ và giao diện tra cứu Web.',
 N'Ứng dụng Web hỏi đáp nội bộ + Báo cáo tổng kết', N'Biết lập trình Web, xử lý ngôn ngữ tự nhiên',
 N'Đăng ký', 0, '2025-2026', 'V4', 'PDX-25-02', NULL, NULL, N'Thường', N'Đạt', 'TK_CB02'),

(2008, NULL, N'Tối ưu hóa thuật toán định tuyến truyền tin đa chặng cho mạng cảm biến không dây chiến thuật',
 N'Mạng & Truyền thông', N'Giảm tiêu thụ năng lượng nút mạng và tăng tỷ lệ chuyển gói thành công',
 N'Mô phỏng giao thức định tuyến phân cụm trên NS-3 và đánh giá hiệu năng.',
 N'Mã nguồn mô phỏng NS-3 + 01 bài báo khoa học', N'Kiến thức mạng không dây, C++/Python',
 N'Đề xuất', 0, '2025-2026', 'V4', 'PDX-25-02', NULL, NULL, N'Hạn chế', N'Đạt', 'TK_CB02'),

-- Bổ sung đủ xếp loại Giỏi (sạch kỷ luật), Khá, Đạt, trạng thái Dừng và CB0505 chạm trần 3/3 đề tài
(2009, '25.K2.02', N'Nghiên cứu thiết kế cơ cấu cấp phôi tự động cho dây chuyền dập chi tiết mỏng',
 N'Cơ khí – Tự động hóa', N'Tăng năng suất cấp phôi tự động và giảm sai số định vị dưới 0,05mm',
 N'Tính toán động lực học cơ cấu cam – thanh truyền, mô phỏng CAD/CAE và chế tạo mô hình.',
 N'Mô hình cơ khí + Bản vẽ lắp + 01 bài báo trong nước', N'Sử dụng tốt Inventor/SolidWorks',
 N'Đã nghiệm thu', 0, '2025-2026', 'K2', 'PDX-25-05', N'1920/QĐ-HVKTQS', 'TB25_02', N'Thường', N'Đạt', 'TK_QL01'),

(2010, '25.K2.03', N'Khảo sát ảnh hưởng chế độ cắt đến nhám bề mặt hợp kim nhôm hàng không trên máy phay 3 trục',
 N'Cơ khí – Tự động hóa', N'Xác định bộ thông số vận tốc cắt và lượng chạy dao tối ưu cho hợp kim Al7075',
 N'Quy hoạch thực nghiệm Taguchi, gia công mẫu thử và đo độ nhám bề mặt Ra.',
 N'Bộ số liệu thực nghiệm + Báo cáo tổng kết', N'Nắm vững công nghệ chế tạo máy',
 N'Đã nghiệm thu', 0, '2025-2026', 'K2', 'PDX-25-05', N'1920/QĐ-HVKTQS', 'TB25_02', N'Thường', N'Đạt', 'TK_QL01'),

(2011, '25.K1.02', N'Nghiên cứu chế tạo màng phủ bảo quản chi tiết kim loại trong môi trường biển đảo',
 N'Hóa – Lý kỹ thuật', N'Tổng hợp hệ sơn lót ức chế ăn mòn điện hóa trong sương muối',
 N'Pha chế mẫu sơn, thử nghiệm mù muối theo TCVN và đánh giá độ bám dính.',
 N'Mẫu màng phủ + Quy trình pha chế', N'Kiến thức ăn mòn và bảo vệ kim loại',
 N'Dừng', 0, '2025-2026', 'K1', 'PDX-25-04', N'1920/QĐ-HVKTQS', NULL, N'Thường', N'Đạt', 'TK_QL01'),

(2012, '25.K1.03', N'Xây dựng quy trình phân tích nhanh hàm lượng nitrat trong nước sinh hoạt doanh trại',
 N'Hóa – Lý kỹ thuật', N'Rút ngắn thời gian đo quang phổ hiện trường xuống dưới 15 phút',
 N'Chuẩn hóa đường chuẩn trắc quang và đối chiếu trên các mẫu nước thực tế.',
 N'Bộ quy trình phân tích nhanh + Báo cáo tổng kết', N'Kỹ năng phân tích trắc quang',
 N'Đã nghiệm thu', 0, '2025-2026', 'K1', 'PDX-25-04', N'1920/QĐ-HVKTQS', 'TB25_02', N'Thường', N'Đạt', 'TK_QL01'),

-- Đề tài đang chờ Hội đồng Khoa xét chọn ('Chờ xét' & 'Không chọn') và đề tài có phiếu 'Đơn vị xác nhận' / 'Khoa nhận'
(2013, NULL, N'Nghiên cứu phát hiện mã độc tống tiền dựa trên hành vi truy cập tệp thời gian thực',
 N'An toàn thông tin', N'Nhận diện sớm hành vi mã hóa hàng loạt trên máy trạm Windows nội bộ',
 N'Theo dõi lời gọi hệ thống tệp, trích chọn đặc trưng entropy và cảnh báo tức thời.',
 N'Agent giám sát thử nghiệm + Báo cáo tổng kết', N'Biết lập trình C/C++, Windows Internals',
 N'Đăng ký', 0, '2025-2026', 'V4', 'PDX-25-06', NULL, NULL, N'Thường', N'Đạt', 'TK_CB01'),

(2014, NULL, N'Xây dựng công cụ kiểm tra cấu hình an toàn máy chủ Linux tự động theo tiêu chuẩn cơ sở',
 N'An toàn thông tin', N'Tự động hóa rà soát 80 tiêu chí cấu hình cứng hóa máy chủ nội bộ',
 N'Viết bộ kịch bản kiểm tra không xâm nhập và xuất báo cáo khắc phục.',
 N'Bộ công cụ kiểm tra + Báo cáo tổng kết', N'Thành thạo Linux, Bash/Python',
 N'Đăng ký', 0, '2025-2026', 'V4', 'PDX-25-06', NULL, NULL, N'Thường', N'Đạt', 'TK_CB01'),

(2015, NULL, N'Nghiên cứu tích hợp chữ ký số nội bộ trên hệ thống quản lý biểu mẫu điện tử',
 N'Hệ thống thông tin', N'Đảm bảo tính toàn vẹn và chống chối bỏ cho hồ sơ phê duyệt trực tuyến',
 N'Nghiên cứu chuẩn PKI, tích hợp ký số PDF/XML và kiểm thử hiệu năng.',
 N'Module ký số mẫu + Báo cáo tổng kết', N'Hiểu biết mật mã học ứng dụng',
 N'Đề xuất', 0, '2025-2026', 'V4', 'PDX-25-06', NULL, NULL, N'Thường', N'Chờ xét', 'TK_CB01'),

(2016, NULL, N'Khảo sát tổng quan các hệ quản trị cơ sở dữ liệu quan hệ mã nguồn mở thông dụng',
 N'Hệ thống thông tin', N'So sánh tính năng cơ bản giữa PostgreSQL và MySQL',
 N'Tổng hợp tài liệu lý thuyết và chạy thử nghiệm cơ bản.',
 N'Báo cáo tổng hợp', N'Biết SQL cơ bản',
 N'Đề xuất', 0, '2025-2026', 'V4', 'PDX-25-06', NULL, NULL, N'Thường', N'Không chọn', 'TK_CB01');

-- 13. THÀNH VIÊN & CÁN BỘ HƯỚNG DẪN HIỆN HÀNH CỦA CÁC ĐỀ TÀI ĐÃ PHÊ DUYỆT
-- Lưu ý: hv.nam (20210012) tham gia với vai trò Thành viên ở đề tài 2003 năm 2025-2026 để có đề tài đang chạy nộp tiến độ/báo cáo,
-- đồng thời vẫn giữ số lần Chủ trì năm 2025-2026 = 0 để tự do đăng ký làm Chủ trì đề tài mới!
INSERT INTO ThanhVienDeTai (IdDeTai, MaHocVien, VaiTro, NgayBatDau, NguoiTao) VALUES
(1001, '20210012', N'Chủ trì',    '2024-09-20', 'TK_QL01'),
(1001, '20210045', N'Thành viên', '2024-09-20', 'TK_QL01'),
(2001, '20210102', N'Chủ trì',    '2025-09-25', 'TK_QL01'),
(2001, '20210115', N'Thành viên', '2025-09-25', 'TK_QL01'),
(2002, '20210045', N'Chủ trì',    '2025-09-25', 'TK_QL01'),
(2002, '20210401', N'Thành viên', '2025-09-25', 'TK_QL01'),
(2003, '20210115', N'Chủ trì',    '2025-09-25', 'TK_QL01'),
(2003, '20210012', N'Thành viên', '2025-09-25', 'TK_QL01'),
(2004, '20210201', N'Chủ trì',    '2025-09-25', 'TK_QL01'),
(2004, '20210205', N'Thành viên', '2025-09-25', 'TK_QL01'),
(2005, '20210308', N'Chủ trì',    '2025-09-25', 'TK_QL01'), -- Có vi phạm kỷ luật (R9)
(2006, '20210301', N'Chủ trì',    '2025-09-25', 'TK_QL01'),
(2009, '20210306', N'Chủ trì',    '2025-09-25', 'TK_QL01'),
(2009, '20210301', N'Thành viên', '2025-09-25', 'TK_QL01'),
(2010, '20210205', N'Chủ trì',    '2025-09-25', 'TK_QL01'),
(2011, '20210312', N'Chủ trì',    '2025-09-25', 'TK_QL01'), -- Đề tài đã Dừng
(2012, '20210128', N'Chủ trì',    '2025-09-25', 'TK_QL01');

INSERT INTO HuongDanDeTai (IdDeTai, MaCanBo, LoaiHuongDan, NgayBatDau, NguoiTao) VALUES
(1001, 'CB0412', N'Chính', '2024-09-20', 'TK_QL01'),
(2001, 'CB0412', N'Chính', '2025-09-25', 'TK_QL01'),
(2001, 'CB0430', N'Phụ',   '2025-09-25', 'TK_QL01'),
(2002, 'CB0418', N'Chính', '2025-09-25', 'TK_QL01'),
(2003, 'CB0412', N'Chính', '2025-09-25', 'TK_QL01'), -- CB0412 đang HD chính 2/3 đề tài năm 2025-2026
(2004, 'CB0501', N'Chính', '2025-09-25', 'TK_QL01'),
(2004, 'CB0502', N'Phụ',   '2025-09-25', 'TK_QL01'),
(2005, 'CB0504', N'Chính', '2025-09-25', 'TK_QL01'),
(2006, 'CB0505', N'Chính', '2025-09-25', 'TK_QL01'), -- (1/3 của CB0505)
(2009, 'CB0505', N'Chính', '2025-09-25', 'TK_QL01'), -- (2/3 của CB0505)
(2010, 'CB0505', N'Chính', '2025-09-25', 'TK_QL01'), -- (3/3 của CB0505 -> Chạm trần định mức R4!)
(2011, 'CB0504', N'Chính', '2025-09-25', 'TK_QL01'), -- Đề tài Dừng không tính vào định mức đang HD
(2012, 'CB0504', N'Chính', '2025-09-25', 'TK_QL01');

-- 14. PHIẾU ĐĂNG KÝ ĐỀ TÀI (bao phủ đủ 6 trạng thái: Nháp / Đã nộp / Đơn vị xác nhận / Khoa nhận / Đã duyệt / Bị trả lại)
INSERT INTO PhieuDangKy (SoPhieuDK, NgayDangKy, KetQuaKiemTra, IdDeTai, TrangThai, LyDoTraLai, NguoiTao) VALUES
('PDK-25-01', '2025-09-05', N'Đạt',                  2001, N'Đã duyệt',         NULL, 'TK_QL01'),
('PDK-25-02', '2025-09-06', N'Đạt',                  2002, N'Đã duyệt',         NULL, 'TK_QL01'),
('PDK-25-03', '2025-09-06', N'Đạt',                  2003, N'Đã duyệt',         NULL, 'TK_QL01'),
('PDK-25-04', '2025-09-07', N'Đạt',                  2004, N'Đã duyệt',         NULL, 'TK_HV02'),
('PDK-25-05', '2025-09-08', N'Đạt',                  2005, N'Đã duyệt',         NULL, 'TK_QL01'),
('PDK-25-06', '2025-09-08', N'Đạt',                  2006, N'Đã duyệt',         NULL, 'TK_QL01'),
('PDK-25-07', '2025-09-10', N'Đạt',                  2007, N'Đã nộp',           NULL, 'TK_HV01'), -- Chờ Tiểu đoàn 1 xác nhận
('PDK-25-08', '2025-09-08', N'Đạt',                  2009, N'Đã duyệt',         NULL, 'TK_QL01'),
('PDK-25-09', '2025-09-09', N'Đạt',                  2010, N'Đã duyệt',         NULL, 'TK_QL01'),
('PDK-25-10', '2025-09-09', N'Đạt',                  2011, N'Đã duyệt',         NULL, 'TK_QL01'),
('PDK-25-11', '2025-09-09', N'Đạt',                  2012, N'Đã duyệt',         NULL, 'TK_QL01'),
('PDK-25-12', '2025-09-11', N'Đạt',                  2013, N'Đơn vị xác nhận',  NULL, 'TK_QL01'), -- Chờ Khoa V4 tiếp nhận
('PDK-25-13', '2025-09-12', N'Đạt',                  2014, N'Khoa nhận',        NULL, 'TK_QL01'), -- Sẵn sàng để QLKHQS tích chọn lập QĐ phê duyệt ngay!
('PDK-25-14', '2025-09-12', N'Không đạt tiêu chuẩn', 2008, N'Bị trả lại',       N'Học viên Phan Quốc Khánh (20210309) còn nợ 01 học phần học kỳ trước, đề nghị kiện toàn lại nhóm.', 'TK_QL01'),
('PDK-25-15', '2025-09-14', N'Đạt',                  2008, N'Nháp',             NULL, 'TK_HV01'); -- Bản nháp của hv.nam để thử sửa / xóa nháp

INSERT INTO CTPhieuDangKy (SoPhieuDK, MaHocVien, VaiTro, DiemTBC, NoMon, LuuBan, NguoiTao) VALUES
('PDK-25-01', '20210102', N'Chủ trì',    8.15, 0, 0, 'TK_QL01'),
('PDK-25-01', '20210115', N'Thành viên', 7.35, 0, 0, 'TK_QL01'),
('PDK-25-02', '20210045', N'Chủ trì',    6.90, 0, 0, 'TK_QL01'),
('PDK-25-02', '20210401', N'Thành viên', 6.20, 0, 0, 'TK_QL01'),
('PDK-25-03', '20210115', N'Chủ trì',    7.35, 0, 0, 'TK_QL01'),
('PDK-25-03', '20210012', N'Thành viên', 7.60, 0, 0, 'TK_QL01'),
('PDK-25-04', '20210201', N'Chủ trì',    8.40, 0, 0, 'TK_HV02'),
('PDK-25-04', '20210205', N'Thành viên', 7.20, 0, 0, 'TK_HV02'),
('PDK-25-05', '20210308', N'Chủ trì',    7.80, 0, 0, 'TK_QL01'),
('PDK-25-06', '20210301', N'Chủ trì',    7.90, 0, 0, 'TK_QL01'),
('PDK-25-07', '20210012', N'Chủ trì',    7.60, 0, 0, 'TK_HV01'),
('PDK-25-07', '20210045', N'Thành viên', 6.90, 0, 0, 'TK_HV01'),
('PDK-25-08', '20210306', N'Chủ trì',    7.25, 0, 0, 'TK_QL01'),
('PDK-25-08', '20210301', N'Thành viên', 7.90, 0, 0, 'TK_QL01'),
('PDK-25-09', '20210205', N'Chủ trì',    7.20, 0, 0, 'TK_QL01'),
('PDK-25-10', '20210312', N'Chủ trì',    7.15, 0, 0, 'TK_QL01'),
('PDK-25-11', '20210128', N'Chủ trì',    7.45, 0, 0, 'TK_QL01'),
('PDK-25-12', '20210136', N'Chủ trì',    7.75, 0, 0, 'TK_QL01'),
('PDK-25-13', '20210128', N'Chủ trì',    7.45, 0, 0, 'TK_QL01'),
('PDK-25-13', '20210136', N'Thành viên', 7.75, 0, 0, 'TK_QL01'),
('PDK-25-14', '20210309', N'Chủ trì',    7.40, 1, 0, 'TK_QL01'),
('PDK-25-15', '20210012', N'Chủ trì',    7.60, 0, 0, 'TK_HV01');

INSERT INTO HuongDanDangKy (SoPhieuDK, MaCanBo, LoaiHuongDan, NguoiTao) VALUES
('PDK-25-01', 'CB0412', N'Chính', 'TK_QL01'),
('PDK-25-01', 'CB0430', N'Phụ',   'TK_QL01'),
('PDK-25-02', 'CB0418', N'Chính', 'TK_QL01'),
('PDK-25-03', 'CB0412', N'Chính', 'TK_QL01'),
('PDK-25-04', 'CB0501', N'Chính', 'TK_HV02'),
('PDK-25-04', 'CB0502', N'Phụ',   'TK_HV02'),
('PDK-25-05', 'CB0504', N'Chính', 'TK_QL01'),
('PDK-25-06', 'CB0505', N'Chính', 'TK_QL01'),
('PDK-25-07', 'CB0412', N'Chính', 'TK_HV01'),
('PDK-25-08', 'CB0505', N'Chính', 'TK_QL01'),
('PDK-25-09', 'CB0505', N'Chính', 'TK_QL01'),
('PDK-25-10', 'CB0504', N'Chính', 'TK_QL01'),
('PDK-25-11', 'CB0504', N'Chính', 'TK_QL01'),
('PDK-25-12', 'CB0430', N'Chính', 'TK_QL01'),
('PDK-25-13', 'CB0430', N'Chính', 'TK_QL01'),
('PDK-25-14', 'CB0418', N'Chính', 'TK_QL01'),
('PDK-25-15', 'CB0418', N'Chính', 'TK_HV01');

-- 15. PHIẾU TIẾN ĐỘ ĐỢT 1 & ĐỢT 2 + QUYẾT ĐỊNH ĐIỀU CHỈNH (đủ Dừng, Đổi tên/nội dung, Đổi thành viên)
INSERT INTO PhieuTienDo (
    SoPhieuTD, Dot, NgayNop, NoiDungDaLam, KeHoachTiep, PhanTramKhoiLuong,
    NhanXetCBHD, DeNghiDieuChinh, KetQuaKiemTra, IdDeTai, DaXacNhanCBHD, NgayXacNhanCBHD, NguoiTao
) VALUES
-- Đợt 1 (ngưỡng 30%)
('PTD-25-D1-01', 1, '2025-12-05', N'Hoàn thành khảo sát, thu thập tập dữ liệu PCAP và xây dựng module trích chọn đặc trưng',
 N'Huấn luyện mô hình phân loại và tích hợp giao diện Web', 45, N'Nhóm làm việc nghiêm túc, vượt kế hoạch đợt 1', NULL, N'Đạt ngưỡng', 2001, 1, '2025-12-06', 'TK_QL01'),
('PTD-25-D1-02', 1, '2025-12-07', N'Đã chuẩn hóa bộ ảnh vệ tinh mẫu và thử nghiệm mạng U-Net cơ sở',
 N'Tối ưu hàm mất mát và xây dựng giao diện hiển thị bản đồ', 38, N'Đạt yêu cầu tiến độ đợt 1', N'Bổ sung 01 thành viên hỗ trợ lập trình giao diện', N'Đạt ngưỡng', 2002, 1, '2025-12-08', 'TK_QL01'),
('PTD-25-D1-03', 1, '2025-12-09', N'Mới tìm hiểu tài liệu và phác thảo sơ đồ CSDL ban đầu',
 N'Đẩy nhanh xây dựng API quản lý thiết bị trong tháng 1', 22, N'Tiến độ chậm do trùng lịch thi học kỳ, cần đôn đốc', NULL, N'Dưới ngưỡng', 2003, 1, '2025-12-10', 'TK_CB01'),
('PTD-25-D1-04', 1, '2025-12-08', N'Thiết lập xong hệ phương trình động lực học và mô hình 3D khâu dẫn',
 N'Chạy mô phỏng số trên ADAMS và viết báo cáo', 42, N'Đảm bảo đúng tiến độ đề ra', NULL, N'Đạt ngưỡng', 2004, 1, '2025-12-09', 'TK_HV02'),
('PTD-25-D1-05', 1, '2025-12-08', N'Tổng hợp thành công 3 mẻ hạt nano từ tính và đo phổ XRD',
 N'Thử nghiệm hấp phụ kim loại nặng và phân tích kết quả', 50, N'Kết quả thí nghiệm tốt', NULL, N'Đạt ngưỡng', 2005, 1, '2025-12-09', 'TK_QL01'),
('PTD-25-D1-06', 1, '2025-12-10', N'Mới dựng sơ bộ khung đế tay máy trên SolidWorks',
 N'Hoàn thiện cơ cấu kẹp và tủ điều khiển PLC', 25, N'Chưa đạt ngưỡng 30% do chờ linh kiện khí nén', N'Đổi tên chi tiết cơ cấu chấp hành cho sát thực tế', N'Dưới ngưỡng', 2006, 0, NULL, 'TK_QL01'),
('PTD-25-D1-09', 1, '2025-12-07', N'Hoàn thành tính toán động học cơ cấu cam và bản vẽ chi tiết',
 N'Gia công mô hình và chạy thử nghiệm độ chính xác', 48, N'Đạt tiến độ tốt', NULL, N'Đạt ngưỡng', 2009, 1, '2025-12-08', 'TK_QL01'),
('PTD-25-D1-10', 1, '2025-12-08', N'Chuẩn bị phôi nhôm Al7075 và lập ma trận thực nghiệm Taguchi',
 N'Tiến hành phay mẫu và đo độ nhám Ra', 35, N'Đạt yêu cầu đợt 1', NULL, N'Đạt ngưỡng', 2010, 1, '2025-12-09', 'TK_QL01'),
('PTD-25-D1-11', 1, '2025-12-10', N'Mới tổng hợp tài liệu tổng quan về hệ sơn chống ăn mòn',
 N'Đề nghị dừng đề tài do học viên chủ trì đi thực tập dài hạn tại nhà máy', 15, N'Nhất trí đề nghị dừng thực hiện đề tài theo kế hoạch công tác', N'Xin dừng thực hiện đề tài', N'Dưới ngưỡng', 2011, 1, '2025-12-11', 'TK_QL01'),
('PTD-25-D1-12', 1, '2025-12-09', N'Xây dựng xong đường chuẩn đo quang phổ nitrat trong phòng thí nghiệm',
 N'Thử nghiệm trên mẫu nước thực tế', 40, N'Đảm bảo tiến độ', NULL, N'Đạt ngưỡng', 2012, 1, '2025-12-10', 'TK_QL01'),

-- Đợt 2 (ngưỡng 70%)
('PTD-25-D2-01', 2, '2026-03-04', N'Hoàn thiện toàn bộ mô hình Random Forest và giao diện cảnh báo thời gian thực',
 N'Viết báo cáo tổng kết và chuẩn bị bảo vệ tại Tiểu ban 01', 88, N'Hoàn thành tốt mục tiêu, đủ điều kiện nghiệm thu', NULL, N'Đạt ngưỡng', 2001, 1, '2026-03-05', 'TK_QL01'),
('PTD-25-D2-02', 2, '2026-03-05', N'Huấn luyện xong mạng U-Net cải tiến đạt IoU 84% trên tập ảnh thử nghiệm',
 N'Hoàn thiện công cụ hiển thị bản đồ số', 76, N'Đạt ngưỡng tiến độ lần 2', NULL, N'Đạt ngưỡng', 2002, 1, '2026-03-06', 'TK_QL01'),
('PTD-25-D2-03', 2, '2026-03-06', N'Đã hoàn thành API quản lý mượn trả, đang ghép nối chức năng in tem QR',
 N'Kiểm thử tích hợp tại phòng thí nghiệm Viện V4', 62, N'Cần đẩy nhanh tiến độ hoàn thiện giao diện trước ngày 25/3', NULL, N'Dưới ngưỡng', 2003, 0, NULL, 'TK_HV01'),
('PTD-25-D2-04', 2, '2026-03-05', N'Hoàn thành mô phỏng số trên ADAMS và đối chiếu kết quả thực nghiệm',
 N'Hoàn chỉnh bản vẽ kỹ thuật và thuyết minh tổng kết', 82, N'Đảm bảo chất lượng chuyên môn', NULL, N'Đạt ngưỡng', 2004, 1, '2026-03-06', 'TK_HV02'),
('PTD-25-D2-05', 2, '2026-03-04', N'Hoàn tất thử nghiệm hấp phụ ion Pb2+ và Cd2+, hiệu suất đạt 94%',
 N'Hoàn thiện báo cáo tổng kết đề tài', 90, N'Kết quả thực nghiệm đầy đủ, tin cậy', NULL, N'Đạt ngưỡng', 2005, 1, '2026-03-05', 'TK_QL01'),
('PTD-25-D2-06', 2, '2026-03-07', N'Đã lắp ráp khung cơ khí tay máy, đang lập trình chu trình điều khiển PLC',
 N'Chạy thử liên động và hiệu chỉnh sai số gắp phôi', 65, N'Khối lượng dưới 70%, đề nghị nhóm tăng cường thời gian tại xưởng', NULL, N'Dưới ngưỡng', 2006, 1, '2026-03-08', 'TK_QL01'),
('PTD-25-D2-09', 2, '2026-03-05', N'Chế tạo xong mô hình cơ cấu cấp phôi tự động và kiểm tra độ lặp lại',
 N'Viết bài báo khoa học và báo cáo tổng kết', 85, N'Đạt yêu cầu tiến độ đợt 2', NULL, N'Đạt ngưỡng', 2009, 1, '2026-03-06', 'TK_QL01'),
('PTD-25-D2-10', 2, '2026-03-06', N'Gia công xong 9 mẫu hợp kim nhôm và đo nhám bề mặt Ra',
 N'Xử lý thống kê số liệu và viết báo cáo', 75, N'Đảm bảo kế hoạch', NULL, N'Đạt ngưỡng', 2010, 1, '2026-03-07', 'TK_QL01'),
('PTD-25-D2-12', 2, '2026-03-06', N'Hoàn thành đối chiếu 15 mẫu nước sinh hoạt thực tế',
 N'Hoàn thiện quy trình hướng dẫn sử dụng nhanh', 72, N'Đạt ngưỡng đợt 2', NULL, N'Đạt ngưỡng', 2012, 1, '2026-03-07', 'TK_QL01');

INSERT INTO QDDieuChinh (SoQD, NgayKy, NguoiKy, TepBanKy, NguoiTao) VALUES
(N'2105/QĐ-HVKTQS', '2025-12-22', N'Thiếu tướng Phan Văn Hùng', N'scan/qd_dc_2105.pdf', 'TK_QL01');

INSERT INTO CTDieuChinh (SoQD, IdDeTai, LoaiDieuChinh, NoiDungCu, NoiDungMoi, NguoiTao) VALUES
(N'2105/QĐ-HVKTQS', 2002, N'Đổi thành viên',   N'Nhóm 01 học viên (20210045)', N'Bổ sung học viên Somsak Chanthavong (20210401)', 'TK_QL01'),
(N'2105/QĐ-HVKTQS', 2006, N'Đổi tên, nội dung',N'Thiết kế tay máy gắp phôi 3 bậc tự do', N'Thiết kế tay máy gắp phôi tự động cho máy phay CNC cỡ nhỏ phục vụ huấn luyện (4 bậc tự do)', 'TK_QL01'),
(N'2105/QĐ-HVKTQS', 2011, N'Dừng',             N'Đang thực hiện theo QĐ 1920/QĐ-HVKTQS', N'Dừng thực hiện đề tài do học viên chủ trì đi thực tập dài hạn tại nhà máy quốc phòng', 'TK_QL01');

-- 16. BÁO CÁO TỔNG KẾT, SẢN PHẨM & BIÊN BẢN NGHIỆM THU (đủ 4 mức xếp loại Xuất sắc / Giỏi / Khá / Đạt + 1 biên bản Nháp)
INSERT INTO BaoCaoTongKet (SoBaoCao, NgayNop, SoTrang, TepBaoCao, TomTat, IdDeTai, MaKiemTra, DaXacNhanCBHD, NgayXacNhanCBHD, NguoiTao) VALUES
('BC-24-01', '2025-04-05', 68, N'reports/24_V4_01_full.pdf',
 N'Đề tài đề xuất kiến trúc kết hợp CNN-LSTM phát hiện sớm tấn công mạng nội bộ với độ chính xác F1 = 96,4% trên tập dữ liệu thực nghiệm.',
 1001, 'a3f5c8e912b4d76019ab34cd56ef7890a1b2c3d4e5f60718293a4b5c6d7e8f90', 1, '2025-04-06', 'TK_HV01'),

('BC-25-01', '2026-04-08', 74, N'reports/25_V4_01_full.pdf',
 N'Hệ thống giám sát lưu lượng mạng nội bộ thời gian thực, phát hiện hiệu quả dò quét cổng và tấn công từ chối dịch vụ trong môi trường mạng LAN Học viện.',
 2001, 'b7e1d4a829c5f03148bc65de87fa9012b3c4d5e6f708192a3b4c5d6e7f8091a2', 1, '2026-04-09', 'TK_QL01'),

('BC-25-04', '2026-04-10', 82, N'reports/25_K11_03_full.pdf',
 N'Mô hình hóa động lực học cơ cấu tự động súng bộ binh, xác định quy luật vận tốc hộp khóa nòng và thông số tối ưu của lò xo đẩy về.',
 2004, 'c9a2e5b730d6f14259cd76ef980b1234c5d6e7f8091a2b3c4d5e6f708192a3b4', 1, '2026-04-11', 'TK_HV02'),

('BC-25-05', '2026-04-10', 60, N'reports/25_K1_01_full.pdf',
 N'Tổng hợp vật liệu nano Fe3O4@SiO2 xử lý hiệu quả 94% ion Pb2+ trong mẫu nước thải phòng thí nghiệm.',
 2005, 'd1b4f6c841e702536ade87f0a91c2345d6e7f8091a2b3c4d5e6f708192a3b4c5', 1, '2026-04-11', 'TK_QL01'),

('BC-25-09', '2026-04-09', 70, N'reports/25_K2_02_full.pdf',
 N'Thiết kế và chế tạo thành công mô hình cơ cấu cấp phôi tự động đạt sai số định vị 0,04mm phục vụ thực hành tự động hóa sản xuất.',
 2009, 'e2c5a7d952f813647bef9801ba2d3456e7f8091a2b3c4d5e6f708192a3b4c5d6', 1, '2026-04-10', 'TK_QL01'),

('BC-25-10', '2026-04-10', 58, N'reports/25_K2_03_full.pdf',
 N'Xác định bộ chế độ cắt hợp lý khi phay hợp kim nhôm Al7075 giúp giảm 22% độ nhám bề mặt Ra trên máy CNC 3 trục.',
 2010, 'f3d6b8ea630924758cf0a912cb3e4567f8091a2b3c4d5e6f708192a3b4c5d6e7', 1, '2026-04-11', 'TK_QL01'),

('BC-25-12', '2026-04-11', 52, N'reports/25_K1_03_full.pdf',
 N'Chuẩn hóa quy trình phân tích nhanh hàm lượng nitrat trong nước sinh hoạt với thời gian cho kết quả trong 12 phút.',
 2012, '04e7c9fb741a35869d01ba23dc4f5678091a2b3c4d5e6f708192a3b4c5d6e7f8', 0, NULL, 'TK_QL01');

INSERT INTO SanPham (SoBaoCao, STT, LoaiSanPham, MoTa, NguoiTao) VALUES
('BC-24-01', 1, N'Bài báo trong nước', N'Bài báo đăng trên Tạp chí Nghiên cứu KH&CN Quân sự, số 92 (2025)', 'TK_HV01'),
('BC-24-01', 2, N'Phần mềm',           N'Module cảnh báo xâm nhập mạng nội bộ IDS-MTA v1.0',               'TK_HV01'),
('BC-25-01', 1, N'Phần mềm',           N'Hệ thống giám sát an ninh mạng LAN NetGuard-MTA',                 'TK_QL01'),
('BC-25-01', 2, N'Bài báo trong nước', N'Bài báo hội nghị KHCN trẻ Học viện KTQS năm 2026',                'TK_QL01'),
('BC-25-04', 1, N'Phần mềm',           N'Chương trình mô phỏng động lực học cơ cấu tự động GunSim 1.0',    'TK_HV02'),
('BC-25-05', 1, N'Sản phẩm hữu hình',  N'50g mẫu vật liệu hấp phụ từ tính Fe3O4@SiO2',                     'TK_QL01'),
('BC-25-09', 1, N'Sản phẩm hữu hình',  N'Mô hình cơ cấu cấp phôi tự động chi tiết mỏng',                   'TK_QL01'),
('BC-25-09', 2, N'Bài báo trong nước', N'Bài báo đăng trên Kỷ yếu Hội nghị Cơ khí toàn quốc 2026',         'TK_QL01'),
('BC-25-10', 1, N'Sản phẩm hữu hình',  N'Bộ mẫu thử độ nhám hợp kim nhôm Al7075',                          'TK_QL01');

INSERT INTO BienBanNghiemThu (SoBienBan, NgayHop, KetLuan, DeNghiKhen, IdDeTai, DiemTrungBinh, XepLoai, TrangThai, TepBanKy, NguoiTao) VALUES
('BB-24-01', '2025-04-22', N'Đề tài hoàn thành xuất sắc mục tiêu, có sản phẩm chạy thực tế và bài báo công bố.', 1, 1001, 93.20, N'Xuất sắc', N'Đã chốt', N'scan/bb_24_01.pdf', 'TK_QL01'),
('BB-25-01', '2026-04-20', N'Kết quả nghiên cứu có tính ứng dụng cao, phần mềm hoạt động ổn định, trình bày rõ ràng.', 1, 2001, 92.40, N'Xuất sắc', N'Đã chốt', N'scan/bb_25_01.pdf', 'TK_TB05'),
('BB-25-05', '2026-04-21', N'Đề tài thực hiện đầy đủ nội dung thí nghiệm, báo cáo trình bày nghiêm túc.', 1, 2005, 86.00, N'Giỏi', N'Đã chốt', N'scan/bb_25_05.pdf', 'TK_QL01'),
('BB-25-09', '2026-04-21', N'Mô hình cơ khí hoạt động chính xác, có bài báo khoa học công bố kèm theo.', 1, 2009, 84.00, N'Giỏi', N'Đã chốt', N'scan/bb_25_09.pdf', 'TK_QL01'),
('BB-25-10', '2026-04-21', N'Số liệu thực nghiệm đáp ứng mục tiêu đề ra, cần mở rộng thêm miền vận tốc cắt.', 0, 2010, 75.00, N'Khá', N'Đã chốt', N'scan/bb_25_10.pdf', 'TK_QL01'),
('BB-25-12', '2026-04-21', N'Hoàn thành nội dung cơ bản theo thuyết minh, cần hoàn thiện thêm phần đánh giá sai số.', 0, 2012, 64.00, N'Đạt', N'Đã chốt', N'scan/bb_25_12.pdf', 'TK_QL01'),
-- Đề tài 25.K11.03 tại Tiểu ban 05 ở trạng thái Nháp để Thư ký tb.tb05 nhập/sửa điểm & chốt!
('BB-25-04', '2026-04-22', N'Đề tài giải quyết tốt bài toán mô phỏng động lực học, có ý nghĩa phục vụ giảng dạy.', 1, 2004, NULL, NULL, N'Nháp', NULL, 'TK_TB05');

-- Điểm đánh giá chi tiết của Tiểu ban
INSERT INTO PhieuDanhGia (SoBienBan, MaCanBo, MaTieuChi, Diem, NguoiTao) VALUES
-- BB-25-01 (Xuất sắc: TB = 92.40)
('BB-25-01','CB0418',1,9.5,'TK_TB05'),('BB-25-01','CB0418',2,19.0,'TK_TB05'),('BB-25-01','CB0418',3,14.0,'TK_TB05'),('BB-25-01','CB0418',4,37.0,'TK_TB05'),('BB-25-01','CB0418',5,4.5,'TK_TB05'),('BB-25-01','CB0418',6,9.0,'TK_TB05'),
('BB-25-01','CB0412',1,9.5,'TK_TB05'),('BB-25-01','CB0412',2,18.5,'TK_TB05'),('BB-25-01','CB0412',3,14.5,'TK_TB05'),('BB-25-01','CB0412',4,37.5,'TK_TB05'),('BB-25-01','CB0412',5,4.5,'TK_TB05'),('BB-25-01','CB0412',6,9.5,'TK_TB05'),
('BB-25-01','CB0430',1,9.0,'TK_TB05'),('BB-25-01','CB0430',2,18.0,'TK_TB05'),('BB-25-01','CB0430',3,14.0,'TK_TB05'),('BB-25-01','CB0430',4,36.5,'TK_TB05'),('BB-25-01','CB0430',5,4.5,'TK_TB05'),('BB-25-01','CB0430',6,9.0,'TK_TB05'),
('BB-25-01','CB0504',1,9.0,'TK_TB05'),('BB-25-01','CB0504',2,18.5,'TK_TB05'),('BB-25-01','CB0504',3,14.0,'TK_TB05'),('BB-25-01','CB0504',4,37.0,'TK_TB05'),('BB-25-01','CB0504',5,4.5,'TK_TB05'),('BB-25-01','CB0504',6,9.0,'TK_TB05'),
('BB-25-01','CB0505',1,9.0,'TK_TB05'),('BB-25-01','CB0505',2,18.5,'TK_TB05'),('BB-25-01','CB0505',3,14.0,'TK_TB05'),('BB-25-01','CB0505',4,37.0,'TK_TB05'),('BB-25-01','CB0505',5,4.5,'TK_TB05'),('BB-25-01','CB0505',6,9.0,'TK_TB05'),
-- BB-25-05 (Giỏi: TB = 86.00)
('BB-25-05','CB0504',1,8.5,'TK_QL01'),('BB-25-05','CB0504',2,17.0,'TK_QL01'),('BB-25-05','CB0504',3,13.0,'TK_QL01'),('BB-25-05','CB0504',4,34.5,'TK_QL01'),('BB-25-05','CB0504',5,4.5,'TK_QL01'),('BB-25-05','CB0504',6,8.5,'TK_QL01'),
('BB-25-05','CB0505',1,8.5,'TK_QL01'),('BB-25-05','CB0505',2,17.0,'TK_QL01'),('BB-25-05','CB0505',3,13.0,'TK_QL01'),('BB-25-05','CB0505',4,34.5,'TK_QL01'),('BB-25-05','CB0505',5,4.5,'TK_QL01'),('BB-25-05','CB0505',6,8.5,'TK_QL01'),
('BB-25-05','CB0502',1,8.5,'TK_QL01'),('BB-25-05','CB0502',2,17.0,'TK_QL01'),('BB-25-05','CB0502',3,13.0,'TK_QL01'),('BB-25-05','CB0502',4,34.5,'TK_QL01'),('BB-25-05','CB0502',5,4.5,'TK_QL01'),('BB-25-05','CB0502',6,8.5,'TK_QL01'),
('BB-25-05','CB0501',1,8.5,'TK_QL01'),('BB-25-05','CB0501',2,17.0,'TK_QL01'),('BB-25-05','CB0501',3,13.0,'TK_QL01'),('BB-25-05','CB0501',4,34.5,'TK_QL01'),('BB-25-05','CB0501',5,4.5,'TK_QL01'),('BB-25-05','CB0501',6,8.5,'TK_QL01'),
('BB-25-05','CB0503',1,8.5,'TK_QL01'),('BB-25-05','CB0503',2,17.0,'TK_QL01'),('BB-25-05','CB0503',3,13.0,'TK_QL01'),('BB-25-05','CB0503',4,34.5,'TK_QL01'),('BB-25-05','CB0503',5,4.5,'TK_QL01'),('BB-25-05','CB0503',6,8.5,'TK_QL01'),
-- BB-25-09 (Giỏi: TB = 84.00)
('BB-25-09','CB0504',1,8.5,'TK_QL01'),('BB-25-09','CB0504',2,17.0,'TK_QL01'),('BB-25-09','CB0504',3,12.5,'TK_QL01'),('BB-25-09','CB0504',4,33.5,'TK_QL01'),('BB-25-09','CB0504',5,4.0,'TK_QL01'),('BB-25-09','CB0504',6,8.5,'TK_QL01'),
('BB-25-09','CB0505',1,8.5,'TK_QL01'),('BB-25-09','CB0505',2,17.0,'TK_QL01'),('BB-25-09','CB0505',3,12.5,'TK_QL01'),('BB-25-09','CB0505',4,33.5,'TK_QL01'),('BB-25-09','CB0505',5,4.0,'TK_QL01'),('BB-25-09','CB0505',6,8.5,'TK_QL01'),
('BB-25-09','CB0502',1,8.5,'TK_QL01'),('BB-25-09','CB0502',2,17.0,'TK_QL01'),('BB-25-09','CB0502',3,12.5,'TK_QL01'),('BB-25-09','CB0502',4,33.5,'TK_QL01'),('BB-25-09','CB0502',5,4.0,'TK_QL01'),('BB-25-09','CB0502',6,8.5,'TK_QL01'),
('BB-25-09','CB0501',1,8.5,'TK_QL01'),('BB-25-09','CB0501',2,17.0,'TK_QL01'),('BB-25-09','CB0501',3,12.5,'TK_QL01'),('BB-25-09','CB0501',4,33.5,'TK_QL01'),('BB-25-09','CB0501',5,4.0,'TK_QL01'),('BB-25-09','CB0501',6,8.5,'TK_QL01'),
('BB-25-09','CB0503',1,8.5,'TK_QL01'),('BB-25-09','CB0503',2,17.0,'TK_QL01'),('BB-25-09','CB0503',3,12.5,'TK_QL01'),('BB-25-09','CB0503',4,33.5,'TK_QL01'),('BB-25-09','CB0503',5,4.0,'TK_QL01'),('BB-25-09','CB0503',6,8.5,'TK_QL01'),
-- BB-25-10 (Khá: TB = 75.00)
('BB-25-10','CB0504',1,7.5,'TK_QL01'),('BB-25-10','CB0504',2,15.0,'TK_QL01'),('BB-25-10','CB0504',3,11.5,'TK_QL01'),('BB-25-10','CB0504',4,30.0,'TK_QL01'),('BB-25-10','CB0504',5,3.5,'TK_QL01'),('BB-25-10','CB0504',6,7.5,'TK_QL01'),
('BB-25-10','CB0505',1,7.5,'TK_QL01'),('BB-25-10','CB0505',2,15.0,'TK_QL01'),('BB-25-10','CB0505',3,11.5,'TK_QL01'),('BB-25-10','CB0505',4,30.0,'TK_QL01'),('BB-25-10','CB0505',5,3.5,'TK_QL01'),('BB-25-10','CB0505',6,7.5,'TK_QL01'),
('BB-25-10','CB0502',1,7.5,'TK_QL01'),('BB-25-10','CB0502',2,15.0,'TK_QL01'),('BB-25-10','CB0502',3,11.5,'TK_QL01'),('BB-25-10','CB0502',4,30.0,'TK_QL01'),('BB-25-10','CB0502',5,3.5,'TK_QL01'),('BB-25-10','CB0502',6,7.5,'TK_QL01'),
('BB-25-10','CB0501',1,7.5,'TK_QL01'),('BB-25-10','CB0501',2,15.0,'TK_QL01'),('BB-25-10','CB0501',3,11.5,'TK_QL01'),('BB-25-10','CB0501',4,30.0,'TK_QL01'),('BB-25-10','CB0501',5,3.5,'TK_QL01'),('BB-25-10','CB0501',6,7.5,'TK_QL01'),
('BB-25-10','CB0503',1,7.5,'TK_QL01'),('BB-25-10','CB0503',2,15.0,'TK_QL01'),('BB-25-10','CB0503',3,11.5,'TK_QL01'),('BB-25-10','CB0503',4,30.0,'TK_QL01'),('BB-25-10','CB0503',5,3.5,'TK_QL01'),('BB-25-10','CB0503',6,7.5,'TK_QL01'),
-- BB-25-12 (Đạt: TB = 64.00)
('BB-25-12','CB0504',1,6.5,'TK_QL01'),('BB-25-12','CB0504',2,13.0,'TK_QL01'),('BB-25-12','CB0504',3,10.0,'TK_QL01'),('BB-25-12','CB0504',4,25.0,'TK_QL01'),('BB-25-12','CB0504',5,3.0,'TK_QL01'),('BB-25-12','CB0504',6,6.5,'TK_QL01'),
('BB-25-12','CB0505',1,6.5,'TK_QL01'),('BB-25-12','CB0505',2,13.0,'TK_QL01'),('BB-25-12','CB0505',3,10.0,'TK_QL01'),('BB-25-12','CB0505',4,25.0,'TK_QL01'),('BB-25-12','CB0505',5,3.0,'TK_QL01'),('BB-25-12','CB0505',6,6.5,'TK_QL01'),
('BB-25-12','CB0502',1,6.5,'TK_QL01'),('BB-25-12','CB0502',2,13.0,'TK_QL01'),('BB-25-12','CB0502',3,10.0,'TK_QL01'),('BB-25-12','CB0502',4,25.0,'TK_QL01'),('BB-25-12','CB0502',5,3.0,'TK_QL01'),('BB-25-12','CB0502',6,6.5,'TK_QL01'),
('BB-25-12','CB0501',1,6.5,'TK_QL01'),('BB-25-12','CB0501',2,13.0,'TK_QL01'),('BB-25-12','CB0501',3,10.0,'TK_QL01'),('BB-25-12','CB0501',4,25.0,'TK_QL01'),('BB-25-12','CB0501',5,3.0,'TK_QL01'),('BB-25-12','CB0501',6,6.5,'TK_QL01'),
('BB-25-12','CB0503',1,6.5,'TK_QL01'),('BB-25-12','CB0503',2,13.0,'TK_QL01'),('BB-25-12','CB0503',3,10.0,'TK_QL01'),('BB-25-12','CB0503',4,25.0,'TK_QL01'),('BB-25-12','CB0503',5,3.0,'TK_QL01'),('BB-25-12','CB0503',6,6.5,'TK_QL01'),
-- BB-25-04 (Nháp: 89, 89, 86, 89, 91)
('BB-25-04','CB0501',1,9.0,'TK_TB05'),('BB-25-04','CB0501',2,18.0,'TK_TB05'),('BB-25-04','CB0501',3,13.0,'TK_TB05'),('BB-25-04','CB0501',4,35.0,'TK_TB05'),('BB-25-04','CB0501',5,5.0,'TK_TB05'),('BB-25-04','CB0501',6,9.0,'TK_TB05'),
('BB-25-04','CB0502',1,9.0,'TK_TB05'),('BB-25-04','CB0502',2,17.0,'TK_TB05'),('BB-25-04','CB0502',3,14.0,'TK_TB05'),('BB-25-04','CB0502',4,36.0,'TK_TB05'),('BB-25-04','CB0502',5,4.0,'TK_TB05'),('BB-25-04','CB0502',6,9.0,'TK_TB05'),
('BB-25-04','CB0430',1,8.0,'TK_TB05'),('BB-25-04','CB0430',2,18.0,'TK_TB05'),('BB-25-04','CB0430',3,13.0,'TK_TB05'),('BB-25-04','CB0430',4,34.0,'TK_TB05'),('BB-25-04','CB0430',5,5.0,'TK_TB05'),('BB-25-04','CB0430',6,8.0,'TK_TB05'),
('BB-25-04','CB0503',1,9.0,'TK_TB05'),('BB-25-04','CB0503',2,18.0,'TK_TB05'),('BB-25-04','CB0503',3,13.0,'TK_TB05'),('BB-25-04','CB0503',4,35.0,'TK_TB05'),('BB-25-04','CB0503',5,5.0,'TK_TB05'),('BB-25-04','CB0503',6,9.0,'TK_TB05'),
('BB-25-04','CB0505',1,9.0,'TK_TB05'),('BB-25-04','CB0505',2,18.0,'TK_TB05'),('BB-25-04','CB0505',3,14.0,'TK_TB05'),('BB-25-04','CB0505',4,36.0,'TK_TB05'),('BB-25-04','CB0505',5,5.0,'TK_TB05'),('BB-25-04','CB0505',6,9.0,'TK_TB05');

-- 17. ĐỀ XUẤT KHEN THƯỞNG (đủ cả 4 nhánh R9: Đạt Bằng khen / Hạ bậc sang Giấy khen / Loại do kỷ luật / Loại do dưới Giỏi),
--     QUYẾT ĐỊNH KHEN THƯỞNG, ĐỀ CỬ DỰ GIẢI & CỘNG ĐIỂM CHO CẢ 2 NĂM HỌC
INSERT INTO DeXuatKhenThuong (MaNamHoc, MaDonViDeXuat, LoaiDoiTuong, MaDoiTuong, HinhThucDeXuat, DeNghiPhienToanThe, KetQuaRaSoatKyLuat, NguoiTao) VALUES
('2025-2026', 'V4',  N'Đề tài',  '2001',   N'Bằng khen', 1, N'Đạt',     'TK_TKV4'), -- Xuất sắc 92.40 -> Đạt Bằng khen
('2025-2026', 'K2',  N'Đề tài',  '2009',   N'Bằng khen', 0, N'Đạt',     'TK_QL01'), -- Giỏi 84.00 (sạch kỷ luật) đề xuất Bằng khen -> Máy R9 tự động hạ bậc xuống Giấy khen!
('2025-2026', 'K1',  N'Đề tài',  '2005',   N'Bằng khen', 0, N'Vi phạm', 'TK_QL01'), -- Có HV 20210308 vi phạm kỷ luật -> Máy R9 kết luận Loại!
('2025-2026', 'K2',  N'Đề tài',  '2010',   N'Giấy khen', 0, N'Đạt',     'TK_QL01'), -- Xếp loại Khá 75.00 (< 80) -> Máy R9 kết luận Loại!
('2025-2026', 'V4',  N'Cán bộ',  'CB0412', N'Bằng khen', 0, N'Đạt',     'TK_TKV4'),
('2025-2026', 'TD1', N'Tập thể', 'CNTT59C',N'Giấy khen', 0, N'Đạt',     'TK_TD01');

INSERT INTO QDKhenThuong (SoQD, NgayKy, NguoiKy, MaNamHoc, TepBanKy, NguoiTao) VALUES
(N'1120/QĐ-HVKTQS', '2025-05-15', N'Thiếu tướng Phan Văn Hùng', '2024-2025', N'scan/qd_kt_1120.pdf', 'TK_QL01'),
(N'2919/QĐ-HVKTQS', '2026-05-18', N'Thiếu tướng Phan Văn Hùng', '2025-2026', N'scan/qd_kt_2919.pdf', 'TK_QL01');

INSERT INTO KhenDeTai (SoQD, IdDeTai, HinhThuc, NguoiTao) VALUES
(N'1120/QĐ-HVKTQS', 1001, N'Bằng khen', 'TK_QL01'),
(N'2919/QĐ-HVKTQS', 2001, N'Bằng khen', 'TK_QL01'),
(N'2919/QĐ-HVKTQS', 2009, N'Giấy khen', 'TK_QL01');

INSERT INTO KhenCanBo (SoQD, MaCanBo, HinhThuc, NguoiTao) VALUES
(N'1120/QĐ-HVKTQS', 'CB0412', N'Bằng khen', 'TK_QL01'),
(N'2919/QĐ-HVKTQS', 'CB0412', N'Bằng khen', 'TK_QL01'),
(N'2919/QĐ-HVKTQS', 'CB0505', N'Giấy khen', 'TK_QL01');

INSERT INTO KhenTapThe (SoQD, MaDonVi, HinhThuc, NguoiTao) VALUES
(N'1120/QĐ-HVKTQS', 'V4',      N'Bằng khen', 'TK_QL01'),
(N'2919/QĐ-HVKTQS', 'V4',      N'Bằng khen', 'TK_QL01'),
(N'2919/QĐ-HVKTQS', 'CNTT59C', N'Giấy khen', 'TK_QL01');

-- Đề cử dự giải & Kết quả xét giải của cả năm 2024-2025 (1001) và 2025-2026 (2001)
INSERT INTO VanBanDeCu (SoVB, NgayKy, NguoiKy, MaGiai, TepBanKy, NguoiTao) VALUES
('680/VB-HVKTQS', '2025-06-01', N'Thiếu tướng Phan Văn Hùng', 'TTST', N'scan/vb_decu_680.pdf', 'TK_QL01'),
('712/VB-HVKTQS', '2026-05-25', N'Thiếu tướng Phan Văn Hùng', 'BGD',  N'scan/vb_decu_712.pdf', 'TK_QL01');

INSERT INTO CTDeCu (SoVB, IdDeTai, NguoiTao) VALUES
('680/VB-HVKTQS', 1001, 'TK_QL01'),
('712/VB-HVKTQS', 2001, 'TK_QL01');

INSERT INTO KetQuaGiai (SoVB, NgayBanHanh, NguoiTao) VALUES
(N'45/QĐ-BQP-TTST', '2025-10-15', 'TK_QL01'),
(N'88/QĐ-BGDĐT',    '2026-10-20', 'TK_QL01');

INSERT INTO CTKetQuaGiai (SoVB, IdDeTai, MaGiai, MucGiai, NguoiTao) VALUES
(N'45/QĐ-BQP-TTST', 1001, 'TTST', N'Nhì', 'TK_QL01'), -- Giải Nhì TTST = +2.0 điểm cộng
(N'88/QĐ-BGDĐT',    2001, 'BGD',  N'Ba',  'TK_QL01'); -- Giải Ba Bộ GD&ĐT = +2.0 điểm cộng

INSERT INTO QDCongDiem (SoQD, NgayKy, NgayXacNhan, MaDonVi, TepBanKy, NguoiTao) VALUES
(N'95/QĐ-V4',  '2025-11-05', '2025-11-08', 'V4', N'scan/qd_cd_95.pdf',  'TK_TKV4'),
(N'102/QĐ-V4', '2026-11-02', NULL,         'V4', N'scan/qd_cd_102.pdf', 'TK_TKV4'); -- Chờ Ban QLKHQS xác nhận gửi Phòng Đào tạo!

INSERT INTO DonCongDiem (SoDon, NgayNop, HocPhan, KetQuaKiemTra, MaHocVien, SoVBKetQua, IdDeTai, SoQDCongDiem, DiemCong, NguoiTao) VALUES
('DCD-25-01', '2025-10-25', N'An toàn mạng máy tính',      N'Đủ căn cứ', '20210012', N'45/QĐ-BQP-TTST', 1001, N'95/QĐ-V4',  2.0,  'TK_HV01'),
('DCD-25-02', '2025-11-12', N'Học máy và ứng dụng',        N'Đủ căn cứ', '20210045', N'45/QĐ-BQP-TTST', 1001, NULL,         NULL, 'TK_HV01'), -- Chờ Khoa lập QĐ cộng điểm
('DCD-26-01', '2026-10-28', N'Phát triển phần mềm an toàn',N'Đủ căn cứ', '20210102', N'88/QĐ-BGDĐT',    2001, N'102/QĐ-V4', 2.0,  'TK_QL01'); -- Đã có QĐ Khoa, chờ QLKHQS xác nhận!

-- 18. THÔNG BÁO & NHẬT KÝ MẪU BAN ĐẦU
INSERT INTO ThongBao (MaTaiKhoanNhan, TieuDe, NoiDung, DaDoc) VALUES
('TK_HV01', N'Đã tiếp nhận phiếu đăng ký PDK-25-07', N'Phiếu đăng ký đề tài trợ lý hỏi đáp quy chế đã gửi tới Tiểu đoàn 1 để xác nhận tiêu chuẩn học viên.', 0),
('TK_TD01', N'Có 01 phiếu đăng ký mới chờ xác nhận', N'Phiếu PDK-25-07 của học viên Nguyễn Hoàng Nam (Lớp CNTT59C) đang chờ xác nhận rèn luyện, kỷ luật.', 0),
('TK_TKV4', N'Có 01 phiếu đăng ký chờ Khoa tiếp nhận', N'Phiếu PDK-25-12 đã được Tiểu đoàn xác nhận, đề nghị Viện CNTT & TT tiếp nhận chuyên môn.', 0),
('TK_CB01', N'Đề tài 25.V4.03 dưới ngưỡng tiến độ đợt 1', N'Đề tài 25.V4.03 đạt 22% (< ngưỡng 30% đợt 1). Đề nghị cán bộ hướng dẫn đôn đốc nhóm học viên.', 0),
('TK_TB05', N'Nhắc hoàn thiện biên bản nghiệm thu BB-25-04', N'Đề tài 25.K11.03 tại Tiểu ban 05 đang ở trạng thái Nháp, đề nghị Thư ký đối chiếu điểm và chốt biên bản.', 0),
('TK_QL01', N'Có Quyết định cộng điểm 102/QĐ-V4 chờ xác nhận', N'Viện CNTT & TT vừa trình Quyết định cộng điểm 102/QĐ-V4, đề nghị Ban QLKHQS xác nhận chuyển Phòng Đào tạo.', 0);

INSERT INTO NhatKy (MaTaiKhoan, ThaoTac, TenBang, KhoaBanGhi, GiaTriCu, GiaTriMoi, MayTram) VALUES
('TK_QL01', N'INSERT', 'QDPheDuyet',      N'1920/QĐ-HVKTQS', NULL, N'{"SoQD":"1920/QĐ-HVKTQS","SoDeTai":10}', '10.10.1.15'),
('TK_HV01', N'INSERT', 'PhieuDangKy',     'PDK-25-07',       NULL, N'{"TrangThai":"Đã nộp","IdDeTai":2007}',  '10.10.15.42'),
('TK_QL01', N'INSERT', 'QDDieuChinh',     N'2105/QĐ-HVKTQS', NULL, N'{"SoQD":"2105/QĐ-HVKTQS","NoiDung":3}',  '10.10.1.15'),
('TK_TB05', N'INSERT', 'BienBanNghiemThu','BB-25-04',        NULL, N'{"TrangThai":"Nháp","IdDeTai":2004}',    '10.10.4.08'),
('TK_QL01', N'INSERT', 'QDKhenThuong',    N'2919/QĐ-HVKTQS', NULL, N'{"SoQD":"2919/QĐ-HVKTQS","NamHoc":"2025-2026"}', '10.10.1.15');
GO
