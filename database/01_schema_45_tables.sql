-- =============================================================================
-- HỆ THỐNG THÔNG TIN QUẢN LÝ ĐỀ TÀI NCKH CỦA HỌC VIÊN, SINH VIÊN
-- File 01: Khởi tạo CSDL QL_DeTai_NCKH gồm đầy đủ 45 bảng (36 bảng nghiệp vụ + 9 bảng kiểm soát)
-- Bám sát đặc tả mục 3.2.4 và mục 4.4.1 trong báo cáo Nhom13.docx
-- =============================================================================

USE master;
GO

IF DB_ID(N'QL_DeTai_NCKH') IS NOT NULL
BEGIN
    ALTER DATABASE QL_DeTai_NCKH SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE QL_DeTai_NCKH;
END
GO

CREATE DATABASE QL_DeTai_NCKH COLLATE Vietnamese_CI_AS;
GO

USE QL_DeTai_NCKH;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- =============================================================================
-- NHÓM A: 6 BẢNG DANH MỤC & THAM SỐ QUY ĐỊNH
-- =============================================================================

-- 1. Bảng DonVi – Đơn vị (khoa, viện, trung tâm, bộ môn, tiểu đoàn, đại đội, lớp)
CREATE TABLE DonVi (
    MaDonVi      VARCHAR(10)   NOT NULL PRIMARY KEY,
    TenDonVi     NVARCHAR(100) NOT NULL,
    LoaiDonVi    NVARCHAR(25)  NOT NULL,
    MaDonViCha   VARCHAR(10)   NULL,
    CONSTRAINT FK_DonVi_Cha FOREIGN KEY (MaDonViCha) REFERENCES DonVi(MaDonVi)
);

-- 4. Bảng NamHoc – Năm học (15 tham số quy định động, không viết cứng vào code)
CREATE TABLE NamHoc (
    MaNamHoc          VARCHAR(9)    NOT NULL PRIMARY KEY,
    NguongCTThuong    DECIMAL(4,2)  NOT NULL,
    NguongCTQT        DECIMAL(4,2)  NOT NULL,
    NguongTVThuong    DECIMAL(4,2)  NOT NULL,
    NguongTVQT        DECIMAL(4,2)  NOT NULL,
    SoDeTaiToiDaHV    INT           NOT NULL,
    SoChuTriToiDaHV   INT           NOT NULL,
    SoHVToiDa         INT           NOT NULL,
    SoCBHDToiDa       INT           NOT NULL,
    SoHDChinhToiDa    INT           NOT NULL,
    NguongTienDo1     INT           NOT NULL,
    NguongTienDo2     INT           NOT NULL,
    TyLeBangKhen      INT           NOT NULL,
    TyLeGiayKhen      INT           NOT NULL,
    VanBanCanCu       NVARCHAR(150) NOT NULL
);

-- 5. Bảng TieuChiDanhGia – Tiêu chí đánh giá nghiệm thu (6 tiêu chí, tổng 100 điểm)
CREATE TABLE TieuChiDanhGia (
    MaTieuChi    INT           NOT NULL PRIMARY KEY,
    TenTieuChi   NVARCHAR(150) NOT NULL,
    DiemToiDa    DECIMAL(4,1)  NOT NULL
);

-- 6. Bảng GiaiThuong – Giải thưởng KH&CN ngoài Học viện
CREATE TABLE GiaiThuong (
    MaGiai       VARCHAR(10)   NOT NULL PRIMARY KEY,
    TenGiai      NVARCHAR(150) NOT NULL,
    CoQuanXet    NVARCHAR(120) NOT NULL
);

-- 7. Bảng MucGiai – Mức giải và điểm cộng học phần tương ứng
CREATE TABLE MucGiai (
    MaGiai       VARCHAR(10)   NOT NULL,
    MucGiai      NVARCHAR(25)  NOT NULL,
    DiemCong     DECIMAL(3,1)  NOT NULL,
    CONSTRAINT PK_MucGiai PRIMARY KEY (MaGiai, MucGiai),
    CONSTRAINT FK_MucGiai_GiaiThuong FOREIGN KEY (MaGiai) REFERENCES GiaiThuong(MaGiai)
);

-- 8. Bảng MucThuong – Mức tiền thưởng theo năm học, đối tượng, hình thức khen
CREATE TABLE MucThuong (
    MaNamHoc      VARCHAR(9)    NOT NULL,
    LoaiDoiTuong  NVARCHAR(25)  NOT NULL,
    HinhThuc      NVARCHAR(25)  NOT NULL,
    MucTien       DECIMAL(12,0) NOT NULL,
    CONSTRAINT PK_MucThuong PRIMARY KEY (MaNamHoc, LoaiDoiTuong, HinhThuc),
    CONSTRAINT FK_MucThuong_NamHoc FOREIGN KEY (MaNamHoc) REFERENCES NamHoc(MaNamHoc)
);

-- =============================================================================
-- NHÓM B: 2 BẢNG NHÂN SỰ GỐC
-- =============================================================================

-- 2. Bảng HocVien – Học viên, sinh viên
CREATE TABLE HocVien (
    MaHocVien    VARCHAR(10)   NOT NULL PRIMARY KEY,
    HoTen        NVARCHAR(60)  NOT NULL,
    NgaySinh     DATE          NOT NULL,
    LoaiDaoTao   NVARCHAR(15)  NOT NULL, -- Học viên / Sinh viên
    HeDaoTao     NVARCHAR(15)  NOT NULL, -- Thường / Quốc tế
    MaDonVi      VARCHAR(10)   NOT NULL, -- Lớp của học viên
    CONSTRAINT FK_HocVien_DonVi FOREIGN KEY (MaDonVi) REFERENCES DonVi(MaDonVi)
);

