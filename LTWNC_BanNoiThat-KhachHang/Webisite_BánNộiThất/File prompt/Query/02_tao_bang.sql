/* =====================================================================
   02 - CHỈ TẠO BẢNG
   Gồm: PRIMARY KEY, IDENTITY, NOT NULL, DEFAULT, cột tính toán.
   UNIQUE / CHECK  -> file 03
   FOREIGN KEY     -> file 04
   INDEX           -> file 05
   ===================================================================== */
USE QuanLyNoiThatDB;
GO

/* ---------------------------------------------------------------------
   SEQUENCE sinh mã đơn hàng
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.SeqMaDonHang', N'SO') IS NULL
    CREATE SEQUENCE dbo.SeqMaDonHang AS INT START WITH 1 INCREMENT BY 1 CACHE 50;
GO

/* =====================================================================
   NHÓM 1: TÀI KHOẢN & PHÂN QUYỀN
   Role: QuanTri / KhachHang / NhanVienGiaoHang / NhanVienKho
   ===================================================================== */
IF OBJECT_ID(N'dbo.VaiTro', N'U') IS NULL
CREATE TABLE dbo.VaiTro (
    MaVaiTro       INT IDENTITY(1,1)  NOT NULL,
    TenVaiTro     NVARCHAR(50)       NOT NULL,
    MoTa  NVARCHAR(200)      NULL,
    CONSTRAINT PK_VaiTro PRIMARY KEY (MaVaiTro)
);
GO

IF OBJECT_ID(N'dbo.NguoiDung', N'U') IS NULL
CREATE TABLE dbo.NguoiDung (
    MaNguoiDung        INT IDENTITY(1,1) NOT NULL,
    MaVaiTro        INT               NOT NULL,
    Email         VARCHAR(150)      NOT NULL,
    MatKhauMaHoa  VARCHAR(255)      NOT NULL,
    HoTen      NVARCHAR(100)     NOT NULL,
    SoDienThoai         VARCHAR(15)       NOT NULL,
    AnhDaiDien     VARCHAR(500)      NULL,
    TrangThai        TINYINT           NOT NULL DEFAULT 1,   -- 0: khóa, 1: hoạt động
    NgayTao     DATETIME2(0)      NOT NULL DEFAULT SYSDATETIME(),
    NgayCapNhat     DATETIME2(0)      NULL,
    LanDangNhapCuoi   DATETIME2(0)      NULL,
    CONSTRAINT PK_NguoiDung PRIMARY KEY (MaNguoiDung)
);
GO

-- Hồ sơ khách hàng (1-1 với NguoiDung)
IF OBJECT_ID(N'dbo.KhachHang', N'U') IS NULL
CREATE TABLE dbo.KhachHang (
    MaNguoiDung         INT      NOT NULL,
    NgaySinh    DATE     NULL,
    GioiTinh         CHAR(1)  NULL,                          -- M / F / O
    DiemTichLuy  INT      NOT NULL DEFAULT 0,
    CONSTRAINT PK_KhachHang PRIMARY KEY (MaNguoiDung)
);
GO

-- Hồ sơ nhân viên giao hàng (1-1 với NguoiDung)
IF OBJECT_ID(N'dbo.NhanVienGiaoHang', N'U') IS NULL
CREATE TABLE dbo.NhanVienGiaoHang (
    MaNguoiDung        INT           NOT NULL,
    MaNhanVien  VARCHAR(20)   NOT NULL,
    LoaiXe   NVARCHAR(50)  NULL,
    BienSoXe  VARCHAR(20)   NULL,
    NgayVaoLam      DATE          NOT NULL DEFAULT CAST(SYSDATETIME() AS DATE),
    TrangThaiLamViec    TINYINT       NOT NULL DEFAULT 1,        -- 0: nghỉ, 1: sẵn sàng, 2: đang giao
    CONSTRAINT PK_NhanVienGiaoHang PRIMARY KEY (MaNguoiDung)
);
GO

