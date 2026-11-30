/* =====================================================================
   03 - RÀNG BUỘC UNIQUE + CHECK (+ filtered unique index)
   Chạy sau file 02.
   ===================================================================== */
USE QuanLyNoiThatDB;
GO

/* ============================ UNIQUE ============================== */
ALTER TABLE dbo.VaiTro             ADD CONSTRAINT UQ_VaiTro_TenVaiTro            UNIQUE (TenVaiTro);
ALTER TABLE dbo.NguoiDung             ADD CONSTRAINT UQ_NguoiDung_Email               UNIQUE (Email);
ALTER TABLE dbo.NguoiDung             ADD CONSTRAINT UQ_NguoiDung_SoDienThoai               UNIQUE (SoDienThoai);
ALTER TABLE dbo.NhanVienGiaoHang          ADD CONSTRAINT UQ_NhanVienGiaoHang_MaNhanVien     UNIQUE (MaNhanVien);
ALTER TABLE dbo.NhanVienKho   ADD CONSTRAINT UQ_NhanVienKho_Ma      UNIQUE (MaNhanVien);
ALTER TABLE dbo.DanhMuc        ADD CONSTRAINT UQ_DanhMuc_DuongDan           UNIQUE (DuongDan);
ALTER TABLE dbo.SanPham          ADD CONSTRAINT UQ_SanPham_MaSKU              UNIQUE (MaSKU);
ALTER TABLE dbo.SanPham          ADD CONSTRAINT UQ_SanPham_DuongDan             UNIQUE (DuongDan);
ALTER TABLE dbo.DanhGia           ADD CONSTRAINT UQ_DanhGia_SanPham_KhachHang  UNIQUE (MaSanPham, MaKhachHang);
ALTER TABLE dbo.GioHang             ADD CONSTRAINT UQ_GioHang_MaKhachHang          UNIQUE (MaKhachHang);
ALTER TABLE dbo.ChiTietGioHang         ADD CONSTRAINT UQ_ChiTietGioHang_GioHang_SanPham    UNIQUE (MaGioHang, MaSanPham);
ALTER TABLE dbo.KhuyenMai           ADD CONSTRAINT UQ_KhuyenMai_Ma              UNIQUE (MaCode);
ALTER TABLE dbo.DonHang            ADD CONSTRAINT UQ_DonHang_SoDonHang          UNIQUE (SoDonHang);
ALTER TABLE dbo.ChiTietDonHang        ADD CONSTRAINT UQ_ChiTietDonHang_DonHang_SanPham  UNIQUE (MaDonHang, MaSanPham);
ALTER TABLE dbo.Kho        ADD CONSTRAINT UQ_Kho_Ten           UNIQUE (TenKho);
ALTER TABLE dbo.PhieuNhapKho     ADD CONSTRAINT UQ_PhieuNhapKho_Ma        UNIQUE (SoPhieuNhap);
ALTER TABLE dbo.ChiTietPhieuNhap ADD CONSTRAINT UQ_ChiTietPhieuNhap_PhieuNhap_SanPham UNIQUE (MaPhieuNhap, MaSanPham);
ALTER TABLE dbo.PhieuXuatKho       ADD CONSTRAINT UQ_PhieuXuatKho_Ma          UNIQUE (SoPhieuXuat);
ALTER TABLE dbo.PhieuXuatKho       ADD CONSTRAINT UQ_PhieuXuatKho_MaDonHang       UNIQUE (MaDonHang);   -- 1 đơn = 1 phiếu xuất
ALTER TABLE dbo.ChiTietPhieuXuat ADD CONSTRAINT UQ_ChiTietPhieuXuat_PhieuXuat_SanPham UNIQUE (MaPhieuXuat, MaSanPham);
ALTER TABLE dbo.GiaoHang        ADD CONSTRAINT UQ_GiaoHang_MaDonHang        UNIQUE (MaDonHang);   -- 1 đơn = 1 bản ghi giao hàng
GO

-- Mỗi khách chỉ có 1 địa chỉ mặc định
CREATE UNIQUE INDEX UX_DiaChi_MacDinh_MoiKhachHang
    ON dbo.DiaChi (MaKhachHang) WHERE LaMacDinh = 1;
