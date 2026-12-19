using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Keyless]
public partial class VwDonCanGiao
{
    public int MaGiaoHang { get; set; }

    public int? MaNhanVienGiao { get; set; }

    public byte TrangThaiGiao { get; set; }

    public int MaDonHang { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string SoDonHang { get; set; } = null!;

    [StringLength(100)]
    public string TenNguoiNhan { get; set; } = null!;

    [StringLength(15)]
    [Unicode(false)]
    public string SdtNguoiNhan { get; set; } = null!;

    [StringLength(500)]
    public string DiaChiGiaoHang { get; set; } = null!;

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TongTien { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TienThuHo { get; set; }

    public bool DaThuHo { get; set; }

    public DateOnly? NgayGiaoDuKien { get; set; }

    [Precision(0)]
    public DateTime? NgayPhanCong { get; set; }

    [Precision(0)]
    public DateTime? NgayGiaoXong { get; set; }

    [StringLength(500)]
    public string? LyDoThatBai { get; set; }
}