-- 3. Bảng CanBo – Cán bộ hướng dẫn, giảng viên, trợ lý
CREATE TABLE CanBo (
    MaCanBo      VARCHAR(10)   NOT NULL PRIMARY KEY,
    HoTen        NVARCHAR(60)  NOT NULL,
    CapBac       NVARCHAR(25)  NULL,
    HocHam       NVARCHAR(25)  NULL,
    HocVi        NVARCHAR(25)  NULL,
    MaDonVi      VARCHAR(10)   NOT NULL, -- Bộ môn / Khoa / Đơn vị
    CONSTRAINT FK_CanBo_DonVi FOREIGN KEY (MaDonVi) REFERENCES DonVi(MaDonVi)
);

-- =============================================================================
-- NHÓM C: 9 BẢNG BẢO MẬT, KIỂM SOÁT & VẬN HÀNH BỔ SUNG (MỤC 4.4.1)
-- =============================================================================

-- 37. Bảng TaiKhoan – Tài khoản cá nhân
CREATE TABLE TaiKhoan (
    MaTaiKhoan         VARCHAR(15)   NOT NULL PRIMARY KEY,
    TenDangNhap        VARCHAR(50)   NOT NULL UNIQUE,
    MatKhauBam         NVARCHAR(255) NOT NULL,
    MaCanBo            VARCHAR(10)   NULL,
    MaHocVien          VARCHAR(10)   NULL,
    TrangThai          NVARCHAR(25)  NOT NULL DEFAULT N'Hoạt động',
    SoLanDangNhapSai   INT           NOT NULL DEFAULT 0,
    KhoaDenLuc         DATETIME2     NULL,
    NgayTao            DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    NgayDoiMatKhau     DATETIME2     NULL,
    CONSTRAINT FK_TaiKhoan_CanBo   FOREIGN KEY (MaCanBo)   REFERENCES CanBo(MaCanBo),
    CONSTRAINT FK_TaiKhoan_HocVien FOREIGN KEY (MaHocVien) REFERENCES HocVien(MaHocVien)
);

-- 38. Bảng VaiTro – 10 vai trò người dùng (mục 4.3)
CREATE TABLE VaiTro (
    MaVaiTro     VARCHAR(10)   NOT NULL PRIMARY KEY,
    TenVaiTro    NVARCHAR(100) NOT NULL
);

-- 39. Bảng TaiKhoanVaiTro – Cấp vai trò và phạm vi đơn vị
CREATE TABLE TaiKhoanVaiTro (
    MaTaiKhoan   VARCHAR(15)   NOT NULL,
    MaVaiTro     VARCHAR(10)   NOT NULL,
    MaDonVi      VARCHAR(10)   NOT NULL,
    NgayCap      DATE          NOT NULL DEFAULT CAST(SYSDATETIME() AS DATE),
    CONSTRAINT PK_TaiKhoanVaiTro PRIMARY KEY (MaTaiKhoan, MaVaiTro, MaDonVi),
    CONSTRAINT FK_TKVT_TaiKhoan FOREIGN KEY (MaTaiKhoan) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_TKVT_VaiTro   FOREIGN KEY (MaVaiTro)   REFERENCES VaiTro(MaVaiTro),
    CONSTRAINT FK_TKVT_DonVi    FOREIGN KEY (MaDonVi)    REFERENCES DonVi(MaDonVi)
);

