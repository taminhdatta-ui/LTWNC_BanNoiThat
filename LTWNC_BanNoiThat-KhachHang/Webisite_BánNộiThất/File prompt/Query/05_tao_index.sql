/* =====================================================================
   05 - INDEX HỖ TRỢ TRUY VẤN
   (PK/UNIQUE đã tự tạo index; đây là index cho FK và các truy vấn thường gặp)
   ===================================================================== */
USE QuanLyNoiThatDB;
GO

-- Tài khoản
CREATE INDEX IX_NguoiDung_MaVaiTro            ON dbo.NguoiDung (MaVaiTro);
CREATE INDEX IX_DiaChi_MaKhachHang    ON dbo.DiaChi (MaKhachHang);
CREATE INDEX IX_ThongBao_NguoiDung_DaDoc ON dbo.ThongBao (MaNguoiDung, DaDoc, NgayTao DESC);
CREATE INDEX IX_NhanVienKho_Kho      ON dbo.NhanVienKho (MaKho);

-- Sản phẩm
CREATE INDEX IX_DanhMuc_Cha       ON dbo.DanhMuc (MaDanhMucCha);
CREATE INDEX IX_SanPham_DanhMuc       ON dbo.SanPham (MaDanhMuc, TrangThai) INCLUDE (TenSanPham, GiaBanCuoi);
CREATE INDEX IX_SanPham_NhaCungCap       ON dbo.SanPham (MaNhaCungCap);
CREATE INDEX IX_SanPham_Ten           ON dbo.SanPham (TenSanPham);
CREATE INDEX IX_HinhAnhSanPham_SanPham   ON dbo.HinhAnhSanPham (MaSanPham);
CREATE INDEX IX_DanhGia_SanPham         ON dbo.DanhGia (MaSanPham) INCLUDE (SoSao);

-- Giỏ hàng
CREATE INDEX IX_ChiTietGioHang_SanPham       ON dbo.ChiTietGioHang (MaSanPham);

-- Đơn hàng
CREATE INDEX IX_DonHang_KhachHang_Ngay    ON dbo.DonHang (MaKhachHang, NgayTao DESC);
CREATE INDEX IX_DonHang_TrangThai_Ngay      ON dbo.DonHang (TrangThaiDon, NgayTao DESC);
CREATE INDEX IX_DonHang_KhuyenMai           ON dbo.DonHang (MaKhuyenMai) WHERE MaKhuyenMai IS NOT NULL;
CREATE INDEX IX_ChiTietDonHang_SanPham      ON dbo.ChiTietDonHang (MaSanPham);
CREATE INDEX IX_LichSuTrangThaiDonHang_DonHang  ON dbo.LichSuTrangThaiDonHang (MaDonHang, NgayThayDoi);
CREATE INDEX IX_ThanhToan_DonHang          ON dbo.ThanhToan (MaDonHang);

-- Kho
CREATE INDEX IX_TonKho_SanPham       ON dbo.TonKho (MaSanPham);
CREATE INDEX IX_PhieuNhapKho_Kho_TrangThai ON dbo.PhieuNhapKho (MaKho, TrangThai, NgayTao DESC);
CREATE INDEX IX_PhieuNhapKho_NhaCungCap  ON dbo.PhieuNhapKho (MaNhaCungCap);
CREATE INDEX IX_ChiTietPhieuNhap_SanPham ON dbo.ChiTietPhieuNhap (MaSanPham);
CREATE INDEX IX_PhieuXuatKho_Kho_TrangThai   ON dbo.PhieuXuatKho (MaKho, TrangThai, NgayTao DESC);
CREATE INDEX IX_ChiTietPhieuXuat_SanPham   ON dbo.ChiTietPhieuXuat (MaSanPham);
CREATE INDEX IX_LichSuTonKho_Kho_SanPham_Ngay   ON dbo.LichSuTonKho (MaKho, MaSanPham, NgayTao DESC);

-- Giao hàng
CREATE INDEX IX_GiaoHang_NhanVienGiaoHang_TrangThai ON dbo.GiaoHang (MaNhanVienGiao, TrangThai);
CREATE INDEX IX_NhatKyGiaoHang_GiaoHang     ON dbo.NhatKyGiaoHang (MaGiaoHang, NgayTao);
GO
