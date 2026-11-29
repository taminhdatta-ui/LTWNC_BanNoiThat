using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Entities;

namespace Website_BánNộiThất.Services;

public static class DbInitializerService
{
    public static async Task EnsureSeededAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FurniturioDbContext>();
        var hasher = new PasswordHasher<NguoiDung>();

        // 1. Upgrade placeholder hashes to real demo password ("123456")
        var placeholders = await db.NguoiDungs
            .Where(u => u.MatKhauMaHoa == "HASH_PLACEHOLDER")
            .ToListAsync();

        if (placeholders.Count > 0)
        {
            foreach (var u in placeholders)
                u.MatKhauMaHoa = hasher.HashPassword(u, "123456");
            await db.SaveChangesAsync();
        }

        // 2. Ensure sample categories from Figma exist
        var extraCats = new (string Ten, string Slug, string Img, string Desc, int Order)[]
        {
            ("Ghế", "ghe", "/images/site/cat-ghe.png", "Ghế ăn, ghế thư giãn & ghế làm việc", 6),
            ("Đèn", "den", "/images/site/cat-den.png", "Đèn sàn, đèn bàn & đèn thả hiện đại", 7),
            ("Kệ & Tủ TV", "ke-tu-tv", "/images/products/KE-001.jpg", "Kệ tivi, kệ sách gỗ tự nhiên", 8)
        };
        foreach (var (ten, slug, img, desc, order) in extraCats)
        {
            if (!await db.DanhMucs.AnyAsync(c => c.DuongDan == slug))
            {
                db.DanhMucs.Add(new DanhMuc
                {
                    TenDanhMuc = ten,
                    DuongDan = slug,
                    DuongDanAnh = img,
                    MoTa = desc,
                    ThuTuHienThi = order,
                    HoatDong = true
                });
            }

        }
        await db.SaveChangesAsync();

        // Update image paths on default categories if missing
        var catImgMap = new Dictionary<string, string>
        {
            ["sofa"] = "/images/products/SF-001.jpg",
            ["ban-an"] = "/images/products/BA-001.jpg",
            ["giuong-ngu"] = "/images/products/GN-001.jpg",
            ["tu-quan-ao"] = "/images/site/cat-tu.png",
            ["ban-lam-viec"] = "/images/site/cat-ban.png",
        };
        var cats = await db.DanhMucs.ToListAsync();
        foreach (var c in cats)
        {
            if (string.IsNullOrEmpty(c.DuongDanAnh) && catImgMap.TryGetValue(c.DuongDan, out var img))
                c.DuongDanAnh = img;
        }
        await db.SaveChangesAsync();

        var catBySlug = cats.ToDictionary(c => c.DuongDan, c => c.MaDanhMuc);
        var nccId = await db.NhaCungCaps.Select(n => (int?)n.MaNhaCungCap).FirstOrDefaultAsync();
        var khoId = await db.Khos.Select(k => k.MaKho).FirstOrDefaultAsync();