-- Hồ sơ nhân viên kho (1-1 với NguoiDung), gắn với 1 kho
IF OBJECT_ID(N'dbo.NhanVienKho', N'U') IS NULL
CREATE TABLE dbo.NhanVienKho (
    MaNguoiDung        INT           NOT NULL,
    MaNhanVien  VARCHAR(20)   NOT NULL,
    MaKho   INT           NOT NULL,
    ChucVu      NVARCHAR(50)  NULL,
    NgayVaoLam      DATE          NOT NULL DEFAULT CAST(SYSDATETIME() AS DATE),
    CONSTRAINT PK_NhanVienKho PRIMARY KEY (MaNguoiDung)
);
GO

IF OBJECT_ID(N'dbo.DiaChi', N'U') IS NULL
CREATE TABLE dbo.DiaChi (
    MaDiaChi      INT IDENTITY(1,1) NOT NULL,
    MaKhachHang     INT               NOT NULL,
    TenNguoiNhan   NVARCHAR(100)     NOT NULL,
    SdtNguoiNhan  VARCHAR(15)       NOT NULL,
    TinhThanh       NVARCHAR(100)     NOT NULL,
    QuanHuyen       NVARCHAR(100)     NOT NULL,
    PhuongXa           NVARCHAR(100)     NOT NULL,
    DiaChiCuThe  NVARCHAR(200)     NOT NULL,
    LaMacDinh      BIT               NOT NULL DEFAULT 0,
    NgayTao      DATETIME2(0)      NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_DiaChi PRIMARY KEY (MaDiaChi)
);
GO

IF OBJECT_ID(N'dbo.ThongBao', N'U') IS NULL
CREATE TABLE dbo.ThongBao (
    MaThongBao  BIGINT IDENTITY(1,1) NOT NULL,
    MaNguoiDung          INT                  NOT NULL,
    TieuDe           NVARCHAR(200)        NOT NULL,
    NoiDung         NVARCHAR(1000)       NULL,
    DaDoc          BIT                  NOT NULL DEFAULT 0,
    NgayTao       DATETIME2(0)         NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_ThongBao PRIMARY KEY (MaThongBao)
);
GO

/* =====================================================================
   NHÓM 2: DANH MỤC SẢN PHẨM
   ===================================================================== */
IF OBJECT_ID(N'dbo.DanhMuc', N'U') IS NULL
CREATE TABLE dbo.DanhMuc (
    MaDanhMuc        INT IDENTITY(1,1) NOT NULL,
    MaDanhMucCha  INT               NULL,
    TenDanhMuc      NVARCHAR(100)     NOT NULL,
    DuongDan              VARCHAR(150)      NOT NULL,
    MoTa       NVARCHAR(500)     NULL,
    DuongDanAnh          VARCHAR(500)      NULL,
    ThuTuHienThi      INT               NOT NULL DEFAULT 0,
    HoatDong          BIT               NOT NULL DEFAULT 1,
    CONSTRAINT PK_DanhMuc PRIMARY KEY (MaDanhMuc)
);
GO

IF OBJECT_ID(N'dbo.NhaCungCap', N'U') IS NULL
CREATE TABLE dbo.NhaCungCap (
    MaNhaCungCap    INT IDENTITY(1,1) NOT NULL,
    TenNhaCungCap  NVARCHAR(150)     NOT NULL,
    NguoiLienHe   NVARCHAR(100)     NULL,
    SoDienThoai         VARCHAR(15)       NULL,
    Email         VARCHAR(150)      NULL,
    DiaChi       NVARCHAR(300)     NULL,
    HoatDong      BIT               NOT NULL DEFAULT 1,
    CONSTRAINT PK_NhaCungCap PRIMARY KEY (MaNhaCungCap)
);
GO

