-- =============================================================================
-- File 02: Ràng buộc miền giá trị, Chỉ mục vật lý (mục 4.4.2), Trigger NhatKy & View
-- =============================================================================

USE QL_DeTai_NCKH;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- 1. Chỉ mục duy nhất cho MaDeTai (cho phép NULL với đề tài chưa phê duyệt, không trùng khi đã cấp mã)
CREATE UNIQUE INDEX UX_DeTai_MaDeTai ON DeTai(MaDeTai) WHERE MaDeTai IS NOT NULL;
GO

-- 2. Các chỉ mục vật lý theo mục 4.4.2
CREATE INDEX IX_DeTai_NamHoc_DonVi       ON DeTai(MaNamHoc, MaDonVi);
CREATE INDEX IX_ThanhVienDeTai_HocVien   ON ThanhVienDeTai(MaHocVien);
CREATE INDEX IX_CTPhieuDangKy_HocVien    ON CTPhieuDangKy(MaHocVien);
CREATE INDEX IX_PhieuTienDo_DeTai_Dot    ON PhieuTienDo(IdDeTai, Dot);
CREATE INDEX IX_PhieuDanhGia_BienBan     ON PhieuDanhGia(SoBienBan);
CREATE INDEX IX_NhatKy_ThoiGian          ON NhatKy(ThoiGian DESC);
GO

-- 3. Ràng buộc miền giá trị cơ bản (Từ điển dữ liệu mục 3.5)
ALTER TABLE CTPhieuDangKy ADD CONSTRAINT CK_CTPDK_DiemTBC CHECK (DiemTBC >= 0 AND DiemTBC <= 10);
ALTER TABLE HoSoHocTap    ADD CONSTRAINT CK_HSHT_DiemTBC  CHECK (DiemTBC >= 0 AND DiemTBC <= 10);
ALTER TABLE PhieuTienDo   ADD CONSTRAINT CK_PTD_Dot       CHECK (Dot IN (1, 2));
ALTER TABLE PhieuTienDo   ADD CONSTRAINT CK_PTD_PhanTram  CHECK (PhanTramKhoiLuong >= 0 AND PhanTramKhoiLuong <= 100);
ALTER TABLE PhieuDanhGia  ADD CONSTRAINT CK_PDG_Diem      CHECK (Diem >= 0 AND Diem <= 40);
ALTER TABLE DonCongDiem   ADD CONSTRAINT CK_DCD_DiemCong  CHECK (DiemCong IS NULL OR (DiemCong >= 0 AND DiemCong <= 10));
GO

-- 4. Trigger bất biến trên bảng NhatKy: "chỉ thêm, không sửa, không xóa" (mục 4.4.1)
CREATE TRIGGER TRG_NhatKy_KhongSuaXoa
ON NhatKy
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    RAISERROR(N'Bảng NhatKy chỉ cho phép thêm bản ghi mới (INSERT), nghiêm cấm sửa (UPDATE) hoặc xóa (DELETE)!', 16, 1);
END
GO

-- 5. View tra cứu phân cấp Lớp -> Đại đội -> Tiểu đoàn/Hệ của Học viên (mục 3.3)
CREATE VIEW VW_HocVien_PhanCapDonVi
AS
SELECT
    hv.MaHocVien,
    hv.HoTen,
    hv.NgaySinh,
    hv.LoaiDaoTao,
    hv.HeDaoTao,
    hv.MaDonVi        AS MaLop,
    lop.TenDonVi      AS TenLop,
    dd.MaDonVi        AS MaDaiDoi,
    dd.TenDonVi       AS TenDaiDoi,
    td.MaDonVi        AS MaTieuDoan,
    td.TenDonVi       AS TenTieuDoan
FROM HocVien hv
JOIN DonVi lop      ON lop.MaDonVi = hv.MaDonVi
LEFT JOIN DonVi dd  ON dd.MaDonVi  = lop.MaDonViCha
LEFT JOIN DonVi td  ON td.MaDonVi  = dd.MaDonViCha;
GO
