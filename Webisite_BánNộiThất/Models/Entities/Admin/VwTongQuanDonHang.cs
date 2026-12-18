using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Keyless]
public partial class VwTongQuanDonHang
{
    public int MaDonHang { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string SoDonHang { get; set; } = null!;

    public int MaKhachHang { get; set; }

    [StringLength(100)]
    public string TenKhachHang { get; set; } = null!;

    [StringLength(15)]
    [Unicode(false)]
    public string SdtKhachHang { get; set; } = null!;

    [StringLength(100)]
    public string TenNguoiNhan { get; set; } = null!;

    [StringLength(500)]
    public string DiaChiGiaoHang { get; set; } = null!;

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TamTinh { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TienGiam { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal PhiVanChuyen { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TongTien { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string PhuongThucThanhToan { get; set; } = null!;

    public byte TrangThaiThanhToan { get; set; }

    public byte TrangThaiDon { get; set; }

    [StringLength(18)]
    public string? TenTrangThaiDon { get; set; }

    public int? MaGiaoHang { get; set; }

    public byte? TrangThaiGiao { get; set; }

    public int? MaNhanVienGiao { get; set; }

    [StringLength(100)]
    public string? TenNhanVienGiao { get; set; }

    [Precision(0)]
    public DateTime NgayTao { get; set; }
}