IF OBJECT_ID(N'dbo.SanPham', N'U') IS NULL
CREATE TABLE dbo.SanPham (
    MaSanPham        INT IDENTITY(1,1) NOT NULL,
    MaDanhMuc       INT               NOT NULL,
    MaNhaCungCap       INT               NULL,
    MaSKU              VARCHAR(50)       NOT NULL,
    TenSanPham      NVARCHAR(200)     NOT NULL,
    DuongDan             VARCHAR(250)      NOT NULL,
    MoTa      NVARCHAR(MAX)     NULL,
    ChatLieu         NVARCHAR(100)     NULL,
    MauSac            NVARCHAR(50)      NULL,
    ChieuDaiCm         DECIMAL(8,2)      NULL,
    ChieuRongCm          DECIMAL(8,2)      NULL,
    ChieuCaoCm         DECIMAL(8,2)      NULL,
    CanNangKg         DECIMAL(8,2)      NULL,
    BaoHanhThang   INT               NOT NULL DEFAULT 12,
    GiaNhap        DECIMAL(18,2)     NOT NULL DEFAULT 0,   -- giá nhập
    GiaBan            DECIMAL(18,2)     NOT NULL,             -- giá niêm yết
    PhanTramGiam  DECIMAL(5,2)      NOT NULL DEFAULT 0,
    GiaBanCuoi       AS CAST(ROUND(GiaBan * (100 - PhanTramGiam) / 100, 0) AS DECIMAL(18,2)) PERSISTED,
    TrangThai           TINYINT           NOT NULL DEFAULT 1,   -- 0: ẩn, 1: đang bán, 2: ngừng kinh doanh
    NgayTao        DATETIME2(0)      NOT NULL DEFAULT SYSDATETIME(),
    NgayCapNhat        DATETIME2(0)      NULL,
    CONSTRAINT PK_SanPham PRIMARY KEY (MaSanPham)
);
GO

IF OBJECT_ID(N'dbo.HinhAnhSanPham', N'U') IS NULL
CREATE TABLE dbo.HinhAnhSanPham (
    MaHinhAnh       INT IDENTITY(1,1) NOT NULL,
    MaSanPham     INT               NOT NULL,
    DuongDanAnh      VARCHAR(500)      NOT NULL,
    LaAnhChinh     BIT               NOT NULL DEFAULT 0,
    ThuTuHienThi  INT               NOT NULL DEFAULT 0,
    CONSTRAINT PK_HinhAnhSanPham PRIMARY KEY (MaHinhAnh)
);
GO

IF OBJECT_ID(N'dbo.DanhGia', N'U') IS NULL
CREATE TABLE dbo.DanhGia (
    MaDanhGia    INT IDENTITY(1,1) NOT NULL,
    MaSanPham   INT               NOT NULL,
    MaKhachHang  INT               NOT NULL,
    SoSao      TINYINT           NOT NULL,
    BinhLuan     NVARCHAR(1000)    NULL,
    HienThi   BIT               NOT NULL DEFAULT 1,       -- admin có thể ẩn
    NgayTao   DATETIME2(0)      NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_DanhGia PRIMARY KEY (MaDanhGia)
);
GO

/* =====================================================================
   NHÓM 3: GIỎ HÀNG & KHUYẾN MÃI
   ===================================================================== */
IF OBJECT_ID(N'dbo.GioHang', N'U') IS NULL
CREATE TABLE dbo.GioHang (
    MaGioHang      INT IDENTITY(1,1) NOT NULL,
    MaKhachHang  INT               NOT NULL,
    NgayTao   DATETIME2(0)      NOT NULL DEFAULT SYSDATETIME(),
    NgayCapNhat   DATETIME2(0)      NULL,
    CONSTRAINT PK_GioHang PRIMARY KEY (MaGioHang)
);
GO

IF OBJECT_ID(N'dbo.ChiTietGioHang', N'U') IS NULL
CREATE TABLE dbo.ChiTietGioHang (
    MaChiTietGioHang  INT IDENTITY(1,1) NOT NULL,
    MaGioHang      INT               NOT NULL,
    MaSanPham   INT               NOT NULL,
    SoLuong    INT               NOT NULL DEFAULT 1,
    NgayThem     DATETIME2(0)      NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_ChiTietGioHang PRIMARY KEY (MaChiTietGioHang)
);
GO

IF OBJECT_ID(N'dbo.KhuyenMai', N'U') IS NULL
CREATE TABLE dbo.KhuyenMai (
    MaKhuyenMai           INT IDENTITY(1,1) NOT NULL,
    MaCode               VARCHAR(30)       NOT NULL,
    MoTa        NVARCHAR(300)     NULL,
    LoaiGiam       VARCHAR(10)       NOT NULL,          -- PERCENT / AMOUNT
    GiaTriGiam      DECIMAL(18,2)     NOT NULL,
    GiamToiDa  DECIMAL(18,2)     NULL,
    DonToiThieu      DECIMAL(18,2)     NOT NULL DEFAULT 0,
    NgayBatDau          DATETIME2(0)      NOT NULL,
    NgayKetThuc            DATETIME2(0)      NOT NULL,
    GioiHanSuDung         INT               NULL,              -- NULL = không giới hạn
    DaSuDung          INT               NOT NULL DEFAULT 0,
    HoatDong           BIT               NOT NULL DEFAULT 1,
    CONSTRAINT PK_KhuyenMai PRIMARY KEY (MaKhuyenMai)
);
GO