GO
-- Mỗi sản phẩm chỉ có 1 ảnh chính
CREATE UNIQUE INDEX UX_HinhAnhSanPham_AnhChinh_MoiSanPham
    ON dbo.HinhAnhSanPham (MaSanPham) WHERE LaAnhChinh = 1;
GO

/* ============================= CHECK ============================== */
-- ---- NguoiDung & hồ sơ ----
ALTER TABLE dbo.NguoiDung ADD CONSTRAINT CK_NguoiDung_TrangThai CHECK (TrangThai IN (0, 1));
ALTER TABLE dbo.NguoiDung ADD CONSTRAINT CK_NguoiDung_Email  CHECK (Email LIKE '%_@__%.__%');
ALTER TABLE dbo.NguoiDung ADD CONSTRAINT CK_NguoiDung_SoDienThoai  CHECK (LEN(SoDienThoai) BETWEEN 9 AND 15 AND SoDienThoai NOT LIKE '%[^0-9+]%');

ALTER TABLE dbo.KhachHang ADD CONSTRAINT CK_KhachHang_GioiTinh  CHECK (GioiTinh IS NULL OR GioiTinh IN ('M', 'F', 'O'));
ALTER TABLE dbo.KhachHang ADD CONSTRAINT CK_KhachHang_Diem  CHECK (DiemTichLuy >= 0);
ALTER TABLE dbo.KhachHang ADD CONSTRAINT CK_KhachHang_NgaySinh     CHECK (NgaySinh IS NULL OR NgaySinh >= '1900-01-01');

ALTER TABLE dbo.NhanVienGiaoHang ADD CONSTRAINT CK_NhanVienGiaoHang_TrangThaiLamViec CHECK (TrangThaiLamViec IN (0, 1, 2));

ALTER TABLE dbo.DiaChi ADD CONSTRAINT CK_DiaChi_SoDienThoai CHECK (LEN(SdtNguoiNhan) BETWEEN 9 AND 15 AND SdtNguoiNhan NOT LIKE '%[^0-9+]%');

-- ---- Danh mục & sản phẩm ----
ALTER TABLE dbo.DanhMuc ADD CONSTRAINT CK_DanhMuc_KhongTuCha CHECK (MaDanhMucCha IS NULL OR MaDanhMucCha <> MaDanhMuc);

ALTER TABLE dbo.SanPham ADD CONSTRAINT CK_SanPham_GiaBan     CHECK (GiaBan >= 0);
ALTER TABLE dbo.SanPham ADD CONSTRAINT CK_SanPham_GiaNhap CHECK (GiaNhap >= 0);
ALTER TABLE dbo.SanPham ADD CONSTRAINT CK_SanPham_GiamGia  CHECK (PhanTramGiam BETWEEN 0 AND 100);
ALTER TABLE dbo.SanPham ADD CONSTRAINT CK_SanPham_BaoHanh  CHECK (BaoHanhThang >= 0);
ALTER TABLE dbo.SanPham ADD CONSTRAINT CK_SanPham_TrangThai    CHECK (TrangThai IN (0, 1, 2));
ALTER TABLE dbo.SanPham ADD CONSTRAINT CK_SanPham_KichThuoc      CHECK (
        (ChieuDaiCm IS NULL OR ChieuDaiCm > 0) AND (ChieuRongCm IS NULL OR ChieuRongCm > 0)
    AND (ChieuCaoCm IS NULL OR ChieuCaoCm > 0) AND (CanNangKg IS NULL OR CanNangKg > 0));

ALTER TABLE dbo.DanhGia ADD CONSTRAINT CK_DanhGia_SoSao CHECK (SoSao BETWEEN 1 AND 5);

-- ---- Giỏ hàng & khuyến mãi ----
ALTER TABLE dbo.ChiTietGioHang ADD CONSTRAINT CK_ChiTietGioHang_SoLuong CHECK (SoLuong BETWEEN 1 AND 999);

