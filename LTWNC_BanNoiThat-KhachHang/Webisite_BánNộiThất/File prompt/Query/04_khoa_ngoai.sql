/* =====================================================================
   04 - KHÓA NGOẠI (FOREIGN KEY)
   Quy ước: mặc định NO ACTION (dùng xóa mềm); CASCADE chỉ dùng cho
   bảng chi tiết con thuộc hẳn về bảng cha.
   ===================================================================== */
USE QuanLyNoiThatDB;
GO

/* ---------------- Tài khoản ---------------- */
ALTER TABLE dbo.NguoiDung
    ADD CONSTRAINT FK_NguoiDung_VaiTro FOREIGN KEY (MaVaiTro) REFERENCES dbo.VaiTro (MaVaiTro);

ALTER TABLE dbo.KhachHang
    ADD CONSTRAINT FK_KhachHang_NguoiDung FOREIGN KEY (MaNguoiDung) REFERENCES dbo.NguoiDung (MaNguoiDung);

ALTER TABLE dbo.NhanVienGiaoHang
    ADD CONSTRAINT FK_NhanVienGiaoHang_NguoiDung FOREIGN KEY (MaNguoiDung) REFERENCES dbo.NguoiDung (MaNguoiDung);

ALTER TABLE dbo.NhanVienKho
    ADD CONSTRAINT FK_NhanVienKho_NguoiDung      FOREIGN KEY (MaNguoiDung)      REFERENCES dbo.NguoiDung (MaNguoiDung),
        CONSTRAINT FK_NhanVienKho_Kho FOREIGN KEY (MaKho) REFERENCES dbo.Kho (MaKho);

ALTER TABLE dbo.DiaChi
    ADD CONSTRAINT FK_DiaChi_KhachHang FOREIGN KEY (MaKhachHang) REFERENCES dbo.KhachHang (MaNguoiDung) ON DELETE CASCADE;

ALTER TABLE dbo.ThongBao
    ADD CONSTRAINT FK_ThongBao_NguoiDung FOREIGN KEY (MaNguoiDung) REFERENCES dbo.NguoiDung (MaNguoiDung) ON DELETE CASCADE;

/* ---------------- Sản phẩm ---------------- */
ALTER TABLE dbo.DanhMuc
    ADD CONSTRAINT FK_DanhMuc_Cha FOREIGN KEY (MaDanhMucCha) REFERENCES dbo.DanhMuc (MaDanhMuc);

ALTER TABLE dbo.SanPham
    ADD CONSTRAINT FK_SanPham_DanhMuc FOREIGN KEY (MaDanhMuc) REFERENCES dbo.DanhMuc (MaDanhMuc),
        CONSTRAINT FK_SanPham_NhaCungCap  FOREIGN KEY (MaNhaCungCap) REFERENCES dbo.NhaCungCap (MaNhaCungCap);

ALTER TABLE dbo.HinhAnhSanPham
    ADD CONSTRAINT FK_HinhAnhSanPham_SanPham FOREIGN KEY (MaSanPham) REFERENCES dbo.SanPham (MaSanPham) ON DELETE CASCADE;

ALTER TABLE dbo.DanhGia
    ADD CONSTRAINT FK_DanhGia_SanPham  FOREIGN KEY (MaSanPham)  REFERENCES dbo.SanPham (MaSanPham),
        CONSTRAINT FK_DanhGia_KhachHang FOREIGN KEY (MaKhachHang) REFERENCES dbo.KhachHang (MaNguoiDung);

/* ---------------- Giỏ hàng ---------------- */
ALTER TABLE dbo.GioHang
    ADD CONSTRAINT FK_GioHang_KhachHang FOREIGN KEY (MaKhachHang) REFERENCES dbo.KhachHang (MaNguoiDung);

ALTER TABLE dbo.ChiTietGioHang
    ADD CONSTRAINT FK_ChiTietGioHang_GioHang    FOREIGN KEY (MaGioHang)    REFERENCES dbo.GioHang (MaGioHang) ON DELETE CASCADE,
        CONSTRAINT FK_ChiTietGioHang_SanPham FOREIGN KEY (MaSanPham) REFERENCES dbo.SanPham (MaSanPham);

/* ---------------- Đơn hàng ---------------- */
ALTER TABLE dbo.DonHang
    ADD CONSTRAINT FK_DonHang_KhachHang   FOREIGN KEY (MaKhachHang)  REFERENCES dbo.KhachHang (MaNguoiDung),
        CONSTRAINT FK_DonHang_KhuyenMai     FOREIGN KEY (MaKhuyenMai)    REFERENCES dbo.KhuyenMai (MaKhuyenMai),
        CONSTRAINT FK_DonHang_NguoiXacNhan FOREIGN KEY (NguoiXacNhan) REFERENCES dbo.NguoiDung (MaNguoiDung);

ALTER TABLE dbo.ChiTietDonHang
    ADD CONSTRAINT FK_ChiTietDonHang_DonHang   FOREIGN KEY (MaDonHang)   REFERENCES dbo.DonHang (MaDonHang) ON DELETE CASCADE,
        CONSTRAINT FK_ChiTietDonHang_SanPham FOREIGN KEY (MaSanPham) REFERENCES dbo.SanPham (MaSanPham);

