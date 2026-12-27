using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using MazadJo.Application;
using MazadJo.Domain;
namespace MazadJo.Infrastructure;

public class AppDb(DbContextOptions<AppDb> options) : IdentityDbContext<IdentityUser>(options), IAuctionRepository, IUnitOfWork, IWatchlist, IListings, IContacts
{
    public async Task<Dictionary<string, Contact>> ContactsAsync(List<string> userIds)
    {
        var users = await Users.Where(u => userIds.Contains(u.Id)).ToListAsync();
        var names = await UserClaims.Where(c => c.ClaimType == "FullName" && userIds.Contains(c.UserId)).ToListAsync();
        return users.ToDictionary(u => u.Id, u => new Contact(names.FirstOrDefault(c => c.UserId == u.Id)?.ClaimValue ?? u.UserName!, u.Email ?? "", u.PhoneNumber ?? "-"));
    }
    public DbSet<WatchlistItem> Watchlist => Set<WatchlistItem>();
    void IListings.Add(Auction auction) => Auctions.Add(auction);
    public Task<List<int>> WatchedAsync(string userId) => Watchlist.Where(w => w.UserId == userId).Select(w => w.AuctionId).ToListAsync();
    public async Task ToggleAsync(string userId, int auctionId)
    {
        var item = await Watchlist.FirstOrDefaultAsync(w => w.UserId == userId && w.AuctionId == auctionId);
        if (item is null) Watchlist.Add(new() { UserId = userId, AuctionId = auctionId, CreatedAt = DateTime.UtcNow });
        else Watchlist.Remove(item);
        await SaveChangesAsync();
    }
    public DbSet<Auction> Auctions => Set<Auction>();
    IQueryable<Auction> Full => Auctions.Include(a => a.Property).Include(a => a.Bids);
    public Task<Auction?> GetAsync(int id) => Full.FirstOrDefaultAsync(a => a.Id == id);
    public Task<List<Auction>> ListAsync() => Full.AsSplitQuery().ToListAsync();
    public async Task<bool> SaveAsync()
    {
        // SaveChanges runs the auction update and bid insert in one transaction.
        try { await SaveChangesAsync(); return true; }
        catch (DbUpdateConcurrencyException) { return false; }
    }
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.ApplyConfiguration(new AuctionConfig());
        b.ApplyConfiguration(new WatchlistConfig());
    }
    protected override void ConfigureConventions(ModelConfigurationBuilder c) => c.Properties<DateTime>().HaveConversion<UtcConverter>();
}
class UtcConverter() : ValueConverter<DateTime, DateTime>(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
class AuctionConfig : IEntityTypeConfiguration<Auction>
{
    public void Configure(EntityTypeBuilder<Auction> a)
    {
        a.Property(x => x.RowVersion).IsConcurrencyToken();
        a.Ignore(x => x.MinimumNextBid);
        a.HasOne(x => x.Property).WithMany().HasForeignKey(x => x.PropertyId);
        a.HasMany(x => x.Bids).WithOne().HasForeignKey(x => x.AuctionId);
    }
}

class WatchlistConfig : IEntityTypeConfiguration<WatchlistItem>
{
    public void Configure(EntityTypeBuilder<WatchlistItem> w)
    {
        w.HasIndex(x => new { x.UserId, x.AuctionId }).IsUnique();
        w.HasOne<Auction>().WithMany().HasForeignKey(x => x.AuctionId);
    }
}

public static class SeedData
{
    public static async Task RunAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDb>();
        if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync();
        else await db.Database.EnsureCreatedAsync();
        if (await db.Auctions.AnyAsync()) return;

        var users = sp.GetRequiredService<UserManager<IdentityUser>>();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var ids = new Dictionary<string, string>();
        foreach (var role in new[] { "Admin", "Seller", "Buyer" })
        {
            await roles.CreateAsync(new(role));
            var email = $"{role.ToLower()}@mazadjo.test";
            var user = new IdentityUser { UserName = email, Email = email };
            var created = await users.CreateAsync(user, "Demo123!");
            if (!created.Succeeded) throw new InvalidOperationException("Seeding users failed.");
            await users.AddToRoleAsync(user, role);
            ids[role] = user.Id;
        }

        var now = DateTime.UtcNow;
        // title, city, address, type, beds, baths, sqft, price, start offset (h), end offset (h), bids
        (string, string, string, PropertyType, int, int, int, decimal, double, double, int)[] rows =
        [
            ("Abdoun Family Villa", "Amman", "Abdoun", PropertyType.House, 4, 3, 3800, 420000, -48, 26, 4),
            ("Sweifieh Modern Apartment", "Amman", "Sweifieh", PropertyType.Apartment, 3, 2, 1600, 135000, -24, 5, 3),
            ("Jabal Amman Heritage House", "Amman", "Rainbow Street, Jabal Amman", PropertyType.House, 3, 2, 2100, 265000, -12, 0.2, 2),
            ("Shmeisani Office Floor", "Amman", "Shmeisani", PropertyType.Commercial, 0, 2, 3400, 380000, -5, 72, 0),
            ("Dabouq Building Plot", "Amman", "Dabouq", PropertyType.Land, 0, 0, 10800, 210000, 24, 96, 0),
            ("Abdali Sky Apartment", "Amman", "Al Abdali Boulevard", PropertyType.Apartment, 1, 1, 900, 120000, 48, 120, 0),
            ("Deir Ghbar Residence", "Amman", "Deir Ghbar", PropertyType.House, 5, 4, 4500, 560000, -240, -72, 5),
            ("Khalda Retail Showroom", "Amman", "Wasfi Al Tal Street, Khalda", PropertyType.Commercial, 0, 1, 2800, 310000, -200, -48, 1),
        ];
        foreach (var (title, city, address, type, beds, baths, sqft, price, from, to, bids) in rows)
        {
            var property = new Property { Title = title, City = city, Address = address, PropertyType = type, Bedrooms = beds, Bathrooms = baths,
                AreaSqFt = sqft, SellerId = ids["Seller"], Description = "Viewing by appointment. Sold as seen at auction." };
            var auction = new Auction(property, price, price + 15000, 5000, now.AddHours(from), now.AddHours(to));
            var mid = now.AddHours(Math.Min(from, 0) + 1);
            auction.Approve(mid);
            if (bids > 0)
            {
                for (var i = 0; i < bids; i++) auction.PlaceBid(ids["Buyer"], price + i * 5000, mid.AddMinutes(i));
            }
            auction.Sync(now);
            db.Add(auction);
        }
        await db.SaveChangesAsync();
    }
}
