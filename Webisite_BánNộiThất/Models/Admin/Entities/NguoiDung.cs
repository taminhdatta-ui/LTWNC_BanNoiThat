using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("NguoiDung")]
[Index("MaVaiTro", Name = "IX_NguoiDung_MaVaiTro")]
[Index("Email", Name = "UQ_NguoiDung_Email", IsUnique = true)]
[Index("SoDienThoai", Name = "UQ_NguoiDung_SoDienThoai", IsUnique = true)]
public partial class NguoiDung
{
    [Key]
    public int MaNguoiDung { get; set; }

    public int MaVaiTro { get; set; }

    [StringLength(150)]
    [Unicode(false)]
    public string Email { get; set; } = null!;

    [StringLength(255)]
    [Unicode(false)]
    public string MatKhauMaHoa { get; set; } = null!;

    [StringLength(100)]
    public string HoTen { get; set; } = null!;

    [StringLength(15)]
    [Unicode(false)]
    public string SoDienThoai { get; set; } = null!;

    [StringLength(500)]
    [Unicode(false)]
    public string? AnhDaiDien { get; set; }

    public byte TrangThai { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }

    [Precision(0)]
    public DateTime? NgayCapNhat { get; set; }

    [Precision(0)]
    public DateTime? LanDangNhapCuoi { get; set; }

    [InverseProperty("NguoiXacNhanNavigation")]
    public virtual ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();

    [InverseProperty("NguoiPhanCongNavigation")]
    public virtual ICollection<GiaoHang> GiaoHangs { get; set; } = new List<GiaoHang>();

    [InverseProperty("MaNguoiDungNavigation")]
    public virtual KhachHang? KhachHang { get; set; }

    [InverseProperty("NguoiTaoNavigation")]
    public virtual ICollection<LichSuTonKho> LichSuTonKhos { get; set; } = new List<LichSuTonKho>();

    [InverseProperty("NguoiThayDoiNavigation")]
    public virtual ICollection<LichSuTrangThaiDonHang> LichSuTrangThaiDonHangs { get; set; } = new List<LichSuTrangThaiDonHang>();

    [ForeignKey("MaVaiTro")]
    [InverseProperty("NguoiDungs")]
    public virtual VaiTro MaVaiTroNavigation { get; set; } = null!;

    [InverseProperty("MaNguoiDungNavigation")]
    public virtual NhanVienGiaoHang? NhanVienGiaoHang { get; set; }

    [InverseProperty("MaNguoiDungNavigation")]
    public virtual NhanVienKho? NhanVienKho { get; set; }

    [InverseProperty("NguoiTaoNavigation")]
    public virtual ICollection<NhatKyGiaoHang> NhatKyGiaoHangs { get; set; } = new List<NhatKyGiaoHang>();

    [InverseProperty("MaNguoiDungNavigation")]
    public virtual ICollection<ThongBao> ThongBaos { get; set; } = new List<ThongBao>();
}
