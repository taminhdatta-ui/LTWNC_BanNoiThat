using System.ComponentModel.DataAnnotations;

namespace Website_BánNộiThất.Areas.Admin.ViewModels.Promotions;

public class PromotionViewModel
{
    public int MaKhuyenMai { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã khuyến mãi.")]
    [StringLength(30, ErrorMessage = "Mã khuyến mãi tối đa 30 ký tự.")]
    [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã khuyến mãi chỉ được chứa chữ không dấu, số, '-' hoặc '_'.")]
    [Display(Name = "Mã khuyến mãi")]
    public string MaCode { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Mô tả tối đa 300 ký tự.")]
    [Display(Name = "Mô tả chương trình")]
    public string? MoTa { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn loại giảm giá.")]
    [Display(Name = "Loại giảm giá")]
    public string LoaiGiam { get; set; } = "PERCENT";

    [Required(ErrorMessage = "Vui lòng nhập giá trị giảm.")]
    [Range(typeof(decimal), "0.01", "9999999999999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Giá trị giảm phải lớn hơn 0.")]
    [Display(Name = "Giá trị giảm")]
    public decimal GiaTriGiam { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Giảm tối đa phải lớn hơn 0.")]
    [Display(Name = "Giảm tối đa (đ)")]
    public decimal? GiamToiDa { get; set; }

    [Range(typeof(decimal), "0", "9999999999999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Đơn tối thiểu phải lớn hơn hoặc bằng 0.")]
    [Display(Name = "Đơn tối thiểu (đ)")]
    public decimal DonToiThieu { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn thời gian bắt đầu.")]
    [Display(Name = "Thời gian bắt đầu")]
    public DateTime NgayBatDau { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "Vui lòng chọn thời gian kết thúc.")]
    [Display(Name = "Thời gian kết thúc")]
    public DateTime NgayKetThuc { get; set; } = DateTime.Now.AddDays(7);

    [Range(1, int.MaxValue, ErrorMessage = "Giới hạn sử dụng phải lớn hơn 0.")]
    [Display(Name = "Giới hạn lượt sử dụng")]
    public int? GioiHanSuDung { get; set; }

    [Display(Name = "Đã sử dụng")]
    public int DaSuDung { get; set; }

    [Display(Name = "Đang hoạt động")]
    public bool HoatDong { get; set; } = true;
}
