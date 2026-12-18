using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("NhaCungCap")]
public partial class NhaCungCap
{
    [Key]
    public int MaNhaCungCap { get; set; }

    [StringLength(150)]
    public string TenNhaCungCap { get; set; } = null!;

    [StringLength(100)]
    public string? NguoiLienHe { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string? SoDienThoai { get; set; }

    [StringLength(150)]
    [Unicode(false)]
    public string? Email { get; set; }

    [StringLength(300)]
    public string? DiaChi { get; set; }

    public bool HoatDong { get; set; }

    [InverseProperty("MaNhaCungCapNavigation")]
    public virtual ICollection<PhieuNhapKho> PhieuNhapKhos { get; set; } = new List<PhieuNhapKho>();

    [InverseProperty("MaNhaCungCapNavigation")]
    public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
}
