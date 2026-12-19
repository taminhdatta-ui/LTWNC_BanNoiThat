using Website_BánNộiThất.Data;
using Website_BánNộiThất.Helpers;
using Website_BánNộiThất.Models.Api.Kho;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Controllers.Api.Kho;

[ApiController]
[Route("api/warehouse/imports")]
public class KhoImportsApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;
    private readonly KhoOrderWorkflowService _workflow;

    public KhoImportsApiController(FurniturioDbContext db, KhoOrderWorkflowService workflow)
    {
        _db = db;
        _workflow = workflow;
    }

    [HttpGet]
    public async Task<ActionResult<ImportsListResponseDto>> GetImports([FromQuery] string? status = null)
    {
        var query = _db.PhieuNhapKhos
            .Include(p => p.NhaCungCap)
            .Include(p => p.Kho)
            .Include(p => p.NguoiTaoNavigation!).ThenInclude(n => n.NguoiDung)
            .Include(p => p.ChiTiets).ThenInclude(c => c.SanPham)
            .AsQueryable();

        if (byte.TryParse(status, out var st))
            query = query.Where(p => p.TrangThai == st);

        var receipts = await query.OrderByDescending(p => p.NgayTao).ToListAsync();
        var allCounts = await _db.PhieuNhapKhos
            .GroupBy(p => p.TrangThai)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        return Ok(new ImportsListResponseDto
        {
            Receipts = receipts.Select(WarehouseMapper.MapImport).ToList(),
            Suppliers = await _db.NhaCungCaps
                .Where(n => n.HoatDong)
                .OrderBy(n => n.TenNhaCungCap)
                .Select(n => new SupplierOptionDto { MaNhaCungCap = n.MaNhaCungCap, TenNhaCungCap = n.TenNhaCungCap })
                .ToListAsync(),
            Products = await _db.SanPhams
                .Where(p => p.TrangThai == 1)
                .OrderBy(p => p.TenSanPham)
                .Select(p => new ProductOptionDto { MaSanPham = p.MaSanPham, MaSKU = p.MaSKU, TenSanPham = p.TenSanPham, GiaNhap = p.GiaNhap })
                .ToListAsync(),
            DraftCount = allCounts.FirstOrDefault(x => x.Status == 0)?.Count ?? 0,
            CompletedCount = allCounts.FirstOrDefault(x => x.Status == 1)?.Count ?? 0
        });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ImportDetailResponseDto>> GetImportDetail(int id)
    {
        var receipt = await _db.PhieuNhapKhos
            .Include(p => p.NhaCungCap)
            .Include(p => p.Kho)
            .Include(p => p.NguoiTaoNavigation!).ThenInclude(n => n.NguoiDung)
            .Include(p => p.ChiTiets).ThenInclude(c => c.SanPham)
            .FirstOrDefaultAsync(p => p.MaPhieuNhap == id);

        if (receipt == null)
            return NotFound(new ApiResultDto { Ok = false, Message = "Không tìm thấy phiếu nhập kho." });

        return Ok(new ImportDetailResponseDto
        {
            Receipt = WarehouseMapper.MapImport(receipt),
            Products = await _db.SanPhams
                .Where(p => p.TrangThai == 1)
                .OrderBy(p => p.TenSanPham)
                .Select(p => new ProductOptionDto { MaSanPham = p.MaSanPham, MaSKU = p.MaSKU, TenSanPham = p.TenSanPham, GiaNhap = p.GiaNhap })
                .ToListAsync()
        });
    }

    [HttpPost]
    public async Task<ActionResult<ApiResultDto>> CreateImport([FromBody] CreateImportRequestDto request)
    {
        var userId = AuthService.GetCurrentUserId(User);
        var staff = userId.HasValue
            ? await _db.NhanVienKhos.FirstOrDefaultAsync(n => n.MaNguoiDung == userId.Value)
            : null;
        staff ??= await _db.NhanVienKhos.FirstOrDefaultAsync();

        if (staff == null)
            return BadRequest(new ApiResultDto { Ok = false, Message = "Chưa có hồ sơ nhân viên kho để tạo phiếu nhập." });

        if (request.SoLuong <= 0 || request.DonGiaNhap < 0)
            return BadRequest(new ApiResultDto { Ok = false, Message = "Số lượng nhập phải lớn hơn 0 và đơn giá không âm." });

        var pn = new PhieuNhapKho
        {
            SoPhieuNhap = $"PN{DateTime.Now:yyMMddHHmmss}",
            MaNhaCungCap = request.MaNhaCungCap,
            MaKho = staff.MaKho,
            NguoiTao = staff.MaNguoiDung,
            TrangThai = 0,
            TongTien = request.SoLuong * request.DonGiaNhap,
            GhiChu = string.IsNullOrWhiteSpace(request.GhiChu) ? "Nhập hàng bổ sung" : request.GhiChu.Trim(),
            NgayTao = DateTime.Now
        };
        _db.PhieuNhapKhos.Add(pn);
        await _db.SaveChangesAsync();

        _db.ChiTietPhieuNhaps.Add(new ChiTietPhieuNhap
        {
            MaPhieuNhap = pn.MaPhieuNhap,
            MaSanPham = request.MaSanPham,
            SoLuong = request.SoLuong,
            DonGiaNhap = request.DonGiaNhap
        });
        await _db.SaveChangesAsync();

        if (request.CompleteNow)
        {
            try
            {
                await _workflow.CompleteStockReceiptViaProcedureAsync(pn.MaPhieuNhap, staff.MaNguoiDung);
                return Ok(new ApiResultDto
                {
                    Ok = true,
                    CreatedId = pn.MaPhieuNhap,
                    Message = $"Đã nhập kho thành công (+{request.SoLuong} sản phẩm, phiếu {pn.SoPhieuNhap})."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new ApiResultDto
                {
                    Ok = false,
                    CreatedId = pn.MaPhieuNhap,
                    Message = $"Phiếu {pn.SoPhieuNhap} đã lưu nháp nhưng chưa hoàn tất được: {ex.Message}"
                });
            }
        }

        return Ok(new ApiResultDto
        {
            Ok = true,
            CreatedId = pn.MaPhieuNhap,
            Message = $"Đã tạo phiếu nhập nháp {pn.SoPhieuNhap}. Bạn có thể thêm sản phẩm trước khi hoàn tất."
        });
    }

    [HttpPost("{id:int}/items")]
    public async Task<ActionResult<ApiResultDto>> AddImportItem(int id, [FromBody] AddImportItemRequestDto request)
    {
        var pn = await _db.PhieuNhapKhos.Include(p => p.ChiTiets).FirstOrDefaultAsync(p => p.MaPhieuNhap == id);
        if (pn == null || pn.TrangThai != 0)
            return BadRequest(new ApiResultDto { Ok = false, Message = "Chỉ có thể thêm sản phẩm vào phiếu nhập ở trạng thái Nháp." });

        if (request.SoLuong <= 0 || request.DonGiaNhap < 0)
            return BadRequest(new ApiResultDto { Ok = false, Message = "Số lượng phải lớn hơn 0 và đơn giá không âm." });

        var existing = pn.ChiTiets.FirstOrDefault(c => c.MaSanPham == request.MaSanPham);
        if (existing != null)
        {
            existing.SoLuong += request.SoLuong;
            existing.DonGiaNhap = request.DonGiaNhap;
        }
        else
        {
            _db.ChiTietPhieuNhaps.Add(new ChiTietPhieuNhap
            {
                MaPhieuNhap = id,
                MaSanPham = request.MaSanPham,
                SoLuong = request.SoLuong,
                DonGiaNhap = request.DonGiaNhap
            });
        }
        await _db.SaveChangesAsync();

        pn.TongTien = await _db.ChiTietPhieuNhaps
            .Where(c => c.MaPhieuNhap == id)
            .SumAsync(c => c.SoLuong * c.DonGiaNhap);
        await _db.SaveChangesAsync();

        return Ok(new ApiResultDto { Ok = true, Message = "Đã cập nhật mặt hàng vào phiếu nhập." });
    }

    [HttpDelete("{id:int}/items/{itemId:int}")]
    public async Task<ActionResult<ApiResultDto>> RemoveImportItem(int id, int itemId)
    {
        var pn = await _db.PhieuNhapKhos.Include(p => p.ChiTiets).FirstOrDefaultAsync(p => p.MaPhieuNhap == id);
        if (pn == null || pn.TrangThai != 0)
            return BadRequest(new ApiResultDto { Ok = false, Message = "Không thể sửa phiếu nhập đã hoàn tất hoặc đã hủy." });

        var line = pn.ChiTiets.FirstOrDefault(c => c.MaChiTiet == itemId);
        if (line == null)
            return NotFound(new ApiResultDto { Ok = false, Message = "Không tìm thấy dòng sản phẩm." });

        _db.ChiTietPhieuNhaps.Remove(line);
        await _db.SaveChangesAsync();

        pn.TongTien = await _db.ChiTietPhieuNhaps
            .Where(c => c.MaPhieuNhap == id)
            .SumAsync(c => c.SoLuong * c.DonGiaNhap);
        await _db.SaveChangesAsync();

        return Ok(new ApiResultDto { Ok = true, Message = "Đã xóa dòng sản phẩm khỏi phiếu nháp." });
    }

    [HttpPost("{id:int}/complete")]
    public async Task<ActionResult<ApiResultDto>> CompleteImport(int id)
    {
        var userId = AuthService.GetCurrentUserId(User);
        var staff = userId.HasValue
            ? await _db.NhanVienKhos.FirstOrDefaultAsync(n => n.MaNguoiDung == userId.Value)
            : null;
        staff ??= await _db.NhanVienKhos.FirstOrDefaultAsync();

        if (staff == null)
            return BadRequest(new ApiResultDto { Ok = false, Message = "Chưa có hồ sơ nhân viên kho." });

        try
        {
            await _workflow.CompleteStockReceiptViaProcedureAsync(id, staff.MaNguoiDung);
            return Ok(new ApiResultDto { Ok = true, Message = "Đã hoàn tất phiếu nhập và cộng tồn kho thành công." });
        }
        catch (Exception ex)
        {
            return BadRequest(new ApiResultDto { Ok = false, Message = $"Không thể hoàn tất phiếu nhập: {ex.Message}" });
        }
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<ApiResultDto>> CancelImport(int id)
    {
        var pn = await _db.PhieuNhapKhos.FirstOrDefaultAsync(p => p.MaPhieuNhap == id);
        if (pn == null || pn.TrangThai != 0)
            return BadRequest(new ApiResultDto { Ok = false, Message = "Chỉ có thể hủy phiếu nhập đang ở trạng thái Nháp." });

        pn.TrangThai = 2;
        await _db.SaveChangesAsync();
        return Ok(new ApiResultDto { Ok = true, Message = $"Đã hủy phiếu nhập {pn.SoPhieuNhap}." });
    }
}