/* =====================================================================
   NHÓM 4: ĐƠN HÀNG & THANH TOÁN
   TrangThaiDon: 0 Chờ xác nhận | 1 Đã xác nhận | 2 Đang chuẩn bị hàng
                3 Sẵn sàng giao | 4 Đang giao | 5 Hoàn thành | 6 Đã hủy | 7 Hoàn trả
   TrangThaiThanhToan: 0 Chưa thanh toán | 1 Đã thanh toán | 2 Thất bại | 3 Đã hoàn tiền
   ===================================================================== */
IF OBJECT_ID(N'dbo.DonHang', N'U') IS NULL
CREATE TABLE dbo.DonHang (
    MaDonHang          INT IDENTITY(1,1) NOT NULL,
    SoDonHang        VARCHAR(20)       NOT NULL,
    MaKhachHang       INT               NOT NULL,
    MaKhuyenMai         INT               NULL,
    TenNguoiNhan     NVARCHAR(100)     NOT NULL,   -- lưu lại địa chỉ lúc đặt
    SdtNguoiNhan    VARCHAR(15)       NOT NULL,
    DiaChiGiaoHang  NVARCHAR(500)     NOT NULL,
    TamTinh         DECIMAL(18,2)     NOT NULL,
    TienGiam   DECIMAL(18,2)     NOT NULL DEFAULT 0,
    PhiVanChuyen      DECIMAL(18,2)     NOT NULL DEFAULT 0,
    TongTien      DECIMAL(18,2)     NOT NULL,
    PhuongThucThanhToan    VARCHAR(20)       NOT NULL DEFAULT 'COD',
    TrangThaiThanhToan    TINYINT           NOT NULL DEFAULT 0,
    TrangThaiDon      TINYINT           NOT NULL DEFAULT 0,
    GhiChu             NVARCHAR(500)     NULL,
    LyDoHuy     NVARCHAR(500)     NULL,
    NguoiXacNhan      INT               NULL,       -- admin xác nhận
    NgayTao        DATETIME2(0)      NOT NULL DEFAULT SYSDATETIME(),
    NgayCapNhat        DATETIME2(0)      NULL,
    CONSTRAINT PK_DonHang PRIMARY KEY (MaDonHang)
);
GO

IF OBJECT_ID(N'dbo.ChiTietDonHang', N'U') IS NULL
CREATE TABLE dbo.ChiTietDonHang (
    MaChiTietDon  INT IDENTITY(1,1) NOT NULL,
    MaDonHang      INT               NOT NULL,
    MaSanPham    INT               NOT NULL,
    TenSanPham  NVARCHAR(200)     NOT NULL,       -- lưu lại tên SP lúc đặt
    SoLuong     INT               NOT NULL,
    DonGia    DECIMAL(18,2)     NOT NULL,       -- lưu lại giá lúc đặt
    ThanhTien    AS (SoLuong * DonGia) PERSISTED,
    CONSTRAINT PK_ChiTietDonHang PRIMARY KEY (MaChiTietDon)
);
GO

IF OBJECT_ID(N'dbo.LichSuTrangThaiDonHang', N'U') IS NULL
CREATE TABLE dbo.LichSuTrangThaiDonHang (
    MaLichSu   BIGINT IDENTITY(1,1) NOT NULL,
    MaDonHang     INT                  NOT NULL,
    TrangThaiCu   TINYINT              NULL,
    TrangThaiMoi   TINYINT              NOT NULL,
    NguoiThayDoi   INT                  NULL,
    GhiChu        NVARCHAR(500)        NULL,
    NgayThayDoi   DATETIME2(0)         NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_LichSuTrangThaiDonHang PRIMARY KEY (MaLichSu)
);
GO

