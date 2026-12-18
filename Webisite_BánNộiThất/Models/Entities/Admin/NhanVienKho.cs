using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("NhanVienKho")]
[Index("MaKho", Name = "IX_NhanVienKho_Kho")]
[Index("MaNhanVien", Name = "UQ_NhanVienKho_Ma", IsUnique = true)]
public partial class NhanVienKho
{
    [Key]
    public int MaNguoiDung { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string MaNhanVien { get; set; } = null!;

    public int MaKho { get; set; }

    [StringLength(50)]
    public string? ChucVu { get; set; }

    public DateOnly NgayVaoLam { get; set; }

    [ForeignKey("MaKho")]
    [InverseProperty("NhanVienKhos")]
    public virtual Kho MaKhoNavigation { get; set; } = null!;

    [ForeignKey("MaNguoiDung")]
    [InverseProperty("NhanVienKho")]
    public virtual NguoiDung MaNguoiDungNavigation { get; set; } = null!;

    [InverseProperty("NguoiTaoNavigation")]
    public virtual ICollection<PhieuNhapKho> PhieuNhapKhos { get; set; } = new List<PhieuNhapKho>();

    [InverseProperty("NguoiTaoNavigation")]
    public virtual ICollection<PhieuXuatKho> PhieuXuatKhos { get; set; } = new List<PhieuXuatKho>();
}
