USE QuanLyNoiThatDB;
GO

/* =====================================================================
   PHẦN 1: TẠO CÁC BẢNG PHÂN HỆ NHÂN VIÊN GIAO HÀNG
   ===================================================================== */

-- 1. Bảng ký nhận điện tử & ảnh minh chứng giao hàng
IF OBJECT_ID(N'dbo.GiaoHang_KyNhan', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GiaoHang_KyNhan (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        OrderCode NVARCHAR(50) NOT NULL UNIQUE,
        ShipperId NVARCHAR(64) NOT NULL,
        ReceiverName NVARCHAR(120) NOT NULL,
        SignatureDataUrl NVARCHAR(MAX) NOT NULL,
        ProofImageUrl NVARCHAR(500) NULL,
        AssemblyCompleted BIT NOT NULL DEFAULT 0,
        DeliveryNote NVARCHAR(500) NULL,
        DeliveredAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
END
GO

-- 2. Bảng phiếu nộp tiền thu hộ (COD) về công ty
IF OBJECT_ID(N'dbo.GiaoHang_NopCOD', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GiaoHang_NopCOD (
        RemittanceId NVARCHAR(40) PRIMARY KEY,
        ShipperId NVARCHAR(64) NOT NULL,
        TotalAmount DECIMAL(18,2) NOT NULL CHECK (TotalAmount >= 0),
        Method NVARCHAR(80) NOT NULL,
        Status NVARCHAR(60) NOT NULL DEFAULT N'Chờ kế toán xác nhận',
        Note NVARCHAR(300) NULL,
        SubmittedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
        ConfirmedAt DATETIME2 NULL
    );
END
GO

-- 3. Chi tiết đơn hàng nằm trong mỗi phiếu nộp COD
IF OBJECT_ID(N'dbo.GiaoHang_NopCOD_ChiTiet', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GiaoHang_NopCOD_ChiTiet (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        RemittanceId NVARCHAR(40) NOT NULL,
        OrderCode NVARCHAR(50) NOT NULL,
        CodAmount DECIMAL(18,2) NOT NULL CHECK (CodAmount >= 0),
        CONSTRAINT FK_GiaoHang_NopCOD_ChiTiet_Phieu
            FOREIGN KEY (RemittanceId) REFERENCES dbo.GiaoHang_NopCOD(RemittanceId)
            ON DELETE CASCADE,
        CONSTRAINT UQ_GiaoHang_NopCOD_ChiTiet_Order UNIQUE (OrderCode)
    );
END
GO

-- 4. Bảng báo cáo sự cố giao hàng
IF OBJECT_ID(N'dbo.GiaoHang_SuCo', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GiaoHang_SuCo (
        IncidentId NVARCHAR(40) PRIMARY KEY,
        OrderCode NVARCHAR(50) NOT NULL,
        ShipperId NVARCHAR(64) NOT NULL,
        IncidentType NVARCHAR(100) NOT NULL,
        Description NVARCHAR(1000) NOT NULL,
        NextAction NVARCHAR(30) NOT NULL CHECK (NextAction IN ('Rescheduled', 'Failed')),
        RescheduledDate DATE NULL,
        ResolutionStatus NVARCHAR(60) NOT NULL DEFAULT N'Đang xử lý',
        ReportedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
END
GO

/* =====================================================================
   PHẦN 2: DỮ LIỆU MẪU (CHẠY LẠI KHÔNG BỊ TRÙNG)
   ===================================================================== */

DECLARE @SampleSig NVARCHAR(MAX) =
    N'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=';

-- 2.1. Dữ liệu mẫu bảng GiaoHang_KyNhan
-- (FRT-2026-097/098/099 đã tạo phiếu nộp COD; FRT-2026-100 giao hôm nay chưa nộp COD)
IF NOT EXISTS (SELECT 1 FROM dbo.GiaoHang_KyNhan WHERE OrderCode = N'FRT-2026-097')
    INSERT INTO dbo.GiaoHang_KyNhan (OrderCode, ShipperId, ReceiverName, SignatureDataUrl, ProofImageUrl, AssemblyCompleted, DeliveryNote, DeliveredAt)
    VALUES (N'FRT-2026-097', N'demo-shipper', N'Võ Minh Khang', @SampleSig, N'/uploads/delivery/sample-097.jpg', 1, N'Đã lắp đặt tủ giày gỗ sồi tại sảnh tầng 1', DATEADD(HOUR, -28, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.GiaoHang_KyNhan WHERE OrderCode = N'FRT-2026-098')
    INSERT INTO dbo.GiaoHang_KyNhan (OrderCode, ShipperId, ReceiverName, SignatureDataUrl, ProofImageUrl, AssemblyCompleted, DeliveryNote, DeliveredAt)
    VALUES (N'FRT-2026-098', N'demo-shipper', N'Đặng Thị Lan Anh', @SampleSig, N'/uploads/delivery/sample-098.jpg', 1, N'Giao đủ bàn ăn 4 ghế, khách kiểm tra không trầy xước', DATEADD(HOUR, -26, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.GiaoHang_KyNhan WHERE OrderCode = N'FRT-2026-099')
    INSERT INTO dbo.GiaoHang_KyNhan (OrderCode, ShipperId, ReceiverName, SignatureDataUrl, ProofImageUrl, AssemblyCompleted, DeliveryNote, DeliveredAt)
    VALUES (N'FRT-2026-099', N'demo-shipper', N'Huỳnh Quốc Bảo', @SampleSig, NULL, 0, N'Khách tự nhận tại sảnh chung cư, đã thu đủ tiền COD', DATEADD(HOUR, -22, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.GiaoHang_KyNhan WHERE OrderCode = N'FRT-2026-100')
    INSERT INTO dbo.GiaoHang_KyNhan (OrderCode, ShipperId, ReceiverName, SignatureDataUrl, ProofImageUrl, AssemblyCompleted, DeliveryNote, DeliveredAt)
    VALUES (N'FRT-2026-100', N'demo-shipper', N'Phạm Ngọc Anh', @SampleSig, NULL, 1, N'Đã lắp đặt hoàn thiện kệ tivi tại tầng 2', DATEADD(HOUR, -1, SYSDATETIME()));

-- 2.2. Dữ liệu mẫu bảng GiaoHang_NopCOD
IF NOT EXISTS (SELECT 1 FROM dbo.GiaoHang_NopCOD WHERE RemittanceId = N'COD-2026121801')
    INSERT INTO dbo.GiaoHang_NopCOD (RemittanceId, ShipperId, TotalAmount, Method, Status, Note, SubmittedAt, ConfirmedAt)
    VALUES (N'COD-2026121801', N'demo-shipper', 5400000.00, N'Tiền mặt tại kho', N'Đã xác nhận', N'Nộp tiền mặt cuối ca ngày hôm trước tại kho Liên Chiểu', DATEADD(HOUR, -20, SYSDATETIME()), DATEADD(HOUR, -18, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.GiaoHang_NopCOD WHERE RemittanceId = N'COD-2026121802')
    INSERT INTO dbo.GiaoHang_NopCOD (RemittanceId, ShipperId, TotalAmount, Method, Status, Note, SubmittedAt, ConfirmedAt)
    VALUES (N'COD-2026121802', N'demo-shipper', 2750000.00, N'Chuyển khoản công ty', N'Chờ kế toán xác nhận', N'CK Vietcombank nội dung: NOP COD FRT-2026-097', DATEADD(HOUR, -6, SYSDATETIME()), NULL);

-- 2.3. Dữ liệu mẫu bảng GiaoHang_NopCOD_ChiTiet
IF NOT EXISTS (SELECT 1 FROM dbo.GiaoHang_NopCOD_ChiTiet WHERE OrderCode = N'FRT-2026-098')
    INSERT INTO dbo.GiaoHang_NopCOD_ChiTiet (RemittanceId, OrderCode, CodAmount)
    VALUES (N'COD-2026121801', N'FRT-2026-098', 3200000.00);

IF NOT EXISTS (SELECT 1 FROM dbo.GiaoHang_NopCOD_ChiTiet WHERE OrderCode = N'FRT-2026-099')
    INSERT INTO dbo.GiaoHang_NopCOD_ChiTiet (RemittanceId, OrderCode, CodAmount)
    VALUES (N'COD-2026121801', N'FRT-2026-099', 2200000.00);

IF NOT EXISTS (SELECT 1 FROM dbo.GiaoHang_NopCOD_ChiTiet WHERE OrderCode = N'FRT-2026-097')
    INSERT INTO dbo.GiaoHang_NopCOD_ChiTiet (RemittanceId, OrderCode, CodAmount)
    VALUES (N'COD-2026121802', N'FRT-2026-097', 2750000.00);

-- 2.4. Dữ liệu mẫu bảng GiaoHang_SuCo
IF NOT EXISTS (SELECT 1 FROM dbo.GiaoHang_SuCo WHERE IncidentId = N'INC-2026121801')
    INSERT INTO dbo.GiaoHang_SuCo (IncidentId, OrderCode, ShipperId, IncidentType, Description, NextAction, RescheduledDate, ResolutionStatus, ReportedAt)
    VALUES (N'INC-2026121801', N'FRT-2026-103', N'demo-shipper', N'Khách hẹn đổi giờ giao', N'Đã gọi lúc 13:45, khách bận họp và nhờ giao lại vào sáng hôm sau.', 'Rescheduled', DATEADD(DAY, 1, CAST(SYSDATETIME() AS DATE)), N'Đang xử lý', DATEADD(HOUR, -3, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.GiaoHang_SuCo WHERE IncidentId = N'INC-2026121702')
    INSERT INTO dbo.GiaoHang_SuCo (IncidentId, OrderCode, ShipperId, IncidentType, Description, NextAction, RescheduledDate, ResolutionStatus, ReportedAt)
    VALUES (N'INC-2026121702', N'FRT-2026-096', N'demo-shipper', N'Khách vắng nhà / không nghe máy', N'Gọi 3 lần cách nhau 10 phút không liên hệ được, không có người nhận thay.', 'Rescheduled', CAST(SYSDATETIME() AS DATE), N'Đã xử lý', DATEADD(DAY, -1, SYSDATETIME()));

IF NOT EXISTS (SELECT 1 FROM dbo.GiaoHang_SuCo WHERE IncidentId = N'INC-2026121603')
    INSERT INTO dbo.GiaoHang_SuCo (IncidentId, OrderCode, ShipperId, IncidentType, Description, NextAction, RescheduledDate, ResolutionStatus, ReportedAt)
    VALUES (N'INC-2026121603', N'FRT-2026-095', N'demo-shipper', N'Hư hỏng / trầy xước sản phẩm', N'Mặt kính bàn trà bị nứt góc khi mở thùng tại nhà khách, đã lập biên bản hoàn kho.', 'Failed', NULL, N'Chờ đổi hàng tại kho', DATEADD(DAY, -2, SYSDATETIME()));
GO

/* =====================================================================
   PHẦN 3: KIỂM TRA NHANH DỮ LIỆU SAU KHI CHẠY
   ===================================================================== */
SELECT * FROM dbo.GiaoHang_KyNhan ORDER BY DeliveredAt DESC;
SELECT * FROM dbo.GiaoHang_NopCOD ORDER BY SubmittedAt DESC;
SELECT * FROM dbo.GiaoHang_NopCOD_ChiTiet ORDER BY RemittanceId, OrderCode;
SELECT * FROM dbo.GiaoHang_SuCo ORDER BY ReportedAt DESC;
GO