ALTER TABLE dbo.LichSuTrangThaiDonHang
    ADD CONSTRAINT FK_LichSuTrangThaiDonHang_DonHang FOREIGN KEY (MaDonHang)   REFERENCES dbo.DonHang (MaDonHang) ON DELETE CASCADE,
        CONSTRAINT FK_LichSuTrangThaiDonHang_NguoiDung  FOREIGN KEY (NguoiThayDoi) REFERENCES dbo.NguoiDung (MaNguoiDung);

ALTER TABLE dbo.ThanhToan
    ADD CONSTRAINT FK_ThanhToan_DonHang FOREIGN KEY (MaDonHang) REFERENCES dbo.DonHang (MaDonHang);

/* ---------------- Kho ---------------- */
ALTER TABLE dbo.TonKho
    ADD CONSTRAINT FK_TonKho_Kho FOREIGN KEY (MaKho) REFERENCES dbo.Kho (MaKho),
        CONSTRAINT FK_TonKho_SanPham   FOREIGN KEY (MaSanPham)   REFERENCES dbo.SanPham (MaSanPham);

ALTER TABLE dbo.PhieuNhapKho
    ADD CONSTRAINT FK_PhieuNhapKho_NhaCungCap  FOREIGN KEY (MaNhaCungCap)  REFERENCES dbo.NhaCungCap (MaNhaCungCap),
        CONSTRAINT FK_PhieuNhapKho_Kho FOREIGN KEY (MaKho) REFERENCES dbo.Kho (MaKho),
        CONSTRAINT FK_PhieuNhapKho_NguoiDung      FOREIGN KEY (NguoiTao)   REFERENCES dbo.NhanVienKho (MaNguoiDung);

ALTER TABLE dbo.ChiTietPhieuNhap
    ADD CONSTRAINT FK_ChiTietPhieuNhap_PhieuNhap FOREIGN KEY (MaPhieuNhap) REFERENCES dbo.PhieuNhapKho (MaPhieuNhap) ON DELETE CASCADE,
        CONSTRAINT FK_ChiTietPhieuNhap_SanPham FOREIGN KEY (MaSanPham) REFERENCES dbo.SanPham (MaSanPham);

ALTER TABLE dbo.PhieuXuatKho
    ADD CONSTRAINT FK_PhieuXuatKho_DonHang     FOREIGN KEY (MaDonHang)     REFERENCES dbo.DonHang (MaDonHang),
        CONSTRAINT FK_PhieuXuatKho_Kho FOREIGN KEY (MaKho) REFERENCES dbo.Kho (MaKho),
        CONSTRAINT FK_PhieuXuatKho_NguoiDung      FOREIGN KEY (NguoiTao)   REFERENCES dbo.NhanVienKho (MaNguoiDung);

ALTER TABLE dbo.ChiTietPhieuXuat
    ADD CONSTRAINT FK_ChiTietPhieuXuat_PhieuXuat   FOREIGN KEY (MaPhieuXuat)   REFERENCES dbo.PhieuXuatKho (MaPhieuXuat) ON DELETE CASCADE,
        CONSTRAINT FK_ChiTietPhieuXuat_SanPham FOREIGN KEY (MaSanPham) REFERENCES dbo.SanPham (MaSanPham);

ALTER TABLE dbo.LichSuTonKho
    ADD CONSTRAINT FK_LichSuTonKho_Kho FOREIGN KEY (MaKho) REFERENCES dbo.Kho (MaKho),
        CONSTRAINT FK_LichSuTonKho_SanPham   FOREIGN KEY (MaSanPham)   REFERENCES dbo.SanPham (MaSanPham),
        CONSTRAINT FK_LichSuTonKho_NguoiDung      FOREIGN KEY (NguoiTao)   REFERENCES dbo.NguoiDung (MaNguoiDung);

/* ---------------- Giao hàng ---------------- */
ALTER TABLE dbo.GiaoHang
    ADD CONSTRAINT FK_GiaoHang_DonHang     FOREIGN KEY (MaDonHang)    REFERENCES dbo.DonHang (MaDonHang),
        CONSTRAINT FK_GiaoHang_NhanVienGiaoHang   FOREIGN KEY (MaNhanVienGiao)  REFERENCES dbo.NhanVienGiaoHang (MaNguoiDung),
        CONSTRAINT FK_GiaoHang_NguoiPhanCong FOREIGN KEY (NguoiPhanCong) REFERENCES dbo.NguoiDung (MaNguoiDung);

ALTER TABLE dbo.NhatKyGiaoHang
    ADD CONSTRAINT FK_NhatKyGiaoHang_GiaoHang FOREIGN KEY (MaGiaoHang) REFERENCES dbo.GiaoHang (MaGiaoHang) ON DELETE CASCADE,
        CONSTRAINT FK_NhatKyGiaoHang_NguoiDung      FOREIGN KEY (NguoiTao)  REFERENCES dbo.NguoiDung (MaNguoiDung);
GO
