using Furniturio_Kho_API.Data;
using Furniturio_Kho_API.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Furniturio_Kho_API.Services;

public static class DbInitializerService
{
    public static async Task EnsureSeededAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetService<ILoggerFactory>()?.CreateLogger("DbInitializer");

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            var db = scope.ServiceProvider.GetRequiredService<FurniturioDbContext>();
            var hasher = new PasswordHasher<NguoiDung>();

            var placeholders = await db.NguoiDungs
                .Where(u => u.MatKhauMaHoa == "HASH_PLACEHOLDER")
                .ToListAsync(cts.Token);

            if (placeholders.Count > 0)
            {
                foreach (var u in placeholders)
                    u.MatKhauMaHoa = hasher.HashPassword(u, "123456");
                await db.SaveChangesAsync(cts.Token);
            }
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "Không thể kết nối CSDL khi khởi tạo mật khẩu mẫu.");
        }
    }
}