ALTER TABLE dbo.KhuyenMai ADD CONSTRAINT CK_KhuyenMai_Loai       CHECK (LoaiGiam IN ('PERCENT', 'AMOUNT'));
ALTER TABLE dbo.KhuyenMai ADD CONSTRAINT CK_KhuyenMai_GiaTri      CHECK (GiaTriGiam > 0 AND (LoaiGiam <> 'PERCENT' OR GiaTriGiam <= 100));
ALTER TABLE dbo.KhuyenMai ADD CONSTRAINT CK_KhuyenMai_GiamToiDa    CHECK (GiamToiDa IS NULL OR GiamToiDa > 0);
ALTER TABLE dbo.KhuyenMai ADD CONSTRAINT CK_KhuyenMai_DonToiThieu   CHECK (DonToiThieu >= 0);
ALTER TABLE dbo.KhuyenMai ADD CONSTRAINT CK_KhuyenMai_Ngay      CHECK (NgayKetThuc > NgayBatDau);
ALTER TABLE dbo.KhuyenMai ADD CONSTRAINT CK_KhuyenMai_SuDung      CHECK (DaSuDung >= 0 AND (GioiHanSuDung IS NULL OR (GioiHanSuDung > 0 AND DaSuDung <= GioiHanSuDung)));

-- ---- Đơn hàng & thanh toán ----
ALTER TABLE dbo.DonHang ADD CONSTRAINT CK_DonHang_CacKhoanTien       CHECK (TamTinh >= 0 AND TienGiam >= 0 AND PhiVanChuyen >= 0 AND TienGiam <= TamTinh);
ALTER TABLE dbo.DonHang ADD CONSTRAINT CK_DonHang_TongTien         CHECK (TongTien = TamTinh - TienGiam + PhiVanChuyen);
ALTER TABLE dbo.DonHang ADD CONSTRAINT CK_DonHang_PhuongThucThanhToan CHECK (PhuongThucThanhToan IN ('COD', 'BANK_TRANSFER', 'E_WALLET', 'CARD'));
ALTER TABLE dbo.DonHang ADD CONSTRAINT CK_DonHang_TrangThaiThanhToan CHECK (TrangThaiThanhToan IN (0, 1, 2, 3));
ALTER TABLE dbo.DonHang ADD CONSTRAINT CK_DonHang_TrangThaiDon   CHECK (TrangThaiDon BETWEEN 0 AND 7);
ALTER TABLE dbo.DonHang ADD CONSTRAINT CK_DonHang_LyDoHuy  CHECK (TrangThaiDon <> 6 OR LyDoHuy IS NOT NULL);
ALTER TABLE dbo.DonHang ADD CONSTRAINT CK_DonHang_SoDienThoai         CHECK (LEN(SdtNguoiNhan) BETWEEN 9 AND 15 AND SdtNguoiNhan NOT LIKE '%[^0-9+]%');

ALTER TABLE dbo.ChiTietDonHang ADD CONSTRAINT CK_ChiTietDonHang_SoLuong CHECK (SoLuong > 0);
ALTER TABLE dbo.ChiTietDonHang ADD CONSTRAINT CK_ChiTietDonHang_GiaBan    CHECK (DonGia >= 0);

ALTER TABLE dbo.LichSuTrangThaiDonHang ADD CONSTRAINT CK_LichSuTrangThaiDonHang_TrangThai CHECK (TrangThaiMoi BETWEEN 0 AND 7 AND (TrangThaiCu IS NULL OR TrangThaiCu BETWEEN 0 AND 7));

ALTER TABLE dbo.ThanhToan ADD CONSTRAINT CK_ThanhToan_SoTien CHECK (SoTien > 0);
ALTER TABLE dbo.ThanhToan ADD CONSTRAINT CK_ThanhToan_TrangThai CHECK (TrangThai IN (0, 1, 2, 3));
ALTER TABLE dbo.ThanhToan ADD CONSTRAINT CK_ThanhToan_PhuongThuc CHECK (PhuongThucThanhToan IN ('COD', 'BANK_TRANSFER', 'E_WALLET', 'CARD'));
ALTER TABLE dbo.ThanhToan ADD CONSTRAINT CK_ThanhToan_NgayThanhToan CHECK (TrangThai <> 1 OR NgayThanhToan IS NOT NULL);

