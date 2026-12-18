using System;
using System.Collections.Generic;
using Website_BánNộiThất.Areas.Admin.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Data;

public partial class QuanLyNoiThatContext : DbContext
{
    public QuanLyNoiThatContext(DbContextOptions<QuanLyNoiThatContext> options)
        : base(options)
    {
    }

    public virtual DbSet<ChiTietDonHang> ChiTietDonHangs { get; set; }

    public virtual DbSet<ChiTietGioHang> ChiTietGioHangs { get; set; }

    public virtual DbSet<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; }

    public virtual DbSet<ChiTietPhieuXuat> ChiTietPhieuXuats { get; set; }

    public virtual DbSet<DanhGium> DanhGia { get; set; }

    public virtual DbSet<DanhMuc> DanhMucs { get; set; }

    public virtual DbSet<DiaChi> DiaChis { get; set; }

    public virtual DbSet<DonHang> DonHangs { get; set; }

    public virtual DbSet<GiaoHang> GiaoHangs { get; set; }

    public virtual DbSet<GioHang> GioHangs { get; set; }

    public virtual DbSet<HinhAnhSanPham> HinhAnhSanPhams { get; set; }

    public virtual DbSet<KhachHang> KhachHangs { get; set; }

    public virtual DbSet<Kho> Khos { get; set; }

    public virtual DbSet<KhuyenMai> KhuyenMais { get; set; }

    public virtual DbSet<LichSuTonKho> LichSuTonKhos { get; set; }

    public virtual DbSet<LichSuTrangThaiDonHang> LichSuTrangThaiDonHangs { get; set; }

    public virtual DbSet<NguoiDung> NguoiDungs { get; set; }

    public virtual DbSet<NhaCungCap> NhaCungCaps { get; set; }

    public virtual DbSet<NhanVienGiaoHang> NhanVienGiaoHangs { get; set; }

    public virtual DbSet<NhanVienKho> NhanVienKhos { get; set; }

    public virtual DbSet<NhatKyGiaoHang> NhatKyGiaoHangs { get; set; }

    public virtual DbSet<PhieuNhapKho> PhieuNhapKhos { get; set; }

    public virtual DbSet<PhieuXuatKho> PhieuXuatKhos { get; set; }

    public virtual DbSet<SanPham> SanPhams { get; set; }

    public virtual DbSet<ThanhToan> ThanhToans { get; set; }

    public virtual DbSet<ThongBao> ThongBaos { get; set; }

    public virtual DbSet<TonKho> TonKhos { get; set; }

    public virtual DbSet<VaiTro> VaiTros { get; set; }

    public virtual DbSet<VwDanhMucSanPham> VwDanhMucSanPhams { get; set; }

    public virtual DbSet<VwDoanhThuTheoNgay> VwDoanhThuTheoNgays { get; set; }

    public virtual DbSet<VwDonCanChuanBi> VwDonCanChuanBis { get; set; }

    public virtual DbSet<VwDonCanGiao> VwDonCanGiaos { get; set; }

    public virtual DbSet<VwHangSapHet> VwHangSapHets { get; set; }

    public virtual DbSet<VwTongQuanDonHang> VwTongQuanDonHangs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.UseCollation("Vietnamese_100_CI_AS");

        modelBuilder.Entity<ChiTietDonHang>(entity =>
        {
            entity.Property(e => e.ThanhTien).HasComputedColumnSql("([SoLuong]*[DonGia])", true);

            entity.HasOne(d => d.MaDonHangNavigation).WithMany(p => p.ChiTietDonHangs).HasConstraintName("FK_ChiTietDonHang_DonHang");

            entity.HasOne(d => d.MaSanPhamNavigation).WithMany(p => p.ChiTietDonHangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ChiTietDonHang_SanPham");
        });

        modelBuilder.Entity<ChiTietGioHang>(entity =>
        {
            entity.Property(e => e.NgayThem).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.SoLuong).HasDefaultValue(1);

            entity.HasOne(d => d.MaGioHangNavigation).WithMany(p => p.ChiTietGioHangs).HasConstraintName("FK_ChiTietGioHang_GioHang");

            entity.HasOne(d => d.MaSanPhamNavigation).WithMany(p => p.ChiTietGioHangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ChiTietGioHang_SanPham");
        });

        modelBuilder.Entity<ChiTietPhieuNhap>(entity =>
        {
            entity.Property(e => e.ThanhTien).HasComputedColumnSql("([SoLuong]*[DonGiaNhap])", true);

            entity.HasOne(d => d.MaPhieuNhapNavigation).WithMany(p => p.ChiTietPhieuNhaps).HasConstraintName("FK_ChiTietPhieuNhap_PhieuNhap");

            entity.HasOne(d => d.MaSanPhamNavigation).WithMany(p => p.ChiTietPhieuNhaps)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ChiTietPhieuNhap_SanPham");
        });

        modelBuilder.Entity<ChiTietPhieuXuat>(entity =>
        {
            entity.HasOne(d => d.MaPhieuXuatNavigation).WithMany(p => p.ChiTietPhieuXuats).HasConstraintName("FK_ChiTietPhieuXuat_PhieuXuat");

            entity.HasOne(d => d.MaSanPhamNavigation).WithMany(p => p.ChiTietPhieuXuats)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ChiTietPhieuXuat_SanPham");
        });

        modelBuilder.Entity<DanhGium>(entity =>
        {
            entity.Property(e => e.HienThi).HasDefaultValue(true);
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.MaKhachHangNavigation).WithMany(p => p.DanhGia)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DanhGia_KhachHang");

            entity.HasOne(d => d.MaSanPhamNavigation).WithMany(p => p.DanhGia)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DanhGia_SanPham");
        });

        modelBuilder.Entity<DanhMuc>(entity =>
        {
            entity.Property(e => e.HoatDong).HasDefaultValue(true);

            entity.HasOne(d => d.MaDanhMucChaNavigation).WithMany(p => p.InverseMaDanhMucChaNavigation).HasConstraintName("FK_DanhMuc_Cha");
        });

        modelBuilder.Entity<DiaChi>(entity =>
        {
            entity.HasIndex(e => e.MaKhachHang, "UX_DiaChi_MacDinh_MoiKhachHang")
                .IsUnique()
                .HasFilter("([LaMacDinh]=(1))");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.MaKhachHangNavigation).WithOne(p => p.DiaChi).HasConstraintName("FK_DiaChi_KhachHang");
        });

        modelBuilder.Entity<DonHang>(entity =>
        {
            entity.ToTable("DonHang", tb => tb.HasTrigger("trg_DonHang_XacNhanBoiQuanTri"));

            entity.HasIndex(e => e.MaKhuyenMai, "IX_DonHang_KhuyenMai").HasFilter("([MaKhuyenMai] IS NOT NULL)");

            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.PhuongThucThanhToan).HasDefaultValue("COD");

            entity.HasOne(d => d.MaKhachHangNavigation).WithMany(p => p.DonHangs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DonHang_KhachHang");

            entity.HasOne(d => d.MaKhuyenMaiNavigation).WithMany(p => p.DonHangs).HasConstraintName("FK_DonHang_KhuyenMai");

            entity.HasOne(d => d.NguoiXacNhanNavigation).WithMany(p => p.DonHangs).HasConstraintName("FK_DonHang_NguoiXacNhan");
        });

        modelBuilder.Entity<GiaoHang>(entity =>
        {
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.MaDonHangNavigation).WithOne(p => p.GiaoHang)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GiaoHang_DonHang");

            entity.HasOne(d => d.MaNhanVienGiaoNavigation).WithMany(p => p.GiaoHangs).HasConstraintName("FK_GiaoHang_NhanVienGiaoHang");

            entity.HasOne(d => d.NguoiPhanCongNavigation).WithMany(p => p.GiaoHangs).HasConstraintName("FK_GiaoHang_NguoiPhanCong");
        });

        modelBuilder.Entity<GioHang>(entity =>
        {
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.MaKhachHangNavigation).WithOne(p => p.GioHang)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GioHang_KhachHang");
        });

        modelBuilder.Entity<HinhAnhSanPham>(entity =>
        {
            entity.HasIndex(e => e.MaSanPham, "UX_HinhAnhSanPham_AnhChinh_MoiSanPham")
                .IsUnique()
                .HasFilter("([LaAnhChinh]=(1))");

            entity.HasOne(d => d.MaSanPhamNavigation)
                .WithMany(p => p.HinhAnhSanPhams)
                .HasForeignKey(d => d.MaSanPham)
                .HasConstraintName("FK_HinhAnhSanPham_SanPham");
        });

        modelBuilder.Entity<KhachHang>(entity =>
        {
            entity.ToTable("KhachHang", tb => tb.HasTrigger("trg_KhachHang_KiemTraVaiTro"));

            entity.Property(e => e.MaNguoiDung).ValueGeneratedNever();
            entity.Property(e => e.GioiTinh).IsFixedLength();

            entity.HasOne(d => d.MaNguoiDungNavigation).WithOne(p => p.KhachHang)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_KhachHang_NguoiDung");
        });

        modelBuilder.Entity<Kho>(entity =>
        {
            entity.Property(e => e.HoatDong).HasDefaultValue(true);
        });

        modelBuilder.Entity<KhuyenMai>(entity =>
        {
            entity.Property(e => e.HoatDong).HasDefaultValue(true);
        });

        modelBuilder.Entity<LichSuTonKho>(entity =>
        {
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.MaKhoNavigation).WithMany(p => p.LichSuTonKhos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichSuTonKho_Kho");

            entity.HasOne(d => d.MaSanPhamNavigation).WithMany(p => p.LichSuTonKhos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichSuTonKho_SanPham");

            entity.HasOne(d => d.NguoiTaoNavigation).WithMany(p => p.LichSuTonKhos).HasConstraintName("FK_LichSuTonKho_NguoiDung");
        });

        modelBuilder.Entity<LichSuTrangThaiDonHang>(entity =>
        {
            entity.Property(e => e.NgayThayDoi).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.MaDonHangNavigation).WithMany(p => p.LichSuTrangThaiDonHangs).HasConstraintName("FK_LichSuTrangThaiDonHang_DonHang");

            entity.HasOne(d => d.NguoiThayDoiNavigation).WithMany(p => p.LichSuTrangThaiDonHangs).HasConstraintName("FK_LichSuTrangThaiDonHang_NguoiDung");
        });

        modelBuilder.Entity<NguoiDung>(entity =>
        {
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.TrangThai).HasDefaultValue((byte)1);

            entity.HasOne(d => d.MaVaiTroNavigation).WithMany(p => p.NguoiDungs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_NguoiDung_VaiTro");
        });

        modelBuilder.Entity<NhaCungCap>(entity =>
        {
            entity.Property(e => e.HoatDong).HasDefaultValue(true);
        });

        modelBuilder.Entity<NhanVienGiaoHang>(entity =>
        {
            entity.ToTable("NhanVienGiaoHang", tb => tb.HasTrigger("trg_NhanVienGiaoHang_KiemTraVaiTro"));

            entity.Property(e => e.MaNguoiDung).ValueGeneratedNever();
            entity.Property(e => e.NgayVaoLam).HasDefaultValueSql("(CONVERT([date],sysdatetime()))");
            entity.Property(e => e.TrangThaiLamViec).HasDefaultValue((byte)1);

            entity.HasOne(d => d.MaNguoiDungNavigation).WithOne(p => p.NhanVienGiaoHang)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_NhanVienGiaoHang_NguoiDung");
        });

        modelBuilder.Entity<NhanVienKho>(entity =>
        {
            entity.ToTable("NhanVienKho", tb => tb.HasTrigger("trg_NhanVienKho_KiemTraVaiTro"));

            entity.Property(e => e.MaNguoiDung).ValueGeneratedNever();
            entity.Property(e => e.NgayVaoLam).HasDefaultValueSql("(CONVERT([date],sysdatetime()))");

            entity.HasOne(d => d.MaKhoNavigation).WithMany(p => p.NhanVienKhos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_NhanVienKho_Kho");

            entity.HasOne(d => d.MaNguoiDungNavigation).WithOne(p => p.NhanVienKho)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_NhanVienKho_NguoiDung");
        });

        modelBuilder.Entity<NhatKyGiaoHang>(entity =>
        {
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.MaGiaoHangNavigation).WithMany(p => p.NhatKyGiaoHangs).HasConstraintName("FK_NhatKyGiaoHang_GiaoHang");

            entity.HasOne(d => d.NguoiTaoNavigation).WithMany(p => p.NhatKyGiaoHangs).HasConstraintName("FK_NhatKyGiaoHang_NguoiDung");
        });

        modelBuilder.Entity<PhieuNhapKho>(entity =>
        {
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.MaKhoNavigation).WithMany(p => p.PhieuNhapKhos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PhieuNhapKho_Kho");

            entity.HasOne(d => d.MaNhaCungCapNavigation).WithMany(p => p.PhieuNhapKhos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PhieuNhapKho_NhaCungCap");

            entity.HasOne(d => d.NguoiTaoNavigation).WithMany(p => p.PhieuNhapKhos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PhieuNhapKho_NguoiDung");
        });

        modelBuilder.Entity<PhieuXuatKho>(entity =>
        {
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.MaDonHangNavigation).WithOne(p => p.PhieuXuatKho)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PhieuXuatKho_DonHang");

            entity.HasOne(d => d.MaKhoNavigation).WithMany(p => p.PhieuXuatKhos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PhieuXuatKho_Kho");

            entity.HasOne(d => d.NguoiTaoNavigation).WithMany(p => p.PhieuXuatKhos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PhieuXuatKho_NguoiDung");
        });

        modelBuilder.Entity<SanPham>(entity =>
        {
            entity.Property(e => e.BaoHanhThang).HasDefaultValue(12);
            entity.Property(e => e.GiaBanCuoi).HasComputedColumnSql("(CONVERT([decimal](18,2),round(([GiaBan]*((100)-[PhanTramGiam]))/(100),(0))))", true);
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.TrangThai).HasDefaultValue((byte)1);

            entity.HasOne(d => d.MaDanhMucNavigation).WithMany(p => p.SanPhams)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SanPham_DanhMuc");

            entity.HasOne(d => d.MaNhaCungCapNavigation).WithMany(p => p.SanPhams).HasConstraintName("FK_SanPham_NhaCungCap");
        });

        modelBuilder.Entity<ThanhToan>(entity =>
        {
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.MaDonHangNavigation).WithMany(p => p.ThanhToans)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ThanhToan_DonHang");
        });

        modelBuilder.Entity<ThongBao>(entity =>
        {
            entity.Property(e => e.NgayTao).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.MaNguoiDungNavigation).WithMany(p => p.ThongBaos).HasConstraintName("FK_ThongBao_NguoiDung");
        });

        modelBuilder.Entity<TonKho>(entity =>
        {
            entity.Property(e => e.MucTonToiThieu).HasDefaultValue(5);
            entity.Property(e => e.NgayCapNhat).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.SoLuongKhaDung).HasComputedColumnSql("([SoLuongTon]-[SoLuongGiuCho])", true);

            entity.HasOne(d => d.MaKhoNavigation).WithMany(p => p.TonKhos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TonKho_Kho");

            entity.HasOne(d => d.MaSanPhamNavigation).WithMany(p => p.TonKhos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TonKho_SanPham");
        });

        modelBuilder.Entity<VwDanhMucSanPham>(entity =>
        {
            entity.ToView("vw_DanhMucSanPham");
        });

        modelBuilder.Entity<VwDoanhThuTheoNgay>(entity =>
        {
            entity.ToView("vw_DoanhThuTheoNgay");
        });

        modelBuilder.Entity<VwDonCanChuanBi>(entity =>
        {
            entity.ToView("vw_DonCanChuanBi");
        });

        modelBuilder.Entity<VwDonCanGiao>(entity =>
        {
            entity.ToView("vw_DonCanGiao");
        });

        modelBuilder.Entity<VwHangSapHet>(entity =>
        {
            entity.ToView("vw_HangSapHet");
        });

        modelBuilder.Entity<VwTongQuanDonHang>(entity =>
        {
            entity.ToView("vw_TongQuanDonHang");
        });
        modelBuilder.HasSequence<int>("SeqMaDonHang");

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