        // 3. Seed additional products matching Figma design screens
        var extraProducts = new[]
        {
            new {
                Sku = "SF-002", Slug = "sofa-ervio-corteliaz", Cat = "sofa",
                Name = "Sofa Ervio Corteliaz",
                Desc = "Khám phá sofa lông mềm sang trọng — nơi hội tụ của sự thoải mái và phong cách. Thiết kế tinh tế mang đến cảm giác thư giãn tuyệt vời.",
                Mat = "Đệm bọc vải", Color = "Xám đậm", L = 200m, W = 155m, H = 85m, Kg = 32m,
                GiaNhap = 1650000m, GiaBan = 3325000m, Giam = 34m, Stock = 28,
                Imgs = new[] { "/images/products/sofa-ervio-main.png", "/images/products/sofa-ervio-1.png", "/images/products/sofa-ervio-2.png", "/images/products/sofa-ervio-3.png", "/images/products/sofa-ervio-4.png" }
            },
            new {
                Sku = "SF-003", Slug = "sofa-eiro-3-cho", Cat = "sofa",
                Name = "Sofa Eiro 3 chỗ",
                Desc = "Sofa 3 chỗ phong cách Bắc Âu với vải bouclé êm ái, chân gỗ sồi tự nhiên vững chãi.",
                Mat = "Vải bouclé, gỗ sồi", Color = "Be", L = 210m, W = 90m, H = 82m, Kg = 48m,
                GiaNhap = 1500000m, GiaBan = 2195000m, Giam = 0m, Stock = 18,
                Imgs = new[] { "/images/products/SF-003.jpg" }
            },
            new {
                Sku = "GH-001", Slug = "ghe-thu-gian-nordic", Cat = "ghe",
                Name = "Ghế thư giãn Nordic",
                Desc = "Ghế thư giãn khung gỗ tần bì kết hợp nệm vải cao cấp, phù hợp phòng khách và góc đọc sách.",
                Mat = "Gỗ tần bì, nệm xanh olive", Color = "Xanh olive", L = 78m, W = 82m, H = 86m, Kg = 16m,
                GiaNhap = 4200000m, GiaBan = 6800000m, Giam = 0m, Stock = 4,
                Imgs = new[] { "/images/products/GH-001.jpg" }
            },
            new {
                Sku = "GH-002", Slug = "ghe-wishbone", Cat = "ghe",
                Name = "Ghế Wishbone",
                Desc = "Ghế ăn kinh điển thiết kế cong ôm lưng, đan dây giấy thủ công tinh xảo.",
                Mat = "Gỗ sồi tự nhiên", Color = "Nâu sáng", L = 55m, W = 51m, H = 76m, Kg = 6.5m,
                GiaNhap = 1550000m, GiaBan = 2450000m, Giam = 0m, Stock = 32,
                Imgs = new[] { "/images/products/GH-002.jpg" }
            },
            new {
                Sku = "GH-003", Slug = "ghe-thu-gian-niadroso", Cat = "ghe",
                Name = "Ghế thư giãn Niadroso",
                Desc = "Ghế armchair bọc nhung xanh ngọc sang trọng, tựa lưng êm ái cho không gian hiện đại.",
                Mat = "Nhung cao cấp, chân gỗ", Color = "Xanh lá", L = 80m, W = 78m, H = 84m, Kg = 18m,
                GiaNhap = 850000m, GiaBan = 1299000m, Giam = 0m, Stock = 24,
                Imgs = new[] { "/images/products/GH-003.jpg" }
            },
            new {
                Sku = "DN-001", Slug = "den-san-lumi", Cat = "den",
                Name = "Đèn sàn Lumi",
                Desc = "Đèn sàn đứng thân kim loại sơn tĩnh điện mờ kết hợp chao đèn tối giản.",
                Mat = "Thép sơn tĩnh điện", Color = "Đen nhám", L = 40m, W = 40m, H = 165m, Kg = 7m,
                GiaNhap = 1100000m, GiaBan = 1890000m, Giam = 0m, Stock = 15,
                Imgs = new[] { "/images/products/DN-001.jpg" }
            },
            new {
                Sku = "KE-001", Slug = "ke-tivi-go-ona", Cat = "ke-tu-tv",
                Name = "Kệ tivi gỗ Ona",
                Desc = "Kệ tivi gỗ sồi 180cm với ngăn kéo trượt êm ái và thiết kế tối giản ấm cúng.",
                Mat = "Gỗ sồi 180 cm", Color = "Gỗ tự nhiên", L = 180m, W = 42m, H = 50m, Kg = 38m,
                GiaNhap = 3800000m, GiaBan = 5990000m, Giam = 0m, Stock = 5,
                Imgs = new[] { "/images/products/KE-001.jpg" }
            }
        };

        foreach (var ep in extraProducts)
        {
            if (await db.SanPhams.AnyAsync(p => p.MaSKU == ep.Sku))
                continue;
            if (!catBySlug.TryGetValue(ep.Cat, out var catId))
                continue;

            var sp = new SanPham
            {
                MaDanhMuc = catId,
                MaNhaCungCap = nccId,
                MaSKU = ep.Sku,
                TenSanPham = ep.Name,
                DuongDan = ep.Slug,
                MoTa = ep.Desc,
                ChatLieu = ep.Mat,
                MauSac = ep.Color,
                ChieuDaiCm = ep.L,
                ChieuRongCm = ep.W,
                ChieuCaoCm = ep.H,
                CanNangKg = ep.Kg,
                BaoHanhThang = 12,
                GiaNhap = ep.GiaNhap,
                GiaBan = ep.GiaBan,
                PhanTramGiam = ep.Giam,
                TrangThai = 1,
                NgayTao = DateTime.Now
            };
            db.SanPhams.Add(sp);
            await db.SaveChangesAsync();

            for (int i = 0; i < ep.Imgs.Length; i++)
            {
                db.HinhAnhSanPhams.Add(new HinhAnhSanPham
                {
                    MaSanPham = sp.MaSanPham,
                    DuongDanAnh = ep.Imgs[i],
                    LaAnhChinh = i == 0,
                    ThuTuHienThi = i
                });
            }

            if (khoId > 0)
            {
                db.TonKhos.Add(new TonKho
                {
                    MaKho = khoId,
                    MaSanPham = sp.MaSanPham,
                    SoLuongTon = ep.Stock,
                    SoLuongGiuCho = 0,
                    MucTonToiThieu = 5,
                    NgayCapNhat = DateTime.Now
                });
            }
            await db.SaveChangesAsync();
        }

