using Library.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace Library.Server.Data;
public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<LibraryDbContext>(); await db.Database.MigrateAsync();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var name in new[] { Roles.Reader, Roles.Librarian, Roles.Manager }) if (!await roles.RoleExistsAsync(name)) await roles.CreateAsync(new IdentityRole(name));
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var (name, fullName, role) in new[] { ("manager", "Nguyễn Minh Anh", Roles.Manager), ("librarian", "Trần Thanh Hà", Roles.Librarian), ("SV001", "Lê Hoàng Nam", Roles.Reader), ("SV002", "Nguyễn Thu Thảo", Roles.Reader) })
        {
            if (await users.FindByNameAsync(name) != null) continue;
            var user = new ApplicationUser { UserName = name, FullName = fullName, Email = name.Contains('@') ? name : $"{name.ToLowerInvariant()}@library.local" };
            var result = await users.CreateAsync(user, "Library@123"); if (!result.Succeeded) throw new InvalidOperationException("Không tạo được dữ liệu mẫu.");
            await users.AddToRoleAsync(user, role);
        }
        // Keep a separate profile row for every Identity account with a library role.
        var readerRoleId = await db.Roles.Where(x => x.Name == Roles.Reader).Select(x => x.Id).SingleAsync();
        var readerAccounts = await (from user in db.Users join role in db.UserRoles on user.Id equals role.UserId
                                    where role.RoleId == readerRoleId select user).ToListAsync();
        foreach (var user in readerAccounts)
        {
            // Assign a stable unique card code before inserting profiles with a unique-card index.
            if (string.IsNullOrWhiteSpace(user.CardNumber))
                user.CardNumber = "TV" + user.Id.Replace("-", "")[..18].ToUpperInvariant();
            var profile = await db.Readers.SingleOrDefaultAsync(x => x.AccountId == user.Id);
            if (profile == null)
            {
                profile = new Reader { AccountId = user.Id, CardCode = user.CardNumber, FullName = user.FullName,
                    Email = user.Email ?? "", Phone = user.PhoneNumber ?? "", Address = user.Address,
                    CardExpiry = user.CardExpiresOn, Active = user.Active,
                    CardStatus = user.CardLocked ? "LOCKED" : user.CardExpiresOn >= DateOnly.FromDateTime(DateTime.UtcNow) ? "ACTIVE" : "PENDING_ACTIVATION" };
                db.Readers.Add(profile);
            }
        }
        var staffRoleNames = await db.Roles.Where(x => x.Name == Roles.Librarian || x.Name == Roles.Manager).Select(x => x.Name!).ToListAsync();
        var staffAccounts = await (from user in db.Users join role in db.UserRoles on user.Id equals role.UserId
                                   join identityRole in db.Roles on role.RoleId equals identityRole.Id
                                   where staffRoleNames.Contains(identityRole.Name!)
                                   select new { user.Id, user.FullName, RoleName = identityRole.Name! }).ToListAsync();
        foreach (var item in staffAccounts.GroupBy(x => x.Id).Select(x => x.First()))
        {
            if (!await db.StaffProfiles.AnyAsync(x => x.AccountId == item.Id))
                db.StaffProfiles.Add(new Staff { AccountId = item.Id, FullName = item.FullName,
                    Position = item.RoleName });
        }
        if (!await db.PolicyVersions.AnyAsync()) db.PolicyVersions.Add(new PolicyVersion());
        await db.SaveChangesAsync();
        var year = DateOnly.FromDateTime(DateTime.UtcNow).Year;
        var readerRole = await db.Roles.SingleAsync(x => x.Name == Roles.Reader);
        var readerIds = await (from u in db.Users join ur in db.UserRoles on u.Id equals ur.UserId
                               where ur.RoleId == readerRole.Id && (u.UserName == "SV001" || u.UserName == "SV002")
                               select u.Id).ToListAsync();
        foreach (var id in readerIds)
        {
            var user = await db.Users.FindAsync(id);
            if (user == null) continue;
            if (string.IsNullOrWhiteSpace(user.CardNumber)) user.CardNumber = "TV" + id.Replace("-", "")[..18].ToUpperInvariant();
            if (user.CardExpiresOn == null) user.CardExpiresOn = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(1);
            var profile = await db.Readers.SingleAsync(x => x.AccountId == id);
            profile.CardCode = user.CardNumber;
            profile.CardExpiry = user.CardExpiresOn;
            profile.CardStatus = user.CardLocked ? "LOCKED" : "ACTIVE";
            profile.FullName = user.FullName;
            profile.Email = user.Email ?? profile.Email;
            profile.Phone = user.PhoneNumber ?? "";
            profile.Active = user.Active;
            if (!await db.ReaderFees.AnyAsync(x => x.ReaderId == id && x.Paid && x.StartYear <= year && x.StartYear + x.Years > year))
            {
                var policy = await db.PolicyVersions.OrderByDescending(x => x.Id).FirstAsync();
                db.ReaderFees.Add(new ReaderFee { ReaderId = id, ReaderProfileId = profile.Id, PolicyVersionId = policy.Id, StartYear = year, Years = 1,
                    Amount = policy.AnnualReaderFee, Paid = true, PaidAt = DateTime.UtcNow });
            }
        }
        await db.SaveChangesAsync();
        if (!await db.Books.AnyAsync())
        {
            var category = new Category { Name = "Công nghệ thông tin" }; var literature = new Category { Name = "Văn học" }; var publisher = new Publisher { Name = "NXB Giáo dục" };
            var titles = new[] { "Lập trình C#", "Cấu trúc dữ liệu và giải thuật", "Cơ sở dữ liệu", "Tuổi trẻ đáng giá bao nhiêu", "Nhập môn công nghệ phần mềm", "Mạng máy tính" };
            for (var i = 0; i < titles.Length; i++)
            {
                var book = new Book { Title = titles[i], Isbn = $"978604000000{i}", Year = 2024 + i % 3,
                    PageCount = 180 + 20 * i, Language = "Tiếng Việt",
                    Description = "Tài liệu dành cho bạn đọc đại học. Khám phá kiến thức nền tảng, ví dụ thực hành và những góc nhìn hữu ích cho học tập.",
                    Category = i == 3 ? literature : category, Categories = [i == 3 ? literature : category],
                    Publisher = publisher, Authors = [new Author { Name = i == 3 ? "Rosie Nguyễn" : "Nhóm tác giả " + (i + 1) }], ImagePath = $"images/books/book-{i + 1}.svg" };
                for (var j = 1; j <= 3; j++) book.Copies.Add(new BookCopy { Code = $"CP{i * 3 + j:000}", Location = $"Kệ A{i + 1}" }); db.Books.Add(book);
            }
        }
        await db.SaveChangesAsync();
    }
}
