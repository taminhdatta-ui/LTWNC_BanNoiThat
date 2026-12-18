using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("NhanVienGiaoHang")]
[Index("MaNhanVien", Name = "UQ_NhanVienGiaoHang_MaNhanVien", IsUnique = true)]
public partial class NhanVienGiaoHang
{
    [Key]
    public int MaNguoiDung { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string MaNhanVien { get; set; } = null!;

    [StringLength(50)]
    public string? LoaiXe { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string? BienSoXe { get; set; }

    public DateOnly NgayVaoLam { get; set; }

    public byte TrangThaiLamViec { get; set; }

    [InverseProperty("MaNhanVienGiaoNavigation")]
    public virtual ICollection<GiaoHang> GiaoHangs { get; set; } = new List<GiaoHang>();

    [ForeignKey("MaNguoiDung")]
    [InverseProperty("NhanVienGiaoHang")]
    public virtual NguoiDung MaNguoiDungNavigation { get; set; } = null!;
}
