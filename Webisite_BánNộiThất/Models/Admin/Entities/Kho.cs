using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("Kho")]
[Index("TenKho", Name = "UQ_Kho_Ten", IsUnique = true)]
public partial class Kho
{
    [Key]
    public int MaKho { get; set; }

    [StringLength(100)]
    public string TenKho { get; set; } = null!;

    [StringLength(300)]
    public string DiaChi { get; set; } = null!;

    [StringLength(15)]
    [Unicode(false)]
    public string? SoDienThoai { get; set; }

    public bool HoatDong { get; set; }

    [InverseProperty("MaKhoNavigation")]
    public virtual ICollection<LichSuTonKho> LichSuTonKhos { get; set; } = new List<LichSuTonKho>();

    [InverseProperty("MaKhoNavigation")]
    public virtual ICollection<NhanVienKho> NhanVienKhos { get; set; } = new List<NhanVienKho>();

    [InverseProperty("MaKhoNavigation")]
    public virtual ICollection<PhieuNhapKho> PhieuNhapKhos { get; set; } = new List<PhieuNhapKho>();

    [InverseProperty("MaKhoNavigation")]
    public virtual ICollection<PhieuXuatKho> PhieuXuatKhos { get; set; } = new List<PhieuXuatKho>();

    [InverseProperty("MaKhoNavigation")]
    public virtual ICollection<TonKho> TonKhos { get; set; } = new List<TonKho>();
}
