/* ============================================================================
   Giai đoạn 3: Chuẩn hóa & nâng cấp dữ liệu hình ảnh sản phẩm (dbo.HinhAnhSanPham)
   Database: QuanLyNoiThatDB
   Mục tiêu:
   - Thay thế các ảnh độ phân giải thấp của SF-002 (sofa-ervio-main.png 160x160
     và sofa-ervio-1..4.png 37x37) bằng bộ 4 ảnh 1024x1024 sắc nét.
   - Bổ sung ảnh góc chụp/chi tiết cho SF-001 và BA-001 để kiểm thử Product Gallery
     nhiều ảnh, đồng thời giữ các sản phẩm còn lại 1 ảnh để kiểm thử trường hợp 1 ảnh.
   - An toàn khi chạy lại nhiều lần (idempotent).
   ============================================================================ */

USE QuanLyNoiThatDB;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Nâng cấp ảnh của SF-002 nếu đang trỏ tới bộ ảnh cũ độ phân giải thấp
    DECLARE @IdSF002 INT = (SELECT MaSanPham FROM dbo.SanPham WHERE MaSKU = 'SF-002');
    IF @IdSF002 IS NOT NULL
    BEGIN
        DELETE FROM dbo.HinhAnhSanPham
        WHERE MaSanPham = @IdSF002
          AND DuongDanAnh LIKE '/images/products/sofa-ervio-%';

        DECLARE @Sf002Imgs TABLE (DuongDan NVARCHAR(500), LaAnhChinh BIT, ThuTu INT);
        INSERT INTO @Sf002Imgs VALUES
            ('/images/products/SF-002.jpg',   1, 0),
            ('/images/products/SF-002-2.jpg', 0, 1),
            ('/images/products/SF-002-3.jpg', 0, 2),
            ('/images/products/SF-002-4.jpg', 0, 3);

        INSERT INTO dbo.HinhAnhSanPham (MaSanPham, DuongDanAnh, LaAnhChinh, ThuTuHienThi)
        SELECT @IdSF002, s.DuongDan, s.LaAnhChinh, s.ThuTu
        FROM @Sf002Imgs s
        WHERE NOT EXISTS (
            SELECT 1 FROM dbo.HinhAnhSanPham h
            WHERE h.MaSanPham = @IdSF002 AND h.DuongDanAnh = s.DuongDan
        );
    END

    -- 2. Bổ sung ảnh phụ cho SF-001 và BA-001
    DECLARE @ExtraImgs TABLE (MaSKU VARCHAR(50), DuongDan NVARCHAR(500), ThuTu INT);
    INSERT INTO @ExtraImgs VALUES
        ('SF-001', '/images/products/SF-001-2.jpg', 1),
        ('SF-001', '/images/products/SF-001-3.jpg', 2),
        ('BA-001', '/images/products/BA-001-2.jpg', 1),
        ('BA-001', '/images/products/BA-001-3.jpg', 2);

    INSERT INTO dbo.HinhAnhSanPham (MaSanPham, DuongDanAnh, LaAnhChinh, ThuTuHienThi)
    SELECT p.MaSanPham, e.DuongDan, 0, e.ThuTu
    FROM @ExtraImgs e
    JOIN dbo.SanPham p ON p.MaSKU = e.MaSKU
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.HinhAnhSanPham h
        WHERE h.MaSanPham = p.MaSanPham AND h.DuongDanAnh = e.DuongDan
    );

    COMMIT TRANSACTION;

    SELECT p.MaSanPham, p.MaSKU, p.TenSanPham, COUNT(h.MaHinhAnh) AS SoAnh,
           MAX(CASE WHEN h.LaAnhChinh = 1 THEN h.DuongDanAnh END) AS AnhChinh
    FROM dbo.SanPham p
    LEFT JOIN dbo.HinhAnhSanPham h ON h.MaSanPham = p.MaSanPham
    GROUP BY p.MaSanPham, p.MaSKU, p.TenSanPham
    ORDER BY p.MaSanPham;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