IF OBJECT_ID(N'dbo.ThanhToan', N'U') IS NULL
CREATE TABLE dbo.ThanhToan (
    MaThanhToan        INT IDENTITY(1,1) NOT NULL,
    MaDonHang          INT               NOT NULL,
    PhuongThucThanhToan    VARCHAR(20)       NOT NULL,
    SoTien           DECIMAL(18,2)     NOT NULL,
    TrangThai           TINYINT           NOT NULL DEFAULT 0,  -- 0 chờ, 1 thành công, 2 thất bại, 3 hoàn tiền
    MaGiaoDich  VARCHAR(100)      NULL,
    NgayThanhToan           DATETIME2(0)      NULL,
    NgayTao        DATETIME2(0)      NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_ThanhToan PRIMARY KEY (MaThanhToan)
);
GO

/* =====================================================================
   NHÓM 5: KHO HÀNG
   ===================================================================== */
IF OBJECT_ID(N'dbo.Kho', N'U') IS NULL
CREATE TABLE dbo.Kho (
    MaKho    INT IDENTITY(1,1) NOT NULL,
    TenKho  NVARCHAR(100)     NOT NULL,
    DiaChi        NVARCHAR(300)     NOT NULL,
    SoDienThoai          VARCHAR(15)       NULL,
    HoatDong       BIT               NOT NULL DEFAULT 1,
    CONSTRAINT PK_Kho PRIMARY KEY (MaKho)
);
GO

IF OBJECT_ID(N'dbo.TonKho', N'U') IS NULL
CREATE TABLE dbo.TonKho (
    MaKho        INT          NOT NULL,
    MaSanPham          INT          NOT NULL,
    SoLuongTon     INT          NOT NULL DEFAULT 0,   -- tồn thực tế
    SoLuongGiuCho   INT          NOT NULL DEFAULT 0,   -- đã giữ cho đơn đang chuẩn bị
    SoLuongKhaDung  AS (SoLuongTon - SoLuongGiuCho) PERSISTED,
    MucTonToiThieu      INT          NOT NULL DEFAULT 5,   -- ngưỡng cảnh báo
    NgayCapNhat          DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_TonKho PRIMARY KEY (MaKho, MaSanPham)
);
GO

-- Phiếu nhập kho: TrangThai 0 Nháp | 1 Hoàn tất | 2 Đã hủy
IF OBJECT_ID(N'dbo.PhieuNhapKho', N'U') IS NULL
CREATE TABLE dbo.PhieuNhapKho (
    MaPhieuNhap    INT IDENTITY(1,1) NOT NULL,
    SoPhieuNhap  VARCHAR(20)       NOT NULL,
    MaNhaCungCap   INT               NOT NULL,
    MaKho  INT               NOT NULL,
    NguoiTao    INT               NOT NULL,
    TrangThai       TINYINT           NOT NULL DEFAULT 0,
    TongTien  DECIMAL(18,2)     NOT NULL DEFAULT 0,
    GhiChu         NVARCHAR(500)     NULL,
    NgayTao    DATETIME2(0)      NOT NULL DEFAULT SYSDATETIME(),
    NgayHoanTat  DATETIME2(0)      NULL,
    CONSTRAINT PK_PhieuNhapKho PRIMARY KEY (MaPhieuNhap)
);
GO

IF OBJECT_ID(N'dbo.ChiTietPhieuNhap', N'U') IS NULL
CREATE TABLE dbo.ChiTietPhieuNhap (
    MaChiTiet   INT IDENTITY(1,1) NOT NULL,
    MaPhieuNhap  INT               NOT NULL,
    MaSanPham  INT               NOT NULL,
    SoLuong   INT               NOT NULL,
    DonGiaNhap   DECIMAL(18,2)     NOT NULL,
    ThanhTien  AS (SoLuong * DonGiaNhap) PERSISTED,
    CONSTRAINT PK_ChiTietPhieuNhap PRIMARY KEY (MaChiTiet)
);
GO

