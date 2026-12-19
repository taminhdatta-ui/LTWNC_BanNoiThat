using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("GiaoHang")]
[Index("MaNhanVienGiao", "TrangThai", Name = "IX_GiaoHang_NhanVienGiaoHang_TrangThai")]
[Index("MaDonHang", Name = "UQ_GiaoHang_MaDonHang", IsUnique = true)]
public partial class GiaoHang
{
    [Key]
    public int MaGiaoHang { get; set; }

    public int MaDonHang { get; set; }

    public int? MaNhanVienGiao { get; set; }

    public int? NguoiPhanCong { get; set; }

    public byte TrangThai { get; set; }

    public DateOnly? NgayGiaoDuKien { get; set; }

    [Precision(0)]
    public DateTime? NgayPhanCong { get; set; }

    [Precision(0)]
    public DateTime? NgayLayHang { get; set; }

    [Precision(0)]
    public DateTime? NgayGiaoXong { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TienThuHo { get; set; }

    public bool DaThuHo { get; set; }

    [StringLength(500)]
    public string? LyDoThatBai { get; set; }

    [StringLength(500)]
    [Unicode(false)]
    public string? AnhXacNhan { get; set; }

    [StringLength(500)]
    public string? GhiChu { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }

    [ForeignKey("MaDonHang")]
    [InverseProperty("GiaoHang")]
    public virtual DonHang MaDonHangNavigation { get; set; } = null!;

    [ForeignKey("MaNhanVienGiao")]
    [InverseProperty("GiaoHangs")]
    public virtual NhanVienGiaoHang? MaNhanVienGiaoNavigation { get; set; }

    [ForeignKey("NguoiPhanCong")]
    [InverseProperty("GiaoHangs")]
    public virtual NguoiDung? NguoiPhanCongNavigation { get; set; }

    [InverseProperty("MaGiaoHangNavigation")]
    public virtual ICollection<NhatKyGiaoHang> NhatKyGiaoHangs { get; set; } = new List<NhatKyGiaoHang>();
}
