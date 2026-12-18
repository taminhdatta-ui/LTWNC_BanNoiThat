using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Index("MaSanPham", Name = "IX_DanhGia_SanPham")]
[Index("MaSanPham", "MaKhachHang", Name = "UQ_DanhGia_SanPham_KhachHang", IsUnique = true)]
public partial class DanhGium
{
    [Key]
    public int MaDanhGia { get; set; }

    public int MaSanPham { get; set; }

    public int MaKhachHang { get; set; }

    public byte SoSao { get; set; }

    [StringLength(1000)]
    public string? BinhLuan { get; set; }

    public bool HienThi { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }

    [ForeignKey("MaKhachHang")]
    [InverseProperty("DanhGia")]
    public virtual KhachHang MaKhachHangNavigation { get; set; } = null!;

    [ForeignKey("MaSanPham")]
    [InverseProperty("DanhGia")]
    public virtual SanPham MaSanPhamNavigation { get; set; } = null!;
}
