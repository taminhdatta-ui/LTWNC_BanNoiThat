using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("ChiTietPhieuNhap")]
[Index("MaSanPham", Name = "IX_ChiTietPhieuNhap_SanPham")]
[Index("MaPhieuNhap", "MaSanPham", Name = "UQ_ChiTietPhieuNhap_PhieuNhap_SanPham", IsUnique = true)]
public partial class ChiTietPhieuNhap
{
    [Key]
    public int MaChiTiet { get; set; }

    public int MaPhieuNhap { get; set; }

    public int MaSanPham { get; set; }

    public int SoLuong { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal DonGiaNhap { get; set; }

    [Column(TypeName = "decimal(29, 2)")]
    public decimal? ThanhTien { get; set; }

    [ForeignKey("MaPhieuNhap")]
    [InverseProperty("ChiTietPhieuNhaps")]
    public virtual PhieuNhapKho MaPhieuNhapNavigation { get; set; } = null!;

    [ForeignKey("MaSanPham")]
    [InverseProperty("ChiTietPhieuNhaps")]
    public virtual SanPham MaSanPhamNavigation { get; set; } = null!;
}
