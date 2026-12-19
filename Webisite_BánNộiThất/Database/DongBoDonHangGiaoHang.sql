USE QuanLyNoiThatDB;
GO
SET NOCOUNT ON;

DECLARE @ShipperId NVARCHAR(64) = (
    SELECT TOP 1 CAST(MaNguoiDung AS NVARCHAR(64))
    FROM dbo.NguoiDung
    WHERE Email = 'shipper1@noithat.vn'
);
IF @ShipperId IS NULL SET @ShipperId = N'4';

DECLARE @SampleSig NVARCHAR(MAX) =
    N'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=';

-- 1. Xóa các bản ghi GiaoHang_* không còn khớp hoặc là dữ liệu giả (ví dụ đơn đã hủy 6, chờ xác nhận 0, hoặc không có trong DonHang)
DELETE c
FROM dbo.GiaoHang_NopCOD_ChiTiet c
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.DonHang d WHERE d.SoDonHang = c.OrderCode AND d.TrangThaiDon IN (3, 4, 5)
);

DELETE k
FROM dbo.GiaoHang_KyNhan k
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.DonHang d WHERE d.SoDonHang = k.OrderCode AND d.TrangThaiDon IN (3, 4, 5)
);

DELETE s
FROM dbo.GiaoHang_SuCo s
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.DonHang d WHERE d.SoDonHang = s.OrderCode AND d.TrangThaiDon IN (3, 4, 5)
);

DELETE l
FROM dbo.GiaoHang_LichSu l
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.DonHang d WHERE d.SoDonHang = l.OrderCode AND d.TrangThaiDon IN (3, 4, 5)
);

DELETE ct
FROM dbo.GiaoHang_ChiTietDon ct
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.DonHang d WHERE d.SoDonHang = ct.OrderCode AND d.TrangThaiDon IN (3, 4, 5)
);

DELETE g
FROM dbo.GiaoHang_DonHang g
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.DonHang d WHERE d.SoDonHang = g.OrderCode AND d.TrangThaiDon IN (3, 4, 5)
);

-- 2. Đồng bộ các đơn thật từ dbo.DonHang (TrangThaiDon IN (3, 4, 5)) sang dbo.GiaoHang_DonHang
--    (Lấy các đơn sẵn sàng giao, đang giao, và 3 đơn hoàn thành gần nhất để shipper xem trên cổng giao hàng)
;WITH TargetOrders AS (
    SELECT TOP 6
        d.MaDonHang,
        d.SoDonHang,
        d.TenNguoiNhan,
        d.SdtNguoiNhan,
        d.DiaChiGiaoHang,
        d.TrangThaiDon,
        d.TongTien,
        d.PhiVanChuyen,
        d.PhuongThucThanhToan,
        d.TrangThaiThanhToan,
        d.NgayTao,
        ROW_NUMBER() OVER (ORDER BY CASE WHEN d.TrangThaiDon IN (3, 4) THEN 0 ELSE 1 END, d.MaDonHang DESC) AS Rn
    FROM dbo.DonHang d
    WHERE d.TrangThaiDon IN (3, 4, 5)
    ORDER BY CASE WHEN d.TrangThaiDon IN (3, 4) THEN 0 ELSE 1 END, d.MaDonHang DESC
)
MERGE dbo.GiaoHang_DonHang AS tgt
USING TargetOrders AS src
ON tgt.OrderCode = src.SoDonHang
WHEN MATCHED THEN
    UPDATE SET
        tgt.ShipperId = @ShipperId,
        tgt.CustomerName = src.TenNguoiNhan,
        tgt.CustomerPhone = src.SdtNguoiNhan,
        tgt.DeliveryAddress = src.DiaChiGiaoHang,
        tgt.CodAmount = CASE WHEN src.PhuongThucThanhToan = 'COD' THEN src.TongTien ELSE 0 END,
        tgt.ShippingFee = src.PhiVanChuyen,
        tgt.Status = CASE src.TrangThaiDon
            WHEN 3 THEN 'Assigned'
            WHEN 4 THEN 'Delivering'
            WHEN 5 THEN 'Delivered'
            ELSE tgt.Status
        END
