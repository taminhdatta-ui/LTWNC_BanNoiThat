using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Keyless]
public partial class VwDanhMucSanPham
{
    public int MaSanPham { get; set; }

    [Column("MaSKU")]
    [StringLength(50)]
    [Unicode(false)]
    public string MaSku { get; set; } = null!;

    [StringLength(200)]
    public string TenSanPham { get; set; } = null!;

    [StringLength(250)]
    [Unicode(false)]
    public string DuongDan { get; set; } = null!;

    [StringLength(100)]
    public string TenDanhMuc { get; set; } = null!;

    [StringLength(100)]
    public string? ChatLieu { get; set; }

    [StringLength(50)]
    public string? MauSac { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal GiaBan { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal PhanTramGiam { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? GiaBanCuoi { get; set; }

    [StringLength(500)]
    [Unicode(false)]
    public string? AnhChinh { get; set; }

    [Column(TypeName = "decimal(3, 2)")]
    public decimal SaoTrungBinh { get; set; }

    public int SoDanhGia { get; set; }

    public int TongKhaDung { get; set; }

    public int ConHang { get; set; }
}
