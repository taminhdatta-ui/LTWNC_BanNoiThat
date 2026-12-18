using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Models.Entities;

[Keyless]
public partial class VwDoanhThuTheoNgay
{
    public DateOnly? NgayDat { get; set; }

    public int? SoDon { get; set; }

    [Column(TypeName = "decimal(38, 2)")]
    public decimal? DoanhThu { get; set; }

    [Column(TypeName = "decimal(38, 2)")]
    public decimal? TongGiamGia { get; set; }
}