        // 4. Seed sample orders & reviews if there are no orders yet
        if (!await db.DonHangs.AnyAsync())
        {
            var kh1 = await db.NguoiDungs.FirstOrDefaultAsync(u => u.Email == "khach1@gmail.com");
            var kh2 = await db.NguoiDungs.FirstOrDefaultAsync(u => u.Email == "khach2@gmail.com");
            var admin = await db.NguoiDungs.FirstOrDefaultAsync(u => u.Email == "admin@noithat.vn");
            var shipper = await db.NguoiDungs.FirstOrDefaultAsync(u => u.Email == "shipper1@noithat.vn");
            var pSofa = await db.SanPhams.FirstOrDefaultAsync(p => p.MaSKU == "SF-002");
            var pGhe = await db.SanPhams.FirstOrDefaultAsync(p => p.MaSKU == "GH-003");
            var pBan = await db.SanPhams.FirstOrDefaultAsync(p => p.MaSKU == "BA-001");
            var pGiuong = await db.SanPhams.FirstOrDefaultAsync(p => p.MaSKU == "GN-001");

            if (kh1 != null && kh2 != null && admin != null && pSofa != null && pGhe != null && pBan != null && pGiuong != null)
            {
                var orders = new List<DonHang>
                {
                    new()
                    {
                        SoDonHang = "FH261128-0001",
                        MaKhachHang = kh1.MaNguoiDung,
                        TenNguoiNhan = kh1.HoTen,
                        SdtNguoiNhan = kh1.SoDienThoai,
                        DiaChiGiaoHang = "45 Lê Duẩn, Thạch Thang, Hải Châu, Đà Nẵng",
                        TamTinh = pSofa.GiaBanCuoi + pGhe.GiaBanCuoi,
                        TienGiam = 0,
                        PhiVanChuyen = 0,
                        TongTien = pSofa.GiaBanCuoi + pGhe.GiaBanCuoi,
                        PhuongThucThanhToan = "COD",
                        TrangThaiThanhToan = 1,
                        TrangThaiDon = 5, // Hoàn thành
                        NguoiXacNhan = admin.MaNguoiDung,
                        NgayTao = DateTime.Now.AddDays(-12)
                    },
                    new()
                    {
                        SoDonHang = "FH261128-0002",
                        MaKhachHang = kh1.MaNguoiDung,
                        TenNguoiNhan = kh1.HoTen,
                        SdtNguoiNhan = kh1.SoDienThoai,
                        DiaChiGiaoHang = "45 Lê Duẩn, Thạch Thang, Hải Châu, Đà Nẵng",
                        TamTinh = pBan.GiaBanCuoi,
                        TienGiam = 0,
                        PhiVanChuyen = 0,
                        TongTien = pBan.GiaBanCuoi,
                        PhuongThucThanhToan = "BANK_TRANSFER",
                        TrangThaiThanhToan = 1,
                        TrangThaiDon = 4, // Đang giao
                        NguoiXacNhan = admin.MaNguoiDung,
                        NgayTao = DateTime.Now.AddDays(-3)
                    },
                    new()
                    {
                        SoDonHang = "FH261128-0003",
                        MaKhachHang = kh2.MaNguoiDung,
                        TenNguoiNhan = kh2.HoTen,
                        SdtNguoiNhan = kh2.SoDienThoai,
                        DiaChiGiaoHang = "120 Nguyễn Văn Linh, Hải Châu, Đà Nẵng",
                        TamTinh = pGiuong.GiaBanCuoi,
                        TienGiam = 0,
                        PhiVanChuyen = 0,
                        TongTien = pGiuong.GiaBanCuoi,
                        PhuongThucThanhToan = "COD",
                        TrangThaiThanhToan = 0,
                        TrangThaiDon = 1, // Đã xác nhận (cho Kho chuẩn bị)
                        NguoiXacNhan = admin.MaNguoiDung,
                        NgayTao = DateTime.Now.AddDays(-1)
                    },
                    new()
                    {
                        SoDonHang = "FH261128-0004",
                        MaKhachHang = kh1.MaNguoiDung,
                        TenNguoiNhan = kh1.HoTen,
                        SdtNguoiNhan = kh1.SoDienThoai,
                        DiaChiGiaoHang = "45 Lê Duẩn, Thạch Thang, Hải Châu, Đà Nẵng",
                        TamTinh = pGhe.GiaBanCuoi,
                        TienGiam = 0,
                        PhiVanChuyen = 40000,
                        TongTien = pGhe.GiaBanCuoi + 40000,
                        PhuongThucThanhToan = "COD",
                        TrangThaiThanhToan = 0,
                        TrangThaiDon = 0, // Chờ xác nhận
                        GhiChu = "Giao trong giờ hành chính, gọi trước khi giao.",
                        NgayTao = DateTime.Now.AddHours(-4)
                    }
                };

                db.DonHangs.AddRange(orders);
                await db.SaveChangesAsync();

                db.ChiTietDonHangs.AddRange(
                    new ChiTietDonHang { MaDonHang = orders[0].MaDonHang, MaSanPham = pSofa.MaSanPham, TenSanPham = pSofa.TenSanPham, SoLuong = 1, DonGia = pSofa.GiaBanCuoi },
                    new ChiTietDonHang { MaDonHang = orders[0].MaDonHang, MaSanPham = pGhe.MaSanPham, TenSanPham = pGhe.TenSanPham, SoLuong = 1, DonGia = pGhe.GiaBanCuoi },
                    new ChiTietDonHang { MaDonHang = orders[1].MaDonHang, MaSanPham = pBan.MaSanPham, TenSanPham = pBan.TenSanPham, SoLuong = 1, DonGia = pBan.GiaBanCuoi },
                    new ChiTietDonHang { MaDonHang = orders[2].MaDonHang, MaSanPham = pGiuong.MaSanPham, TenSanPham = pGiuong.TenSanPham, SoLuong = 1, DonGia = pGiuong.GiaBanCuoi },
                    new ChiTietDonHang { MaDonHang = orders[3].MaDonHang, MaSanPham = pGhe.MaSanPham, TenSanPham = pGhe.TenSanPham, SoLuong = 1, DonGia = pGhe.GiaBanCuoi }
                );

                foreach (var o in orders)
                {
                    db.ThanhToans.Add(new ThanhToan
                    {
                        MaDonHang = o.MaDonHang,
                        PhuongThucThanhToan = o.PhuongThucThanhToan,
                        SoTien = o.TongTien,
                        TrangThai = o.TrangThaiThanhToan,
                        NgayThanhToan = o.TrangThaiThanhToan == 1 ? o.NgayTao : null,
                        NgayTao = o.NgayTao
                    });
                    db.LichSuTrangThaiDonHangs.Add(new LichSuTrangThaiDonHang
                    {
                        MaDonHang = o.MaDonHang,
                        TrangThaiCu = null,
                        TrangThaiMoi = 0,
                        NguoiThayDoi = o.MaKhachHang,
                        GhiChu = "Khách đặt hàng",
                        NgayThayDoi = o.NgayTao
                    });
                }

                if (shipper != null)
                {
                    db.GiaoHangs.AddRange(
                        new GiaoHang
                        {
                            MaDonHang = orders[0].MaDonHang,
                            MaNhanVienGiao = shipper.MaNguoiDung,
                            NguoiPhanCong = admin.MaNguoiDung,
                            TrangThai = 3,
                            NgayPhanCong = orders[0].NgayTao.AddHours(2),
                            NgayLayHang = orders[0].NgayTao.AddDays(1),
                            NgayGiaoXong = orders[0].NgayTao.AddDays(2),
                            TienThuHo = orders[0].TongTien,
                            DaThuHo = true
                        },
                        new GiaoHang
                        {
                            MaDonHang = orders[1].MaDonHang,
                            MaNhanVienGiao = shipper.MaNguoiDung,
                            NguoiPhanCong = admin.MaNguoiDung,
                            TrangThai = 2,
                            NgayPhanCong = orders[1].NgayTao.AddHours(3),
                            NgayLayHang = orders[1].NgayTao.AddDays(1),
                            NgayGiaoDuKien = DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
                            TienThuHo = 0,
                            DaThuHo = false,
                            GhiChu = "Đơn đã thanh toán chuyển khoản"
                        }
                    );
                }

                db.DanhGias.AddRange(
                    new DanhGia
                    {
                        MaSanPham = pSofa.MaSanPham,
                        MaKhachHang = kh1.MaNguoiDung,
                        SoSao = 5,
                        BinhLuan = "Sofa rất êm ái, màu sắc đẹp sang trọng như hình, giao hàng đúng hẹn!",
                        HienThi = true,
                        NgayTao = DateTime.Now.AddDays(-8)
                    },
                    new DanhGia
                    {
                        MaSanPham = pGhe.MaSanPham,
                        MaKhachHang = kh2.MaNguoiDung,
                        SoSao = 5,
                        BinhLuan = "Ghế bọc nhung mềm mịn, ngồi thư giãn cực thích.",
                        HienThi = true,
                        NgayTao = DateTime.Now.AddDays(-5)
                    }
                );

                await db.SaveChangesAsync();
            }
        }
    }
}
