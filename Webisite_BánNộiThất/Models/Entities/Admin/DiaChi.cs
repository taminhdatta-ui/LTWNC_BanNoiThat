using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("DiaChi")]
[Index("MaKhachHang", Name = "IX_DiaChi_MaKhachHang")]
public partial class DiaChi
{
    [Key]
    public int MaDiaChi { get; set; }

    public int MaKhachHang { get; set; }

    [StringLength(100)]
    public string TenNguoiNhan { get; set; } = null!;

    [StringLength(15)]
    [Unicode(false)]
    public string SdtNguoiNhan { get; set; } = null!;

    [StringLength(100)]
    public string TinhThanh { get; set; } = null!;

    [StringLength(100)]
    public string QuanHuyen { get; set; } = null!;

    [StringLength(100)]
    public string PhuongXa { get; set; } = null!;

    [StringLength(200)]
    public string DiaChiCuThe { get; set; } = null!;

    public bool LaMacDinh { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }

    [ForeignKey("MaKhachHang")]
    [InverseProperty("DiaChi")]
    public virtual KhachHang MaKhachHangNavigation { get; set; } = null!;
}