-- Phiếu xuất kho theo đơn hàng: TrangThai 0 Đang chuẩn bị | 1 Đã xuất | 2 Đã hủy
IF OBJECT_ID(N'dbo.PhieuXuatKho', N'U') IS NULL
CREATE TABLE dbo.PhieuXuatKho (
    MaPhieuXuat      INT IDENTITY(1,1) NOT NULL,
    SoPhieuXuat    VARCHAR(20)       NOT NULL,
    MaDonHang      INT               NOT NULL,
    MaKho  INT               NOT NULL,
    NguoiTao    INT               NOT NULL,
    TrangThai       TINYINT           NOT NULL DEFAULT 0,
    GhiChu         NVARCHAR(500)     NULL,
    NgayTao    DATETIME2(0)      NOT NULL DEFAULT SYSDATETIME(),
    NgayXuat     DATETIME2(0)      NULL,
    CONSTRAINT PK_PhieuXuatKho PRIMARY KEY (MaPhieuXuat)
);
GO

IF OBJECT_ID(N'dbo.ChiTietPhieuXuat', N'U') IS NULL
CREATE TABLE dbo.ChiTietPhieuXuat (
    MaChiTiet   INT IDENTITY(1,1) NOT NULL,
    MaPhieuXuat    INT               NOT NULL,
    MaSanPham  INT               NOT NULL,
    SoLuong   INT               NOT NULL,
    CONSTRAINT PK_ChiTietPhieuXuat PRIMARY KEY (MaChiTiet)
);
GO

-- Nhật ký biến động tồn kho (nhật ký)
IF OBJECT_ID(N'dbo.LichSuTonKho', N'U') IS NULL
CREATE TABLE dbo.LichSuTonKho (
    MaGiaoDichKho    BIGINT IDENTITY(1,1) NOT NULL,
    MaKho      INT                  NOT NULL,
    MaSanPham        INT                  NOT NULL,
    LoaiGiaoDich  VARCHAR(20)          NOT NULL,   -- RECEIPT / ISSUE / ADJUST / RETURN
    SoLuongThayDoi   INT                  NOT NULL,   -- dương: nhập, âm: xuất
    LoaiThamChieu    VARCHAR(30)          NULL,       -- STOCK_RECEIPT / STOCK_ISSUE / ...
    MaThamChieu      INT                  NULL,
    NguoiTao        INT                  NULL,
    GhiChu             NVARCHAR(300)        NULL,
    NgayTao        DATETIME2(0)         NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_LichSuTonKho PRIMARY KEY (MaGiaoDichKho)
);
GO

/* =====================================================================
   NHÓM 6: GIAO HÀNG
   GiaoHang.TrangThai: 0 Chờ phân công | 1 Đã phân công | 2 Đang giao
                    3 Giao thành công | 4 Giao thất bại | 5 Hoàn trả
   ===================================================================== */
IF OBJECT_ID(N'dbo.GiaoHang', N'U') IS NULL
CREATE TABLE dbo.GiaoHang (
    MaGiaoHang           INT IDENTITY(1,1) NOT NULL,
    MaDonHang              INT               NOT NULL,
    MaNhanVienGiao            INT               NULL,
    NguoiPhanCong           INT               NULL,       -- admin phân công
    TrangThai               TINYINT           NOT NULL DEFAULT 0,
    NgayGiaoDuKien DATE              NULL,
    NgayPhanCong           DATETIME2(0)      NULL,
    NgayLayHang           DATETIME2(0)      NULL,
    NgayGiaoXong          DATETIME2(0)      NULL,
    TienThuHo            DECIMAL(18,2)     NOT NULL DEFAULT 0,
    DaThuHo         BIT               NOT NULL DEFAULT 0,
    LyDoThatBai           NVARCHAR(500)     NULL,
    AnhXacNhan        VARCHAR(500)      NULL,
    GhiChu                 NVARCHAR(500)     NULL,
    NgayTao            DATETIME2(0)      NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_GiaoHang PRIMARY KEY (MaGiaoHang)
);
GO

IF OBJECT_ID(N'dbo.NhatKyGiaoHang', N'U') IS NULL
CREATE TABLE dbo.NhatKyGiaoHang (
    MaNhatKy       BIGINT IDENTITY(1,1) NOT NULL,
    MaGiaoHang  INT                  NOT NULL,
    TrangThai      TINYINT              NOT NULL,
    GhiChu        NVARCHAR(500)        NULL,
    NguoiTao   INT                  NULL,
    NgayTao   DATETIME2(0)         NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_NhatKyGiaoHang PRIMARY KEY (MaNhatKy)
);
GO
