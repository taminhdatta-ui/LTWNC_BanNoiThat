using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Models.Entities;

namespace Website_BánNộiThất.Data;

public class FurniturioDbContext : DbContext
{
    public FurniturioDbContext(DbContextOptions<FurniturioDbContext> options) : base(options) { }

    public DbSet<VaiTro> VaiTros => Set<VaiTro>();
    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
    public DbSet<KhachHang> KhachHangs => Set<KhachHang>();
    public DbSet<NhanVienGiaoHang> NhanVienGiaoHangs => Set<NhanVienGiaoHang>();
    public DbSet<NhanVienKho> NhanVienKhos => Set<NhanVienKho>();
    public DbSet<DiaChi> DiaChis => Set<DiaChi>();
    public DbSet<ThongBao> ThongBaos => Set<ThongBao>();
    public DbSet<DanhMuc> DanhMucs => Set<DanhMuc>();
    public DbSet<NhaCungCap> NhaCungCaps => Set<NhaCungCap>();
    public DbSet<SanPham> SanPhams => Set<SanPham>();
    public DbSet<HinhAnhSanPham> HinhAnhSanPhams => Set<HinhAnhSanPham>();
    public DbSet<DanhGia> DanhGias => Set<DanhGia>();
    public DbSet<GioHang> GioHangs => Set<GioHang>();
    public DbSet<ChiTietGioHang> ChiTietGioHangs => Set<ChiTietGioHang>();
    public DbSet<KhuyenMai> KhuyenMais => Set<KhuyenMai>();
    public DbSet<DonHang> DonHangs => Set<DonHang>();
    public DbSet<ChiTietDonHang> ChiTietDonHangs => Set<ChiTietDonHang>();
    public DbSet<LichSuTrangThaiDonHang> LichSuTrangThaiDonHangs => Set<LichSuTrangThaiDonHang>();
    public DbSet<ThanhToan> ThanhToans => Set<ThanhToan>();
    public DbSet<Kho> Khos => Set<Kho>();
    public DbSet<TonKho> TonKhos => Set<TonKho>();
    public DbSet<PhieuNhapKho> PhieuNhapKhos => Set<PhieuNhapKho>();
    public DbSet<ChiTietPhieuNhap> ChiTietPhieuNhaps => Set<ChiTietPhieuNhap>();
    public DbSet<PhieuXuatKho> PhieuXuatKhos => Set<PhieuXuatKho>();
    public DbSet<ChiTietPhieuXuat> ChiTietPhieuXuats => Set<ChiTietPhieuXuat>();
    public DbSet<LichSuTonKho> LichSuTonKhos => Set<LichSuTonKho>();
    public DbSet<GiaoHang> GiaoHangs => Set<GiaoHang>();
    public DbSet<NhatKyGiaoHang> NhatKyGiaoHangs => Set<NhatKyGiaoHang>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TonKho>().HasKey(t => new { t.MaKho, t.MaSanPham });

        modelBuilder.Entity<SanPham>()
            .Property(p => p.GiaBanCuoi)
            .HasComputedColumnSql("CAST(ROUND(GiaBan * (100 - PhanTramGiam) / 100, 0) AS DECIMAL(18,2))", stored: true);

        modelBuilder.Entity<ChiTietDonHang>()
            .Property(d => d.ThanhTien)
            .HasComputedColumnSql("(SoLuong * DonGia)", stored: true);

        modelBuilder.Entity<TonKho>()
            .Property(t => t.SoLuongKhaDung)
            .HasComputedColumnSql("(SoLuongTon - SoLuongGiuCho)", stored: true);

        modelBuilder.Entity<ChiTietPhieuNhap>()
            .Property(c => c.ThanhTien)
            .HasComputedColumnSql("(SoLuong * DonGiaNhap)", stored: true);

        modelBuilder.Entity<KhachHang>()
            .HasOne(k => k.NguoiDung)
            .WithOne(u => u.KhachHang)
            .HasForeignKey<KhachHang>(k => k.MaNguoiDung);

        modelBuilder.Entity<NhanVienGiaoHang>()
            .HasOne(nv => nv.NguoiDung)
            .WithOne(u => u.NhanVienGiaoHang)
            .HasForeignKey<NhanVienGiaoHang>(nv => nv.MaNguoiDung);

        modelBuilder.Entity<NhanVienKho>()
            .HasOne(nv => nv.NguoiDung)
            .WithOne(u => u.NhanVienKho)
            .HasForeignKey<NhanVienKho>(nv => nv.MaNguoiDung);

        modelBuilder.Entity<GioHang>()
            .HasOne(g => g.KhachHang)
            .WithOne(k => k.GioHang)
            .HasForeignKey<GioHang>(g => g.MaKhachHang);

        modelBuilder.Entity<GiaoHang>()
            .HasOne(g => g.DonHang)
            .WithOne(d => d.GiaoHang)
            .HasForeignKey<GiaoHang>(g => g.MaDonHang);

        modelBuilder.Entity<PhieuXuatKho>()
            .HasOne(p => p.DonHang)
            .WithOne(d => d.PhieuXuatKho)
            .HasForeignKey<PhieuXuatKho>(p => p.MaDonHang);

        // Triggers on KhachHang, NhanVienGiaoHang, NhanVienKho, DonHang
        modelBuilder.Entity<KhachHang>().ToTable(tb => tb.HasTrigger("trg_KhachHang_KiemTraVaiTro"));
        modelBuilder.Entity<NhanVienGiaoHang>().ToTable(tb => tb.HasTrigger("trg_NhanVienGiaoHang_KiemTraVaiTro"));
        modelBuilder.Entity<NhanVienKho>().ToTable(tb => tb.HasTrigger("trg_NhanVienKho_KiemTraVaiTro"));
        modelBuilder.Entity<DonHang>().ToTable(tb => tb.HasTrigger("trg_DonHang_XacNhanBoiQuanTri"));
    }
}
