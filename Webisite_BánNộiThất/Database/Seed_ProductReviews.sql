/* ============================================================================
   Giai đoạn 2: Bổ sung dữ liệu đánh giá sản phẩm (dbo.DanhGia)
   Database: QuanLyNoiThatDB
   Đặc điểm:
   - Tận dụng bảng dbo.DanhGia hiện có (không tạo bảng mới, không sửa schema).
   - Tuân thủ đầy đủ khóa ngoại (FK_DanhGia_SanPham, FK_DanhGia_KhachHang),
     ràng buộc CHECK (CK_DanhGia_SoSao: 1..5) và UNIQUE (UQ_DanhGia_SanPham_KhachHang).
   - Vì UQ_DanhGia_SanPham_KhachHang giới hạn mỗi KhachHang chỉ đánh giá mỗi SanPham
     tối đa 1 lần, script bổ sung thêm 5 tài khoản khách hàng mẫu (nếu chưa có)
     cùng 2 tài khoản khách hàng gốc (khach1, khach2) để mỗi sản phẩm được đánh giá
     đạt 4–6 lượt đánh giá tự nhiên. Mật khẩu mặc định 'HASH_PLACEHOLDER' sẽ được
     DbInitializerService tự động băm thành '123456' khi khởi động ứng dụng.
   - Giữ lại 1 sản phẩm (DN-001 - Đèn sàn Lumi) chưa có đánh giá để kiểm thử
     trạng thái hiển thị khi sản phẩm chưa có lượt đánh giá nào.
   - An toàn khi chạy lại nhiều lần (idempotent): kiểm tra tồn tại trước khi INSERT,
     không xóa hay ghi đè dữ liệu cũ.
   ============================================================================ */

USE QuanLyNoiThatDB;
GO

SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    /* ------------------------------------------------------------------------
       1. Kiểm tra và bổ sung các tài khoản khách hàng mẫu (vai trò KhachHang)
       ------------------------------------------------------------------------ */
    DECLARE @MaVaiTroKhach INT = (SELECT MaVaiTro FROM dbo.VaiTro WHERE TenVaiTro = N'KhachHang');
    IF @MaVaiTroKhach IS NULL
    BEGIN
        THROW 51001, N'Không tìm thấy vai trò KhachHang trong dbo.VaiTro.', 1;
    END

    DECLARE @SeedCustomers TABLE (
        Email        VARCHAR(150),
        HoTen        NVARCHAR(100),
        SoDienThoai  VARCHAR(15),
        GioiTinh     CHAR(1)
    );

    INSERT INTO @SeedCustomers (Email, HoTen, SoDienThoai, GioiTinh) VALUES
        ('khach3@gmail.com', N'Nguyễn Minh Anh',   '0905100003', 'F'),
        ('khach4@gmail.com', N'Phạm Quốc Bảo',     '0905100004', 'M'),
        ('khach5@gmail.com', N'Võ Thị Thu Thảo',   '0905100005', 'F'),
        ('khach6@gmail.com', N'Đặng Hoàng Nam',    '0905100006', 'M'),
        ('khach7@gmail.com', N'Bùi Ngọc Lan',      '0905100007', 'F');

    INSERT INTO dbo.NguoiDung (MaVaiTro, Email, MatKhauMaHoa, HoTen, SoDienThoai, TrangThai)
    SELECT @MaVaiTroKhach, s.Email, 'HASH_PLACEHOLDER', s.HoTen, s.SoDienThoai, 1
    FROM @SeedCustomers s
    WHERE NOT EXISTS (SELECT 1 FROM dbo.NguoiDung u WHERE u.Email = s.Email)
      AND NOT EXISTS (SELECT 1 FROM dbo.NguoiDung u WHERE u.SoDienThoai = s.SoDienThoai);

    -- Bổ sung hồ sơ dbo.KhachHang cho các tài khoản khách vừa có (kích hoạt trigger kiểm tra vai trò)
    INSERT INTO dbo.KhachHang (MaNguoiDung, GioiTinh, DiemTichLuy)
    SELECT u.MaNguoiDung, s.GioiTinh, 100
    FROM @SeedCustomers s
    JOIN dbo.NguoiDung u ON u.Email = s.Email
    WHERE NOT EXISTS (SELECT 1 FROM dbo.KhachHang k WHERE k.MaNguoiDung = u.MaNguoiDung);

    -- Đảm bảo mỗi KhachHang có giỏ hàng
    INSERT INTO dbo.GioHang (MaKhachHang)
    SELECT k.MaNguoiDung
    FROM dbo.KhachHang k
    WHERE NOT EXISTS (SELECT 1 FROM dbo.GioHang g WHERE g.MaKhachHang = k.MaNguoiDung);

    /* ------------------------------------------------------------------------
       2. Chuẩn bị danh sách đánh giá mẫu theo MaSKU và Email khách hàng
       ------------------------------------------------------------------------ */
    DECLARE @Reviews TABLE (
        MaSKU      VARCHAR(50),
        Email      VARCHAR(150),
        SoSao      TINYINT,
        BinhLuan   NVARCHAR(1000),
        DaysAgo    INT,
        HoursAgo   INT
    );

    INSERT INTO @Reviews (MaSKU, Email, SoSao, BinhLuan, DaysAgo, HoursAgo) VALUES
        -- SF-001: Sofa góc chữ L Milano (6 đánh giá: 5, 5, 4, 4, 3, 2 -> TB 3.8)
        ('SF-001', 'khach1@gmail.com', 5, N'Sofa kích thước rộng rãi, ngồi êm và giữ form tốt. Giao hàng đúng hẹn, nhân viên lắp đặt nhiệt tình.', 28, 3),
        ('SF-001', 'khach2@gmail.com', 5, N'Chất vải nỉ mịn, màu xám lên phòng khách rất sang. Khung gỗ chắc chắn không bị ọp ẹp.', 24, 5),
        ('SF-001', 'khach3@gmail.com', 4, N'Thiết kế đẹp, phần góc chữ L nằm xem phim rất thoải mái. Chỉ tiếc là giao chậm hơn dự kiến 1 ngày.', 19, 2),
        ('SF-001', 'khach4@gmail.com', 4, N'Đệm hơi cứng lúc mới nhận nhưng ngồi khoảng một tuần thì vừa vặn, dễ vệ sinh bằng máy hút bụi.', 14, 6),
        ('SF-001', 'khach5@gmail.com', 3, N'Tổng thể ổn trong tầm giá nhưng màu thực tế hơi đậm hơn ảnh mẫu một chút.', 9, 4),
        ('SF-001', 'khach6@gmail.com', 2, N'Phần tựa lưng hơi thấp so với người cao trên 1m75, bọc gối phụ có vài đường chỉ chưa gọn.', 5, 1),

        -- BA-001: Bàn ăn 6 ghế Oslo (5 đánh giá: 5, 5, 4, 4, 3 -> TB 4.2)
        ('BA-001', 'khach1@gmail.com', 5, N'Gỗ óc chó vân đẹp tự nhiên, mặt bàn hoàn thiện mịn không có dằm gỗ. Cả gia đình ngồi 6 người thoải mái.', 31, 4),
        ('BA-001', 'khach3@gmail.com', 5, N'Bộ bàn ăn chắc tay, ghế tựa lưng vừa vặn không bị mỏi khi ngồi lâu.', 22, 2),
        ('BA-001', 'khach4@gmail.com', 4, N'Đóng gói kỹ, không trầy xước khi vận chuyển. Lắp ráp mất khoảng 30 phút là xong.', 16, 7),
        ('BA-001', 'khach5@gmail.com', 4, N'Màu nâu trầm rất hợp với nhà sơn trắng. Cần lót đế ly để tránh đọng nước trên mặt gỗ.', 11, 3),
        ('BA-001', 'khach7@gmail.com', 3, N'Bàn đẹp nhưng mặt bàn nặng nên khi di chuyển cần hai người khiêng, giá hơi cao nếu không có khuyến mãi.', 4, 5),

        -- GN-001: Giường ngủ 1m8 Nordic (5 đánh giá: 5, 4, 4, 3, 1 -> TB 3.4)
        ('GN-001', 'khach2@gmail.com', 5, N'Khung giường gỗ sồi chắc chắn, nằm trở mình không phát ra tiếng kêu. Tông trắng sáng phòng hẳn lên.', 29, 2),
        ('GN-001', 'khach3@gmail.com', 4, N'Kiểu dáng tối giản đúng phong cách Bắc Âu, các thanh dát giường dày dặn.', 20, 4),
        ('GN-001', 'khach5@gmail.com', 4, N'Nhân viên hỗ trợ khuân lên tầng 3 và lắp đặt gọn gàng, rất ưng ý.', 13, 6),
        ('GN-001', 'khach6@gmail.com', 3, N'Giường ổn nhưng phần đầu giường hơi thẳng, phải kê thêm gối mới thoải mái khi đọc sách.', 7, 3),
        ('GN-001', 'khach7@gmail.com', 1, N'Giao thiếu 2 con ốc bắt góc lúc đầu nên phải đợi thợ quay lại bổ sung vào hôm sau, khá bất tiện.', 3, 2),

        -- TQ-001: Tủ quần áo 3 cánh Hana (4 đánh giá: 5, 4, 3, 2 -> TB 3.5)
        ('TQ-001', 'khach1@gmail.com', 5, N'Ngăn chia khoa học, treo được nhiều áo sơ mi và váy dài. Bản lề giảm chấn đóng mở rất êm.', 27, 5),
        ('TQ-001', 'khach4@gmail.com', 4, N'Màu be nhã nhặn, chất liệu MDF chống ẩm bề mặt phẳng mịn, không bị mùi hắc khó chịu.', 18, 3),
        ('TQ-001', 'khach6@gmail.com', 3, N'Tủ đẹp nhưng ngăn kéo phía dưới hơi nông, để đồ mùa đông dày thì không chứa được nhiều.', 10, 4),
        ('TQ-001', 'khach7@gmail.com', 2, N'Một cánh tủ bị lệch nhẹ sau khi lắp, phải tự chỉnh lại vít bản lề mới khít hoàn toàn.', 4, 1),

        -- BL-001: Bàn làm việc chân sắt Loft (6 đánh giá: 5, 5, 5, 4, 4, 3 -> TB 4.3)
        ('BL-001', 'khach1@gmail.com', 5, N'Bàn gọn gàng, đặt vừa 2 màn hình 27 inch mà vẫn còn chỗ ghi chép. Chân sắt sơn tĩnh điện rất cứng cáp.', 26, 2),
        ('BL-001', 'khach2@gmail.com', 5, N'Giá sau giảm rất hợp lý cho góc làm việc tại nhà, gầm bàn thoáng dễ đi dây điện.', 21, 5),
        ('BL-001', 'khach3@gmail.com', 5, N'Mặt bàn dày dặn, không bị rung lắc khi gõ phím mạnh. Giao hàng trong ngày cực nhanh.', 15, 4),
        ('BL-001', 'khach5@gmail.com', 4, N'Thiết kế đơn giản dễ phối với ghế công thái học, bề mặt chống trầy tốt.', 10, 2),
        ('BL-001', 'khach6@gmail.com', 4, N'Lắp đặt dễ dàng chỉ cần tua-vít đi kèm, chân bàn có nút tăng chỉnh chống bập bênh.', 6, 6),
        ('BL-001', 'khach7@gmail.com', 3, N'Mặt bàn không có lỗ luồn dây sẵn nên dây nguồn hơi lộ ra ngoài, còn lại đều ổn.', 2, 3),

        -- SF-002: Sofa Ervio Corteliaz (đã có 1 đánh giá của khach1 = 5★; thêm 5 đánh giá -> 6 đánh giá, TB 3.8)
        ('SF-002', 'khach2@gmail.com', 5, N'Đúng như mô tả, vải bọc sờ rất êm tay, độ đàn hồi nệm tốt và nằm nghỉ trưa cực kỳ dễ chịu.', 23, 4),
        ('SF-002', 'khach3@gmail.com', 4, N'Kiểu dáng hiện đại, màu xám đậm sạch sẽ phù hợp nhà có trẻ nhỏ.', 17, 2),
        ('SF-002', 'khach4@gmail.com', 4, N'Giá ưu đãi 34% nên rất đáng tiền, giao hàng cẩn thận bọc nilon nhiều lớp.', 12, 5),
        ('SF-002', 'khach5@gmail.com', 3, N'Sofa êm nhưng kích thước chiều rộng 155cm hơi nhỏ hơn kỳ vọng của mình một chút.', 7, 1),
        ('SF-002', 'khach6@gmail.com', 2, N'Thời gian giao hàng chậm 2 ngày so với lịch hẹn ban đầu, chất lượng ghế thì bình thường.', 3, 4),

        -- SF-003: Sofa Eiro 3 chỗ (4 đánh giá: 5, 5, 4, 4 -> TB 4.5)
        ('SF-003', 'khach2@gmail.com', 5, N'Vải bouclé màu be cực kỳ thời thượng, ngồi 3 người lớn vẫn thoải mái, chân gỗ sồi rất chắc.', 25, 3),
        ('SF-003', 'khach4@gmail.com', 5, N'Phòng khách chung cư nhỏ đặt mẫu này rất vừa vặn, nhìn sáng và thoáng không gian.', 18, 5),
        ('SF-003', 'khach6@gmail.com', 4, N'Đệm ngồi êm, không bị lún sâu. Chỉ lưu ý vải màu sáng nên hạn chế làm đổ cà phê.', 11, 2),
        ('SF-003', 'khach7@gmail.com', 4, N'Gia công tỉ mỉ, đường may bo góc đều đẹp, giao hàng đúng giờ.', 5, 6),

        -- GH-001: Ghế thư giãn Nordic (5 đánh giá: 5, 5, 4, 3, 2 -> TB 3.8)
        ('GH-001', 'khach1@gmail.com', 5, N'Màu xanh olive ngoài đời rất đẹp, ngồi đọc sách ban tối cực kỳ thư thái.', 24, 2),
        ('GH-001', 'khach3@gmail.com', 5, N'Khung gỗ tần bì mịn màng không góc cạnh sắc, tựa lưng nghiêng vừa phải đỡ mỏi cổ.', 19, 4),
        ('GH-001', 'khach4@gmail.com', 4, N'Ghế nhẹ dễ di chuyển giữa phòng khách và ban công, đệm ngồi dày.', 13, 3),
        ('GH-001', 'khach5@gmail.com', 3, N'Đẹp nhưng giá hơi cao so với các mẫu ghế đơn khác cùng phân khúc.', 8, 5),
        ('GH-001', 'khach7@gmail.com', 2, N'Phần đệm tay hơi hẹp, nếu ngồi lâu làm việc sẽ không thoải mái bằng dùng đọc sách.', 2, 7),

        -- GH-002: Ghế Wishbone (5 đánh giá: 5, 4, 4, 4, 3 -> TB 4.0)
        ('GH-002', 'khach1@gmail.com', 5, N'Ghế nhẹ mà chắc, phần lưng cong chữ Y ôm sát lưng rất dễ chịu khi dùng làm ghế ăn.', 27, 1),
        ('GH-002', 'khach2@gmail.com', 4, N'Dây đan thủ công đều và căng tay, gỗ sồi màu nâu sáng rất tự nhiên.', 20, 6),
        ('GH-002', 'khach4@gmail.com', 4, N'Mua 4 chiếc đồng bộ cho bàn ăn, nhìn không gian ấm cúng hơn hẳn.', 14, 2),
        ('GH-002', 'khach5@gmail.com', 4, N'Xếp gọn được vào gầm bàn, hoàn thiện sơn phủ tốt không bị thô ráp.', 9, 4),
        ('GH-002', 'khach6@gmail.com', 3, N'Mặt ngồi dây đan lúc đầu hơi cứng, ngồi quen dần thì ổn.', 4, 3),

        -- GH-003: Ghế thư giãn Niadroso (đã có 1 đánh giá của khach2 = 5★; giữ khach1 chưa đánh giá để test gửi đánh giá; thêm 4 đánh giá -> 5 đánh giá, TB 3.6)
        ('GH-003', 'khach3@gmail.com', 5, N'Nhung xanh lá đậm sang trọng, đặt góc phòng ngủ lên hình rất nổi bật.', 22, 5),
        ('GH-003', 'khach4@gmail.com', 4, N'Chân gỗ chắc chắn, đệm êm, mức giá khoảng hơn 1 triệu quá xứng đáng.', 15, 3),
        ('GH-003', 'khach5@gmail.com', 3, N'Ghế ngồi êm nhưng chất nhung dễ bám bụi lông thú cưng nếu nhà nuôi mèo.', 9, 2),
        ('GH-003', 'khach6@gmail.com', 1, N'Chân ghế trước hơi khập khiễng nhẹ trên nền gạch phẳng, phải dán thêm miếng lót nỉ.', 3, 5),

        -- KE-001: Kệ tivi gỗ Ona (4 đánh giá: 5, 4, 4, 3 -> TB 4.0)
        ('KE-001', 'khach2@gmail.com', 5, N'Kệ dài 1m8 đặt vừa khít TV 65 inch, hai ngăn kéo trượt ray giảm chấn rất mượt.', 21, 4),
        ('KE-001', 'khach3@gmail.com', 4, N'Gỗ sồi tự nhiên chắc nịch, khoang giữa để vừa đầu thu và loa thanh gọn gàng.', 14, 2),
        ('KE-001', 'khach5@gmail.com', 4, N'Thiết kế tối giản dễ lau chùi bụi phía gầm kệ nhờ chân cao thoáng.', 8, 6),
        ('KE-001', 'khach7@gmail.com', 3, N'Màu gỗ hơi ngả vàng nhẹ so với hình, nhưng nhìn chung kết cấu chắc chắn.', 2, 4);

        -- Lưu ý: Sản phẩm DN-001 (Đèn sàn Lumi) được giữ chưa có đánh giá để kiểm thử trạng thái trống.

    /* ------------------------------------------------------------------------
       3. Chèn đánh giá vào dbo.DanhGia (chỉ chèn khi SanPham và KhachHang tồn tại,
          và cặp (MaSanPham, MaKhachHang) chưa có đánh giá trước đó)
       ------------------------------------------------------------------------ */
    INSERT INTO dbo.DanhGia (MaSanPham, MaKhachHang, SoSao, BinhLuan, HienThi, NgayTao)
    SELECT
        p.MaSanPham,
        k.MaNguoiDung,
        r.SoSao,
        r.BinhLuan,
        1,
        DATEADD(HOUR, -r.HoursAgo, DATEADD(DAY, -r.DaysAgo, SYSDATETIME()))
    FROM @Reviews r
    JOIN dbo.SanPham p   ON p.MaSKU = r.MaSKU
    JOIN dbo.NguoiDung u ON u.Email = r.Email
    JOIN dbo.KhachHang k ON k.MaNguoiDung = u.MaNguoiDung
    WHERE r.SoSao BETWEEN 1 AND 5
      AND NOT EXISTS (
          SELECT 1
          FROM dbo.DanhGia d
          WHERE d.MaSanPham = p.MaSanPham
            AND d.MaKhachHang = k.MaNguoiDung
      );

    DECLARE @InsertedCount INT = @@ROWCOUNT;

    COMMIT TRANSACTION;

    PRINT N'Đã bổ sung thành công ' + CAST(@InsertedCount AS NVARCHAR(10)) + N' đánh giá sản phẩm mới.';

    -- Thống kê nhanh sau khi seed
    SELECT
        p.MaSanPham,
        p.MaSKU,
        p.TenSanPham,
        COUNT(d.MaDanhGia) AS TongDanhGia,
        ISNULL(CAST(ROUND(AVG(CAST(d.SoSao AS DECIMAL(4,2))), 1) AS DECIMAL(3,1)), 0.0) AS SaoTrungBinh,
        SUM(CASE WHEN d.SoSao = 5 THEN 1 ELSE 0 END) AS Sao5,
        SUM(CASE WHEN d.SoSao = 4 THEN 1 ELSE 0 END) AS Sao4,
        SUM(CASE WHEN d.SoSao = 3 THEN 1 ELSE 0 END) AS Sao3,
        SUM(CASE WHEN d.SoSao = 2 THEN 1 ELSE 0 END) AS Sao2,
        SUM(CASE WHEN d.SoSao = 1 THEN 1 ELSE 0 END) AS Sao1
    FROM dbo.SanPham p
    LEFT JOIN dbo.DanhGia d ON d.MaSanPham = p.MaSanPham AND d.HienThi = 1
    GROUP BY p.MaSanPham, p.MaSKU, p.TenSanPham
    ORDER BY p.MaSanPham;

END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
