using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("HinhAnhSanPham")]
[Index("MaSanPham", Name = "IX_HinhAnhSanPham_SanPham")]
public partial class HinhAnhSanPham
{
    [Key]
    public int MaHinhAnh { get; set; }

    public int MaSanPham { get; set; }

    [StringLength(500)]
    [Unicode(false)]
    public string DuongDanAnh { get; set; } = null!;

    public bool LaAnhChinh { get; set; }

    public int ThuTuHienThi { get; set; }

    [ForeignKey("MaSanPham")]
    [InverseProperty("HinhAnhSanPhams")]
    public virtual SanPham MaSanPhamNavigation { get; set; } = null!;
}
