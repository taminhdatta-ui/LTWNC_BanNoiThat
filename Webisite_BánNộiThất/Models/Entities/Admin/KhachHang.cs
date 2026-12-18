using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Table("KhachHang")]
public partial class KhachHang
{
    [Key]
    public int MaNguoiDung { get; set; }

    public DateOnly? NgaySinh { get; set; }

    [StringLength(1)]
    [Unicode(false)]
    public string? GioiTinh { get; set; }

    public int DiemTichLuy { get; set; }

    [InverseProperty("MaKhachHangNavigation")]
    public virtual ICollection<DanhGium> DanhGia { get; set; } = new List<DanhGium>();

    [InverseProperty("MaKhachHangNavigation")]
    public virtual DiaChi? DiaChi { get; set; }

    [InverseProperty("MaKhachHangNavigation")]
    public virtual ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();

    [InverseProperty("MaKhachHangNavigation")]
    public virtual GioHang? GioHang { get; set; }

    [ForeignKey("MaNguoiDung")]
    [InverseProperty("KhachHang")]
    public virtual NguoiDung MaNguoiDungNavigation { get; set; } = null!;
}