WHEN NOT MATCHED THEN
    INSERT (
        OrderCode, ShipperId, CustomerName, CustomerPhone, DeliveryAddress, District,
        RouteOrder, ScheduledWindow, Status, CodAmount, ShippingFee, InstallationFee,
        RequiresInstallation, ProofImageUrl, AssignedDate, RescheduledDate
    )
    VALUES (
        src.SoDonHang,
        @ShipperId,
        src.TenNguoiNhan,
        src.SdtNguoiNhan,
        src.DiaChiGiaoHang,
        N'Đà Nẵng',
        src.Rn,
        N'08:30 - 11:30',
        CASE src.TrangThaiDon
            WHEN 3 THEN 'Assigned'
            WHEN 4 THEN 'Delivering'
            ELSE 'Delivered'
        END,
        CASE WHEN src.PhuongThucThanhToan = 'COD' THEN src.TongTien ELSE 0 END,
        src.PhiVanChuyen,
        0,
        0,
        NULL,
        CAST(GETDATE() AS DATE),
        NULL
    );

-- 3. Đồng bộ chi tiết sản phẩm (GiaoHang_ChiTietDon) từ ChiTietDonHang
INSERT INTO dbo.GiaoHang_ChiTietDon (OrderCode, Sku, ProductName, Quantity, RequiresAssembly)
SELECT
    g.OrderCode,
    ISNULL(sp.MaSKU, CONCAT('SP-', ct.MaSanPham)),
    ct.TenSanPham,
    ct.SoLuong,
    0
FROM dbo.GiaoHang_DonHang g
INNER JOIN dbo.DonHang d ON d.SoDonHang = g.OrderCode
INNER JOIN dbo.ChiTietDonHang ct ON ct.MaDonHang = d.MaDonHang
LEFT JOIN dbo.SanPham sp ON sp.MaSanPham = ct.MaSanPham
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.GiaoHang_ChiTietDon existing WHERE existing.OrderCode = g.OrderCode
);

-- 4. Bổ sung lịch sử & ký nhận cho các đơn đã đồng bộ nếu chưa có
INSERT INTO dbo.GiaoHang_LichSu (OrderCode, Timestamp, Status, Note)
SELECT
    g.OrderCode,
    ISNULL(d.NgayCapNhat, d.NgayTao),
    g.Status,
    CASE g.Status
        WHEN 'Assigned' THEN N'Đồng bộ từ Admin: Đơn sẵn sàng giao, chờ nhân viên giao hàng nhận.'
        WHEN 'Delivering' THEN N'Đồng bộ từ Admin: Đơn đang giao đến khách hàng.'
        ELSE N'Đồng bộ từ Admin: Đơn đã giao thành công.'
    END
FROM dbo.GiaoHang_DonHang g
INNER JOIN dbo.DonHang d ON d.SoDonHang = g.OrderCode
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.GiaoHang_LichSu l WHERE l.OrderCode = g.OrderCode
);

INSERT INTO dbo.GiaoHang_KyNhan (OrderCode, ShipperId, ReceiverName, SignatureDataUrl, ProofImageUrl, AssemblyCompleted, DeliveryNote, DeliveredAt)
SELECT
    g.OrderCode,
    g.ShipperId,
    g.CustomerName,
    @SampleSig,
    NULL,
    0,
    N'Đồng bộ đơn hoàn thành từ hệ thống Admin.',
    ISNULL(d.NgayCapNhat, d.NgayTao)
FROM dbo.GiaoHang_DonHang g
INNER JOIN dbo.DonHang d ON d.SoDonHang = g.OrderCode
WHERE g.Status = 'Delivered'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.GiaoHang_KyNhan k WHERE k.OrderCode = g.OrderCode
  );

-- 5. Kiểm tra kết quả đối chiếu DonHang <-> GiaoHang_DonHang
SELECT
    d.MaDonHang,
    d.SoDonHang,
    d.TenNguoiNhan AS Admin_KhachHang,
    d.TrangThaiDon AS Admin_TrangThai,
    d.TongTien AS Admin_TongTien,
    g.OrderCode AS GiaoHang_MaDon,
    g.CustomerName AS GiaoHang_KhachHang,
    g.Status AS GiaoHang_TrangThai,
    g.CodAmount AS GiaoHang_COD
FROM dbo.GiaoHang_DonHang g
INNER JOIN dbo.DonHang d ON d.SoDonHang = g.OrderCode
ORDER BY g.RouteOrder, d.MaDonHang DESC;
GO
