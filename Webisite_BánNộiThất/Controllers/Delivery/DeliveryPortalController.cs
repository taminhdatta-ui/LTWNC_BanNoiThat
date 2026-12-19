using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Website_BánNộiThất.Controllers;

[Authorize(Roles = "NhanVienGiaoHang,QuanTri")]
[Route("giao-hang")]
public class DeliveryPortalController : Controller
{
    [HttpGet("")]
    [HttpGet("tong-quan")]
    public IActionResult Dashboard()
    {
        ViewData["Title"] = "Tổng quan giao hàng";
        ViewData["ActiveTab"] = "dashboard";
        return View("~/Views/Delivery/Dashboard.cshtml");
    }

    [HttpGet("don-hang")]
    public IActionResult Orders()
    {
        ViewData["Title"] = "Đơn hàng phân công";
        ViewData["ActiveTab"] = "orders";
        return View("~/Views/Delivery/Orders.cshtml");
    }

    [HttpGet("don-hang/{orderCode}")]
    public IActionResult OrderDetail(string orderCode)
    {
        ViewData["Title"] = $"Chi tiết đơn {orderCode}";
        ViewData["ActiveTab"] = "orders";
        ViewData["OrderCode"] = orderCode;
        return View("~/Views/Delivery/OrderDetail.cshtml");
    }

    [HttpGet("lo-trinh")]
    public IActionResult RoutePlan()
    {
        ViewData["Title"] = "Quản lý lộ trình";
        ViewData["ActiveTab"] = "route";
        return View("~/Views/Delivery/Route.cshtml");
    }

    [HttpGet("thu-ho")]
    public IActionResult Cod()
    {
        ViewData["Title"] = "Quản lý Thu hộ (COD)";
        ViewData["ActiveTab"] = "cod";
        return View("~/Views/Delivery/Cod.cshtml");
    }

    [HttpGet("thu-nhap")]
    public IActionResult Income()
    {
        ViewData["Title"] = "Thu nhập giao hàng";
        ViewData["ActiveTab"] = "income";
        return View("~/Views/Delivery/Income.cshtml");
    }

    [HttpGet("su-co")]
    public IActionResult Incidents()
    {
        ViewData["Title"] = "Báo cáo sự cố";
        ViewData["ActiveTab"] = "incidents";
        return View("~/Views/Delivery/Incidents.cshtml");
    }
}