-- ---- Kho ----
ALTER TABLE dbo.TonKho ADD CONSTRAINT CK_TonKho_SoLuong CHECK (SoLuongTon >= 0 AND SoLuongGiuCho >= 0 AND SoLuongGiuCho <= SoLuongTon);
ALTER TABLE dbo.TonKho ADD CONSTRAINT CK_TonKho_MucTonToiThieu CHECK (MucTonToiThieu >= 0);

ALTER TABLE dbo.PhieuNhapKho ADD CONSTRAINT CK_PhieuNhapKho_TrangThai CHECK (TrangThai IN (0, 1, 2));
ALTER TABLE dbo.PhieuNhapKho ADD CONSTRAINT CK_PhieuNhapKho_TongTien  CHECK (TongTien >= 0);
ALTER TABLE dbo.PhieuNhapKho ADD CONSTRAINT CK_PhieuNhapKho_HoanTat   CHECK (TrangThai <> 1 OR NgayHoanTat IS NOT NULL);

ALTER TABLE dbo.ChiTietPhieuNhap ADD CONSTRAINT CK_ChiTietPhieuNhap_SoLuong  CHECK (SoLuong > 0);
ALTER TABLE dbo.ChiTietPhieuNhap ADD CONSTRAINT CK_ChiTietPhieuNhap_GiaVon CHECK (DonGiaNhap >= 0);

ALTER TABLE dbo.PhieuXuatKho ADD CONSTRAINT CK_PhieuXuatKho_TrangThai CHECK (TrangThai IN (0, 1, 2));
ALTER TABLE dbo.PhieuXuatKho ADD CONSTRAINT CK_PhieuXuatKho_HoanTat   CHECK (TrangThai <> 1 OR NgayXuat IS NOT NULL);

ALTER TABLE dbo.ChiTietPhieuXuat ADD CONSTRAINT CK_ChiTietPhieuXuat_SoLuong CHECK (SoLuong > 0);

ALTER TABLE dbo.LichSuTonKho ADD CONSTRAINT CK_LichSuTonKho_Loai CHECK (LoaiGiaoDich IN ('RECEIPT', 'ISSUE', 'ADJUST', 'RETURN'));
ALTER TABLE dbo.LichSuTonKho ADD CONSTRAINT CK_LichSuTonKho_SoLuong  CHECK (SoLuongThayDoi <> 0);

-- ---- Giao hàng ----
ALTER TABLE dbo.GiaoHang ADD CONSTRAINT CK_GiaoHang_TrangThai      CHECK (TrangThai BETWEEN 0 AND 5);
ALTER TABLE dbo.GiaoHang ADD CONSTRAINT CK_GiaoHang_CoNhanVien  CHECK (TrangThai = 0 OR MaNhanVienGiao IS NOT NULL);
ALTER TABLE dbo.GiaoHang ADD CONSTRAINT CK_GiaoHang_DaGiao   CHECK (TrangThai <> 3 OR NgayGiaoXong IS NOT NULL);
ALTER TABLE dbo.GiaoHang ADD CONSTRAINT CK_GiaoHang_LyDoThatBai  CHECK (TrangThai <> 4 OR LyDoThatBai IS NOT NULL);
ALTER TABLE dbo.GiaoHang ADD CONSTRAINT CK_GiaoHang_ThuHo         CHECK (TienThuHo >= 0 AND (DaThuHo = 0 OR TrangThai = 3));
ALTER TABLE dbo.GiaoHang ADD CONSTRAINT CK_GiaoHang_ThoiGian       CHECK (NgayGiaoXong IS NULL OR NgayPhanCong IS NULL OR NgayGiaoXong >= NgayPhanCong);

ALTER TABLE dbo.NhatKyGiaoHang ADD CONSTRAINT CK_NhatKyGiaoHang_TrangThai CHECK (TrangThai BETWEEN 0 AND 5);
GO
