using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("ChiTietPhieuXuat")]
[Index("MaSanPham", Name = "IX_ChiTietPhieuXuat_SanPham")]
[Index("MaPhieuXuat", "MaSanPham", Name = "UQ_ChiTietPhieuXuat_PhieuXuat_SanPham", IsUnique = true)]
public partial class ChiTietPhieuXuat
{
    [Key]
    public int MaChiTiet { get; set; }

    public int MaPhieuXuat { get; set; }

    public int MaSanPham { get; set; }

    public int SoLuong { get; set; }

    [ForeignKey("MaPhieuXuat")]
    [InverseProperty("ChiTietPhieuXuats")]
    public virtual PhieuXuatKho MaPhieuXuatNavigation { get; set; } = null!;

    [ForeignKey("MaSanPham")]
    [InverseProperty("ChiTietPhieuXuats")]
    public virtual SanPham MaSanPhamNavigation { get; set; } = null!;
}
