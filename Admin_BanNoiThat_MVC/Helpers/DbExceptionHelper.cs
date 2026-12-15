using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Admin_BanNoiThat_MVC.Helpers;

public static class DbExceptionHelper
{
    public static string GetFriendlyMessage(
        DbUpdateException ex,
        string defaultMessage = "Không thể lưu dữ liệu vào cơ sở dữ liệu. Vui lòng kiểm tra lại thông tin.")
    {
        if (ex.InnerException is not SqlException sqlEx)
            return defaultMessage;

        switch (sqlEx.Number)
        {
            case 2601:
            case 2627:
                if (sqlEx.Message.Contains("UQ_NguoiDung_Email", StringComparison.OrdinalIgnoreCase))
                    return "Email đã tồn tại trong hệ thống.";
                if (sqlEx.Message.Contains("UQ_NguoiDung_SoDienThoai", StringComparison.OrdinalIgnoreCase))
                    return "Số điện thoại đã tồn tại trong hệ thống.";
                if (sqlEx.Message.Contains("UQ_SanPham_MaSKU", StringComparison.OrdinalIgnoreCase))
                    return "Mã SKU đã tồn tại trong hệ thống.";
                if (sqlEx.Message.Contains("UQ_SanPham_DuongDan", StringComparison.OrdinalIgnoreCase))
                    return "Đường dẫn sản phẩm đã tồn tại trong hệ thống.";
                if (sqlEx.Message.Contains("UQ_DanhMuc_DuongDan", StringComparison.OrdinalIgnoreCase))
                    return "Đường dẫn danh mục đã tồn tại trong hệ thống.";
                return "Dữ liệu bị trùng lặp với bản ghi đã có trong hệ thống.";

            case 547:
                if (sqlEx.Message.Contains("DELETE", StringComparison.OrdinalIgnoreCase) ||
                    sqlEx.Message.Contains("REFERENCE constraint", StringComparison.OrdinalIgnoreCase))
                {
                    return "Không thể xóa hoặc cập nhật vì dữ liệu đang được tham chiếu ở bảng khác.";
                }

                if (sqlEx.Message.Contains("CK_DonHang_LyDoHuy", StringComparison.OrdinalIgnoreCase))
                    return "Cần nhập lý do hủy khi chuyển đơn hàng sang trạng thái Đã hủy.";
                if (sqlEx.Message.Contains("CK_SanPham_KichThuoc", StringComparison.OrdinalIgnoreCase))
                    return "Kích thước và cân nặng sản phẩm phải lớn hơn 0.";
                if (sqlEx.Message.Contains("CK_NguoiDung_SoDienThoai", StringComparison.OrdinalIgnoreCase))
                    return "Số điện thoại không đúng định dạng (9-15 ký tự số).";
                if (sqlEx.Message.Contains("CK_NguoiDung_Email", StringComparison.OrdinalIgnoreCase))
                    return "Email không đúng định dạng hợp lệ.";

                return "Dữ liệu vi phạm ràng buộc toàn vẹn của cơ sở dữ liệu.";

            default:
                if (sqlEx.Number >= 50000 && !string.IsNullOrWhiteSpace(sqlEx.Message))
                    return sqlEx.Message;

                return defaultMessage;
        }
    }
}