-- 40. Bảng NhatKy – Nhật ký giao dịch bất biến (chỉ thêm, không sửa, không xóa)
CREATE TABLE NhatKy (
    SoNhatKy     BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ThoiGian     DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    MaTaiKhoan   VARCHAR(15)   NULL,
    ThaoTac      NVARCHAR(40)  NOT NULL,
    TenBang      VARCHAR(50)   NOT NULL,
    KhoaBanGhi   NVARCHAR(100) NULL,
    GiaTriCu     NVARCHAR(MAX) NULL,
    GiaTriMoi    NVARCHAR(MAX) NULL,
    MayTram      VARCHAR(80)   NULL,
    CONSTRAINT FK_NhatKy_TaiKhoan FOREIGN KEY (MaTaiKhoan) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 41. Bảng MocChot – Khóa dữ liệu theo mốc và lưu vết mở khóa có lý do
CREATE TABLE MocChot (
    MaNamHoc       VARCHAR(9)    NOT NULL,
    LoaiMoc        VARCHAR(30)   NOT NULL,
    ThoiDiemChot   DATETIME2     NULL,
    MaTaiKhoan     VARCHAR(15)   NULL,
    TrangThai      NVARCHAR(25)  NOT NULL DEFAULT N'Mở', -- Đã khóa / Mở
    LyDoMoKhoa     NVARCHAR(500) NULL,
    NguoiMoKhoa    VARCHAR(15)   NULL,
    ThoiDiemMoKhoa DATETIME2     NULL,
    CONSTRAINT PK_MocChot PRIMARY KEY (MaNamHoc, LoaiMoc),
    CONSTRAINT FK_MocChot_NamHoc  FOREIGN KEY (MaNamHoc)    REFERENCES NamHoc(MaNamHoc),
    CONSTRAINT FK_MocChot_NguoiChot FOREIGN KEY (MaTaiKhoan) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_MocChot_NguoiMo   FOREIGN KEY (NguoiMoKhoa) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 42. Bảng HoSoHocTap – Điểm TBC, nợ môn, lưu ban, kỷ luật theo năm học
CREATE TABLE HoSoHocTap (
    MaNamHoc          VARCHAR(9)   NOT NULL,
    MaHocVien         VARCHAR(10)  NOT NULL,
    DiemTBC           DECIMAL(4,2) NOT NULL,
    NoMon             BIT          NOT NULL DEFAULT 0,
    LuuBan            BIT          NOT NULL DEFAULT 0,
    ViPhamKyLuat      BIT          NOT NULL DEFAULT 0,
    HoanThanhNhiemVu  BIT          NOT NULL DEFAULT 1,
    NgayCapNhat       DATE         NOT NULL DEFAULT CAST(SYSDATETIME() AS DATE),
    CONSTRAINT PK_HoSoHocTap PRIMARY KEY (MaNamHoc, MaHocVien),
    CONSTRAINT FK_HSHT_NamHoc  FOREIGN KEY (MaNamHoc)  REFERENCES NamHoc(MaNamHoc),
    CONSTRAINT FK_HSHT_HocVien FOREIGN KEY (MaHocVien) REFERENCES HocVien(MaHocVien)
);

-- 43. Bảng DeXuatKhenThuong – Đề xuất khen thưởng của khoa/đơn vị (phục vụ bảng so sánh DSS mục 4.6.2)
CREATE TABLE DeXuatKhenThuong (
    MaDeXuat            INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    MaNamHoc            VARCHAR(9)    NOT NULL,
    MaDonViDeXuat       VARCHAR(10)   NOT NULL,
    LoaiDoiTuong        NVARCHAR(25)  NOT NULL, -- Đề tài / Cán bộ / Tập thể
    MaDoiTuong          NVARCHAR(25)   NOT NULL, -- IdDeTai hoặc MaCanBo hoặc MaDonVi
    HinhThucDeXuat      NVARCHAR(25)  NOT NULL, -- Bằng khen / Giấy khen
    DeNghiPhienToanThe  BIT           NOT NULL DEFAULT 0,
    KetQuaRaSoatKyLuat  NVARCHAR(30)  NULL,     -- Đạt / Vi phạm
    LyDoChenhLech       NVARCHAR(500) NULL,
    NguoiTao            VARCHAR(15)   NULL,
    NgayTao             DATETIME2     NULL DEFAULT SYSDATETIME(),
    NguoiSua            VARCHAR(15)   NULL,
    ThoiGianSua         DATETIME2     NULL,
    CONSTRAINT FK_DXKT_NamHoc   FOREIGN KEY (MaNamHoc)      REFERENCES NamHoc(MaNamHoc),
    CONSTRAINT FK_DXKT_DonVi    FOREIGN KEY (MaDonViDeXuat) REFERENCES DonVi(MaDonVi),
    CONSTRAINT FK_DXKT_NguoiTao FOREIGN KEY (NguoiTao)      REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_DXKT_NguoiSua FOREIGN KEY (NguoiSua)      REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 44. Bảng QuanSoDonVi – Quân số đơn vị theo năm học (tính tỷ lệ % tham gia NCKH theo QĐ 3217)
CREATE TABLE QuanSoDonVi (
    MaNamHoc     VARCHAR(9)  NOT NULL,
    MaDonVi      VARCHAR(10) NOT NULL,
    QuanSo       INT         NOT NULL,
    CONSTRAINT PK_QuanSoDonVi PRIMARY KEY (MaNamHoc, MaDonVi),
    CONSTRAINT FK_QSDV_NamHoc FOREIGN KEY (MaNamHoc) REFERENCES NamHoc(MaNamHoc),
    CONSTRAINT FK_QSDV_DonVi  FOREIGN KEY (MaDonVi)  REFERENCES DonVi(MaDonVi)
);

-- 45. Bảng ThongBao – Thông báo nội bộ gửi học viên, cán bộ hướng dẫn và trợ lý
CREATE TABLE ThongBao (
    MaThongBao      INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    MaTaiKhoanNhan  VARCHAR(15)    NOT NULL,
    TieuDe          NVARCHAR(200)  NOT NULL,
    NoiDung         NVARCHAR(1000) NOT NULL,
    ThoiGianGui     DATETIME2      NOT NULL DEFAULT SYSDATETIME(),
    DaDoc           BIT            NOT NULL DEFAULT 0,
    CONSTRAINT FK_ThongBao_TaiKhoan FOREIGN KEY (MaTaiKhoanNhan) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- =============================================================================
-- NHÓM D: 28 BẢNG GIAO DỊCH NGHIỆP VỤ (ĐẦY ĐỦ 4 CỘT KIỂM TOÁN & TRẠNG THÁI MỤC 4.4.1)
-- =============================================================================

-- 9. Bảng PhieuDeXuat – Phiếu đề xuất đề tài
CREATE TABLE PhieuDeXuat (
    SoPhieuDX     VARCHAR(15)  NOT NULL PRIMARY KEY,
    NgayDeXuat    DATE         NOT NULL,
    MaCanBo       VARCHAR(10)  NOT NULL,
    NguoiTao      VARCHAR(15)  NULL,
    NgayTao       DATETIME2    NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)  NULL,
    ThoiGianSua   DATETIME2    NULL,
    CONSTRAINT FK_PhieuDeXuat_CanBo    FOREIGN KEY (MaCanBo)  REFERENCES CanBo(MaCanBo),
    CONSTRAINT FK_PhieuDeXuat_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_PhieuDeXuat_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 10. Bảng QDPheDuyet – Quyết định phê duyệt danh mục đề tài
CREATE TABLE QDPheDuyet (
    SoQD          NVARCHAR(25)   NOT NULL PRIMARY KEY,
    NgayKy        DATE          NOT NULL,
    NguoiKy       NVARCHAR(60)  NOT NULL,
    TepBanKy      NVARCHAR(250) NULL,
    NguoiTao      VARCHAR(15)   NULL,
    NgayTao       DATETIME2     NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)   NULL,
    ThoiGianSua   DATETIME2     NULL,
    CONSTRAINT FK_QDPheDuyet_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_QDPheDuyet_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 11. Bảng QDThanhLapTieuBan – Quyết định thành lập tiểu ban nghiệm thu
CREATE TABLE QDThanhLapTieuBan (
    SoQD          NVARCHAR(25)   NOT NULL PRIMARY KEY,
    NgayKy        DATE          NOT NULL,
    NguoiKy       NVARCHAR(60)  NOT NULL,
    TepBanKy      NVARCHAR(250) NULL,
    NguoiTao      VARCHAR(15)   NULL,
    NgayTao       DATETIME2     NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)   NULL,
    ThoiGianSua   DATETIME2     NULL,
    CONSTRAINT FK_QDTLTB_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_QDTLTB_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 12. Bảng TieuBan – Tiểu ban nghiệm thu
CREATE TABLE TieuBan (
    MaTieuBan     VARCHAR(15)   NOT NULL PRIMARY KEY,
    SoTieuBan     INT           NOT NULL,
    LinhVuc       NVARCHAR(80)  NOT NULL,
    ThoiGian      DATE          NOT NULL,
    DiaDiem       NVARCHAR(80)  NOT NULL,
    SoQD          NVARCHAR(25)   NULL,
    NguoiTao      VARCHAR(15)   NULL,
    NgayTao       DATETIME2     NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)   NULL,
    ThoiGianSua   DATETIME2     NULL,
    CONSTRAINT FK_TieuBan_QD       FOREIGN KEY (SoQD)     REFERENCES QDThanhLapTieuBan(SoQD),
    CONSTRAINT FK_TieuBan_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_TieuBan_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 13. Bảng DeTai – Đề tài NCKH
CREATE TABLE DeTai (
    IdDeTai         INT            NOT NULL PRIMARY KEY,
    MaDeTai         VARCHAR(15)    NULL, -- Cấp dạng YY.ĐơnVị.STT khi phê duyệt
    TenDeTai        NVARCHAR(250)  NOT NULL,
    LinhVuc         NVARCHAR(60)   NOT NULL,
    MucTieu         NVARCHAR(500)  NOT NULL,
    NoiDung         NVARCHAR(1000) NOT NULL,
    SanPhamDuKien   NVARCHAR(250)  NOT NULL,
    YeuCauHocVien   NVARCHAR(250)  NULL,
    TrangThai       NVARCHAR(25)   NOT NULL, -- Đề xuất / Đăng ký / Đang thực hiện / Dừng / Đã nghiệm thu
    PhienToanThe    BIT            NOT NULL DEFAULT 0,
    MaNamHoc        VARCHAR(9)     NOT NULL,
    MaDonVi         VARCHAR(10)    NOT NULL, -- Khoa/Viện/Trung tâm chủ trì
    SoPhieuDX       VARCHAR(15)    NULL,
    SoQDPheDuyet    NVARCHAR(25)    NULL,
    MaTieuBan       VARCHAR(15)    NULL,
    MucDoMat        NVARCHAR(25)   NOT NULL DEFAULT N'Thường', -- Thường / Hạn chế / Mật
    KetQuaXetChon   NVARCHAR(25)   NULL DEFAULT N'Chờ xét',    -- Chờ xét / Đạt / Không chọn
    NguoiTao        VARCHAR(15)    NULL,
    NgayTao         DATETIME2      NULL DEFAULT SYSDATETIME(),
    NguoiSua        VARCHAR(15)    NULL,
    ThoiGianSua     DATETIME2      NULL,
    CONSTRAINT FK_DeTai_NamHoc     FOREIGN KEY (MaNamHoc)     REFERENCES NamHoc(MaNamHoc),
    CONSTRAINT FK_DeTai_DonVi      FOREIGN KEY (MaDonVi)      REFERENCES DonVi(MaDonVi),
    CONSTRAINT FK_DeTai_PhieuDX    FOREIGN KEY (SoPhieuDX)    REFERENCES PhieuDeXuat(SoPhieuDX),
    CONSTRAINT FK_DeTai_QDPheDuyet FOREIGN KEY (SoQDPheDuyet) REFERENCES QDPheDuyet(SoQD),
    CONSTRAINT FK_DeTai_TieuBan    FOREIGN KEY (MaTieuBan)    REFERENCES TieuBan(MaTieuBan),
    CONSTRAINT FK_DeTai_NguoiTao   FOREIGN KEY (NguoiTao)     REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_DeTai_NguoiSua   FOREIGN KEY (NguoiSua)     REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 14. Bảng ThanhVienDeTai – Học viên thực hiện đề tài (hiện hành)
CREATE TABLE ThanhVienDeTai (
    IdDeTai       INT          NOT NULL,
    MaHocVien     VARCHAR(10)  NOT NULL,
    VaiTro        NVARCHAR(15) NOT NULL, -- Chủ trì / Thành viên
    NgayBatDau    DATE         NOT NULL,
    NgayKetThuc   DATE         NULL,
    NguoiTao      VARCHAR(15)  NULL,
    NgayTao       DATETIME2    NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)  NULL,
    ThoiGianSua   DATETIME2    NULL,
    CONSTRAINT PK_ThanhVienDeTai PRIMARY KEY (IdDeTai, MaHocVien),
    CONSTRAINT FK_TVDT_DeTai    FOREIGN KEY (IdDeTai)   REFERENCES DeTai(IdDeTai),
    CONSTRAINT FK_TVDT_HocVien  FOREIGN KEY (MaHocVien) REFERENCES HocVien(MaHocVien),
    CONSTRAINT FK_TVDT_NguoiTao FOREIGN KEY (NguoiTao)  REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_TVDT_NguoiSua FOREIGN KEY (NguoiSua)  REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 15. Bảng HuongDanDeTai – Cán bộ hướng dẫn đề tài (hiện hành)
CREATE TABLE HuongDanDeTai (
    IdDeTai       INT          NOT NULL,
    MaCanBo       VARCHAR(10)  NOT NULL,
    LoaiHuongDan  NVARCHAR(10) NOT NULL, -- Chính / Phụ
    NgayBatDau    DATE         NOT NULL,
    NgayKetThuc   DATE         NULL,
    NguoiTao      VARCHAR(15)  NULL,
    NgayTao       DATETIME2    NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)  NULL,
    ThoiGianSua   DATETIME2    NULL,
    CONSTRAINT PK_HuongDanDeTai PRIMARY KEY (IdDeTai, MaCanBo),
    CONSTRAINT FK_HDDT_DeTai    FOREIGN KEY (IdDeTai)  REFERENCES DeTai(IdDeTai),
    CONSTRAINT FK_HDDT_CanBo    FOREIGN KEY (MaCanBo)  REFERENCES CanBo(MaCanBo),
    CONSTRAINT FK_HDDT_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_HDDT_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 16. Bảng PhieuDangKy – Phiếu đăng ký đề tài
CREATE TABLE PhieuDangKy (
    SoPhieuDK      VARCHAR(15)   NOT NULL PRIMARY KEY,
    NgayDangKy     DATE          NOT NULL,
    KetQuaKiemTra  NVARCHAR(35)  NOT NULL, -- Đạt / Không đạt tiêu chuẩn / Vượt định mức
    IdDeTai        INT           NOT NULL,
    TrangThai      NVARCHAR(30)  NOT NULL DEFAULT N'Nháp', -- Nháp / Đã nộp / Đơn vị xác nhận / Khoa nhận / Đã duyệt / Bị trả lại
    LyDoTraLai     NVARCHAR(500) NULL,
    NguoiTao       VARCHAR(15)   NULL,
    NgayTao        DATETIME2     NULL DEFAULT SYSDATETIME(),
    NguoiSua       VARCHAR(15)   NULL,
    ThoiGianSua    DATETIME2     NULL,
    CONSTRAINT FK_PhieuDangKy_DeTai    FOREIGN KEY (IdDeTai)  REFERENCES DeTai(IdDeTai),
    CONSTRAINT FK_PhieuDangKy_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_PhieuDangKy_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 17. Bảng CTPhieuDangKy – Học viên ghi trên phiếu đăng ký (hồ sơ lúc nộp)
CREATE TABLE CTPhieuDangKy (
    SoPhieuDK     VARCHAR(15)  NOT NULL,
    MaHocVien     VARCHAR(10)  NOT NULL,
    VaiTro        NVARCHAR(15) NOT NULL, -- Chủ trì / Thành viên
    DiemTBC       DECIMAL(4,2) NOT NULL,
    NoMon         BIT          NOT NULL DEFAULT 0,
    LuuBan        BIT          NOT NULL DEFAULT 0,
    NguoiTao      VARCHAR(15)  NULL,
    NgayTao       DATETIME2    NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)  NULL,
    ThoiGianSua   DATETIME2    NULL,
    CONSTRAINT PK_CTPhieuDangKy PRIMARY KEY (SoPhieuDK, MaHocVien),
    CONSTRAINT FK_CTPDK_PhieuDK  FOREIGN KEY (SoPhieuDK) REFERENCES PhieuDangKy(SoPhieuDK) ON DELETE CASCADE,
    CONSTRAINT FK_CTPDK_HocVien  FOREIGN KEY (MaHocVien) REFERENCES HocVien(MaHocVien),
    CONSTRAINT FK_CTPDK_NguoiTao FOREIGN KEY (NguoiTao)  REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_CTPDK_NguoiSua FOREIGN KEY (NguoiSua)  REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 18. Bảng HuongDanDangKy – Cán bộ hướng dẫn ghi trên phiếu đăng ký
CREATE TABLE HuongDanDangKy (
    SoPhieuDK     VARCHAR(15)  NOT NULL,
    MaCanBo       VARCHAR(10)  NOT NULL,
    LoaiHuongDan  NVARCHAR(10) NOT NULL, -- Chính / Phụ
    NguoiTao      VARCHAR(15)  NULL,
    NgayTao       DATETIME2    NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)  NULL,
    ThoiGianSua   DATETIME2    NULL,
    CONSTRAINT PK_HuongDanDangKy PRIMARY KEY (SoPhieuDK, MaCanBo),
    CONSTRAINT FK_HDDK_PhieuDK  FOREIGN KEY (SoPhieuDK) REFERENCES PhieuDangKy(SoPhieuDK) ON DELETE CASCADE,
    CONSTRAINT FK_HDDK_CanBo    FOREIGN KEY (MaCanBo)   REFERENCES CanBo(MaCanBo),
    CONSTRAINT FK_HDDK_NguoiTao FOREIGN KEY (NguoiTao)  REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_HDDK_NguoiSua FOREIGN KEY (NguoiSua)  REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 19. Bảng PhieuTienDo – Phiếu báo cáo tiến độ đợt 1, đợt 2
CREATE TABLE PhieuTienDo (
    SoPhieuTD          VARCHAR(15)    NOT NULL PRIMARY KEY,
    Dot                INT            NOT NULL, -- 1 hoặc 2
    NgayNop            DATE           NOT NULL,
    NoiDungDaLam       NVARCHAR(1000) NOT NULL,
    KeHoachTiep        NVARCHAR(500)  NOT NULL,
    PhanTramKhoiLuong  INT            NOT NULL,
    NhanXetCBHD        NVARCHAR(500)  NULL,
    DeNghiDieuChinh    NVARCHAR(500)  NULL,
    KetQuaKiemTra      NVARCHAR(30)   NOT NULL, -- Đạt ngưỡng / Dưới ngưỡng
    IdDeTai            INT            NOT NULL,
    DaXacNhanCBHD      BIT            NOT NULL DEFAULT 0,
    NgayXacNhanCBHD    DATETIME2      NULL,
    NguoiTao           VARCHAR(15)    NULL,
    NgayTao            DATETIME2      NULL DEFAULT SYSDATETIME(),
    NguoiSua           VARCHAR(15)    NULL,
    ThoiGianSua        DATETIME2      NULL,
    CONSTRAINT FK_PhieuTienDo_DeTai    FOREIGN KEY (IdDeTai)  REFERENCES DeTai(IdDeTai),
    CONSTRAINT FK_PhieuTienDo_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_PhieuTienDo_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 20. Bảng QDDieuChinh – Quyết định điều chỉnh đề tài
CREATE TABLE QDDieuChinh (
    SoQD          NVARCHAR(25)   NOT NULL PRIMARY KEY,
    NgayKy        DATE          NOT NULL,
    NguoiKy       NVARCHAR(60)  NOT NULL,
    TepBanKy      NVARCHAR(250) NULL,
    NguoiTao      VARCHAR(15)   NULL,
    NgayTao       DATETIME2     NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)   NULL,
    ThoiGianSua   DATETIME2     NULL,
    CONSTRAINT FK_QDDieuChinh_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_QDDieuChinh_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 21. Bảng CTDieuChinh – Chi tiết điều chỉnh đề tài
CREATE TABLE CTDieuChinh (
    SoQD           NVARCHAR(25)   NOT NULL,
    IdDeTai        INT           NOT NULL,
    LoaiDieuChinh  NVARCHAR(35)  NOT NULL, -- Dừng / Đổi tên, nội dung / Đổi thành viên / Đổi CBHD / Mở bổ sung / Sửa chính tả
    NoiDungCu      NVARCHAR(500) NULL,
    NoiDungMoi     NVARCHAR(500) NOT NULL,
    NguoiTao       VARCHAR(15)   NULL,
    NgayTao        DATETIME2     NULL DEFAULT SYSDATETIME(),
    NguoiSua       VARCHAR(15)   NULL,
    ThoiGianSua    DATETIME2     NULL,
    CONSTRAINT PK_CTDieuChinh PRIMARY KEY (SoQD, IdDeTai, LoaiDieuChinh),
    CONSTRAINT FK_CTDC_QD       FOREIGN KEY (SoQD)     REFERENCES QDDieuChinh(SoQD),
    CONSTRAINT FK_CTDC_DeTai    FOREIGN KEY (IdDeTai)  REFERENCES DeTai(IdDeTai),
    CONSTRAINT FK_CTDC_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_CTDC_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 22. Bảng BaoCaoTongKet – Báo cáo tổng kết và tóm tắt đề tài
CREATE TABLE BaoCaoTongKet (
    SoBaoCao         VARCHAR(15)    NOT NULL PRIMARY KEY,
    NgayNop          DATE           NOT NULL,
    SoTrang          INT            NOT NULL,
    TepBaoCao        NVARCHAR(250)  NOT NULL,
    TomTat           NVARCHAR(1000) NOT NULL,
    IdDeTai          INT            NOT NULL UNIQUE,
    MaKiemTra        VARCHAR(64)    NULL, -- SHA-256 kiểm tra toàn vẹn tệp
    DaXacNhanCBHD    BIT            NOT NULL DEFAULT 0,
    NgayXacNhanCBHD  DATETIME2      NULL,
    NguoiTao         VARCHAR(15)    NULL,
    NgayTao          DATETIME2      NULL DEFAULT SYSDATETIME(),
    NguoiSua         VARCHAR(15)    NULL,
    ThoiGianSua      DATETIME2      NULL,
    CONSTRAINT FK_BCTK_DeTai    FOREIGN KEY (IdDeTai)  REFERENCES DeTai(IdDeTai),
    CONSTRAINT FK_BCTK_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_BCTK_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 23. Bảng SanPham – Sản phẩm khoa học, công bố đi kèm báo cáo tổng kết
CREATE TABLE SanPham (
    SoBaoCao      VARCHAR(15)   NOT NULL,
    STT           INT           NOT NULL,
    LoaiSanPham   NVARCHAR(40)  NOT NULL,
    MoTa          NVARCHAR(250) NOT NULL,
    NguoiTao      VARCHAR(15)   NULL,
    NgayTao       DATETIME2     NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)   NULL,
    ThoiGianSua   DATETIME2     NULL,
    CONSTRAINT PK_SanPham PRIMARY KEY (SoBaoCao, STT),
    CONSTRAINT FK_SanPham_BCTK     FOREIGN KEY (SoBaoCao) REFERENCES BaoCaoTongKet(SoBaoCao) ON DELETE CASCADE,
    CONSTRAINT FK_SanPham_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_SanPham_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 24. Bảng ThanhVienTieuBan – Thành viên tiểu ban nghiệm thu (5 người/tiểu ban)
CREATE TABLE ThanhVienTieuBan (
    MaTieuBan     VARCHAR(15)  NOT NULL,
    MaCanBo       VARCHAR(10)  NOT NULL,
    ChucDanh      NVARCHAR(25) NOT NULL, -- Trưởng tiểu ban / Phó tiểu ban / Thư ký / Ủy viên
    NguoiTao      VARCHAR(15)  NULL,
    NgayTao       DATETIME2    NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)  NULL,
    ThoiGianSua   DATETIME2    NULL,
    CONSTRAINT PK_ThanhVienTieuBan PRIMARY KEY (MaTieuBan, MaCanBo),
    CONSTRAINT FK_TVTB_TieuBan  FOREIGN KEY (MaTieuBan) REFERENCES TieuBan(MaTieuBan) ON DELETE CASCADE,
    CONSTRAINT FK_TVTB_CanBo    FOREIGN KEY (MaCanBo)   REFERENCES CanBo(MaCanBo),
    CONSTRAINT FK_TVTB_NguoiTao FOREIGN KEY (NguoiTao)  REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_TVTB_NguoiSua FOREIGN KEY (NguoiSua)  REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 25. Bảng BienBanNghiemThu – Biên bản nghiệm thu đề tài
CREATE TABLE BienBanNghiemThu (
    SoBienBan       VARCHAR(15)    NOT NULL PRIMARY KEY,
    NgayHop         DATE           NOT NULL,
    KetLuan         NVARCHAR(1000) NULL,
    DeNghiKhen      BIT            NOT NULL DEFAULT 0,
    IdDeTai         INT            NOT NULL UNIQUE,
    DiemTrungBinh   DECIMAL(5,2)   NULL,
    XepLoai         NVARCHAR(25)   NULL,
    TrangThai       NVARCHAR(25)   NOT NULL DEFAULT N'Nháp', -- Nháp / Đã in / Đã chốt
    TepBanKy        NVARCHAR(250)  NULL,
    NguoiTao        VARCHAR(15)    NULL,
    NgayTao         DATETIME2      NULL DEFAULT SYSDATETIME(),
    NguoiSua        VARCHAR(15)    NULL,
    ThoiGianSua     DATETIME2      NULL,
    CONSTRAINT FK_BBNT_DeTai    FOREIGN KEY (IdDeTai)  REFERENCES DeTai(IdDeTai),
    CONSTRAINT FK_BBNT_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_BBNT_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 26. Bảng PhieuDanhGia – Điểm chấm từng tiêu chí của từng thành viên tiểu ban
CREATE TABLE PhieuDanhGia (
    SoBienBan     VARCHAR(15)  NOT NULL,
    MaCanBo       VARCHAR(10)  NOT NULL,
    MaTieuChi     INT          NOT NULL,
    Diem          DECIMAL(4,1) NOT NULL,
    NguoiTao      VARCHAR(15)  NULL,
    NgayTao       DATETIME2    NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)  NULL,
    ThoiGianSua   DATETIME2    NULL,
    CONSTRAINT PK_PhieuDanhGia PRIMARY KEY (SoBienBan, MaCanBo, MaTieuChi),
    CONSTRAINT FK_PDG_BienBan  FOREIGN KEY (SoBienBan) REFERENCES BienBanNghiemThu(SoBienBan) ON DELETE CASCADE,
    CONSTRAINT FK_PDG_CanBo    FOREIGN KEY (MaCanBo)   REFERENCES CanBo(MaCanBo),
    CONSTRAINT FK_PDG_TieuChi  FOREIGN KEY (MaTieuChi) REFERENCES TieuChiDanhGia(MaTieuChi),
    CONSTRAINT FK_PDG_NguoiTao FOREIGN KEY (NguoiTao)  REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_PDG_NguoiSua FOREIGN KEY (NguoiSua)  REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 27. Bảng QDKhenThuong – Quyết định khen thưởng NCKH năm học
CREATE TABLE QDKhenThuong (
    SoQD          NVARCHAR(25)   NOT NULL PRIMARY KEY,
    NgayKy        DATE          NOT NULL,
    NguoiKy       NVARCHAR(60)  NOT NULL,
    MaNamHoc      VARCHAR(9)    NOT NULL,
    TepBanKy      NVARCHAR(250) NULL,
    NguoiTao      VARCHAR(15)   NULL,
    NgayTao       DATETIME2     NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)   NULL,
    ThoiGianSua   DATETIME2     NULL,
    CONSTRAINT FK_QDKT_NamHoc   FOREIGN KEY (MaNamHoc) REFERENCES NamHoc(MaNamHoc),
    CONSTRAINT FK_QDKT_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_QDKT_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 28. Bảng KhenDeTai – Đề tài được khen thưởng
CREATE TABLE KhenDeTai (
    SoQD          NVARCHAR(25)  NOT NULL,
    IdDeTai       INT          NOT NULL,
    HinhThuc      NVARCHAR(25) NOT NULL, -- Bằng khen / Giấy khen
    NguoiTao      VARCHAR(15)  NULL,
    NgayTao       DATETIME2    NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)  NULL,
    ThoiGianSua   DATETIME2    NULL,
    CONSTRAINT PK_KhenDeTai PRIMARY KEY (SoQD, IdDeTai),
    CONSTRAINT FK_KhenDT_QD       FOREIGN KEY (SoQD)     REFERENCES QDKhenThuong(SoQD),
    CONSTRAINT FK_KhenDT_DeTai    FOREIGN KEY (IdDeTai)  REFERENCES DeTai(IdDeTai),
    CONSTRAINT FK_KhenDT_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_KhenDT_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 29. Bảng KhenCanBo – Cán bộ hướng dẫn được khen thưởng
CREATE TABLE KhenCanBo (
    SoQD          NVARCHAR(25)  NOT NULL,
    MaCanBo       VARCHAR(10)  NOT NULL,
    HinhThuc      NVARCHAR(25) NOT NULL, -- Bằng khen / Giấy khen
    NguoiTao      VARCHAR(15)  NULL,
    NgayTao       DATETIME2    NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)  NULL,
    ThoiGianSua   DATETIME2    NULL,
    CONSTRAINT PK_KhenCanBo PRIMARY KEY (SoQD, MaCanBo),
    CONSTRAINT FK_KhenCB_QD       FOREIGN KEY (SoQD)     REFERENCES QDKhenThuong(SoQD),
    CONSTRAINT FK_KhenCB_CanBo    FOREIGN KEY (MaCanBo)  REFERENCES CanBo(MaCanBo),
    CONSTRAINT FK_KhenCB_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_KhenCB_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 30. Bảng KhenTapThe – Tập thể (khoa, bộ môn, tiểu đoàn, đại đội, lớp) được khen thưởng
CREATE TABLE KhenTapThe (
    SoQD          NVARCHAR(25)  NOT NULL,
    MaDonVi       VARCHAR(10)  NOT NULL,
    HinhThuc      NVARCHAR(25) NOT NULL, -- Bằng khen / Giấy khen
    NguoiTao      VARCHAR(15)  NULL,
    NgayTao       DATETIME2    NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)  NULL,
    ThoiGianSua   DATETIME2    NULL,
    CONSTRAINT PK_KhenTapThe PRIMARY KEY (SoQD, MaDonVi),
    CONSTRAINT FK_KhenTT_QD       FOREIGN KEY (SoQD)     REFERENCES QDKhenThuong(SoQD),
    CONSTRAINT FK_KhenTT_DonVi    FOREIGN KEY (MaDonVi)  REFERENCES DonVi(MaDonVi),
    CONSTRAINT FK_KhenTT_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_KhenTT_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 31. Bảng VanBanDeCu – Văn bản đề cử đề tài tham dự giải thưởng ngoài Học viện
CREATE TABLE VanBanDeCu (
    SoVB          NVARCHAR(25)   NOT NULL PRIMARY KEY,
    NgayKy        DATE          NOT NULL,
    NguoiKy       NVARCHAR(60)  NOT NULL,
    MaGiai        VARCHAR(10)   NOT NULL,
    TepBanKy      NVARCHAR(250) NULL,
    NguoiTao      VARCHAR(15)   NULL,
    NgayTao       DATETIME2     NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)   NULL,
    ThoiGianSua   DATETIME2     NULL,
    CONSTRAINT FK_VBDC_Giai     FOREIGN KEY (MaGiai)   REFERENCES GiaiThuong(MaGiai),
    CONSTRAINT FK_VBDC_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_VBDC_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 32. Bảng CTDeCu – Danh sách đề tài trong văn bản đề cử
CREATE TABLE CTDeCu (
    SoVB          NVARCHAR(25) NOT NULL,
    IdDeTai       INT         NOT NULL,
    NguoiTao      VARCHAR(15) NULL,
    NgayTao       DATETIME2   NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15) NULL,
    ThoiGianSua   DATETIME2   NULL,
    CONSTRAINT PK_CTDeCu PRIMARY KEY (SoVB, IdDeTai),
    CONSTRAINT FK_CTDCu_VB       FOREIGN KEY (SoVB)     REFERENCES VanBanDeCu(SoVB),
    CONSTRAINT FK_CTDCu_DeTai    FOREIGN KEY (IdDeTai)  REFERENCES DeTai(IdDeTai),
    CONSTRAINT FK_CTDCu_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_CTDCu_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 33. Bảng KetQuaGiai – Văn bản kết quả xét giải nhận từ cơ quan ngoài
CREATE TABLE KetQuaGiai (
    SoVB          NVARCHAR(25) NOT NULL PRIMARY KEY,
    NgayBanHanh   DATE        NOT NULL,
    NguoiTao      VARCHAR(15) NULL,
    NgayTao       DATETIME2   NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15) NULL,
    ThoiGianSua   DATETIME2   NULL,
    CONSTRAINT FK_KQG_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_KQG_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 34. Bảng CTKetQuaGiai – Chi tiết đề tài đạt giải
CREATE TABLE CTKetQuaGiai (
    SoVB          NVARCHAR(25)  NOT NULL,
    IdDeTai       INT          NOT NULL,
    MaGiai        VARCHAR(10)  NOT NULL,
    MucGiai       NVARCHAR(25) NOT NULL,
    NguoiTao      VARCHAR(15)  NULL,
    NgayTao       DATETIME2    NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)  NULL,
    ThoiGianSua   DATETIME2    NULL,
    CONSTRAINT PK_CTKetQuaGiai PRIMARY KEY (SoVB, IdDeTai),
    CONSTRAINT FK_CTKQG_KetQuaGiai FOREIGN KEY (SoVB)             REFERENCES KetQuaGiai(SoVB),
    CONSTRAINT FK_CTKQG_DeTai      FOREIGN KEY (IdDeTai)          REFERENCES DeTai(IdDeTai),
    CONSTRAINT FK_CTKQG_MucGiai    FOREIGN KEY (MaGiai, MucGiai)  REFERENCES MucGiai(MaGiai, MucGiai),
    CONSTRAINT FK_CTKQG_NguoiTao   FOREIGN KEY (NguoiTao)         REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_CTKQG_NguoiSua   FOREIGN KEY (NguoiSua)         REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 35. Bảng QDCongDiem – Quyết định cộng điểm học phần của Khoa (Ban QLKHQS xác nhận)
CREATE TABLE QDCongDiem (
    SoQD          NVARCHAR(25)   NOT NULL PRIMARY KEY,
    NgayKy        DATE          NOT NULL,
    NgayXacNhan   DATE          NULL,
    MaDonVi       VARCHAR(10)   NOT NULL,
    TepBanKy      NVARCHAR(250) NULL,
    NguoiTao      VARCHAR(15)   NULL,
    NgayTao       DATETIME2     NULL DEFAULT SYSDATETIME(),
    NguoiSua      VARCHAR(15)   NULL,
    ThoiGianSua   DATETIME2     NULL,
    CONSTRAINT FK_QDCD_DonVi    FOREIGN KEY (MaDonVi)  REFERENCES DonVi(MaDonVi),
    CONSTRAINT FK_QDCD_NguoiTao FOREIGN KEY (NguoiTao) REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_QDCD_NguoiSua FOREIGN KEY (NguoiSua) REFERENCES TaiKhoan(MaTaiKhoan)
);

-- 36. Bảng DonCongDiem – Đơn đề nghị cộng điểm học phần của học viên đạt giải
CREATE TABLE DonCongDiem (
    SoDon           VARCHAR(15)   NOT NULL PRIMARY KEY,
    NgayNop         DATE          NOT NULL,
    HocPhan         NVARCHAR(120) NOT NULL,
    KetQuaKiemTra   NVARCHAR(30)  NOT NULL, -- Đủ căn cứ / Không đủ căn cứ
    MaHocVien       VARCHAR(10)   NOT NULL,
    SoVBKetQua      NVARCHAR(25)   NOT NULL,
    IdDeTai         INT           NOT NULL,
    SoQDCongDiem    NVARCHAR(25)   NULL,
    DiemCong        DECIMAL(3,1)  NULL,
    NguoiTao        VARCHAR(15)   NULL,
    NgayTao         DATETIME2     NULL DEFAULT SYSDATETIME(),
    NguoiSua        VARCHAR(15)   NULL,
    ThoiGianSua     DATETIME2     NULL,
    CONSTRAINT FK_DCD_HocVien    FOREIGN KEY (MaHocVien)           REFERENCES HocVien(MaHocVien),
    CONSTRAINT FK_DCD_CTKetQua   FOREIGN KEY (SoVBKetQua, IdDeTai) REFERENCES CTKetQuaGiai(SoVB, IdDeTai),
    CONSTRAINT FK_DCD_QDCongDiem FOREIGN KEY (SoQDCongDiem)        REFERENCES QDCongDiem(SoQD),
    CONSTRAINT FK_DCD_NguoiTao   FOREIGN KEY (NguoiTao)            REFERENCES TaiKhoan(MaTaiKhoan),
    CONSTRAINT FK_DCD_NguoiSua   FOREIGN KEY (NguoiSua)            REFERENCES TaiKhoan(MaTaiKhoan)
);
GO
