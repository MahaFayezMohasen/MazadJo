using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MazadJo.Application;
using MazadJo.Infrastructure;
using MazadJo.Web.Hubs;

var b = WebApplication.CreateBuilder(args);
b.Services.AddDbContext<AppDb>(o => o.UseSqlite("Data Source=mazadjo.db"));
b.Services.AddIdentity<IdentityUser, IdentityRole>(o => o.User.RequireUniqueEmail = true).AddEntityFrameworkStores<AppDb>();
b.Services.AddScoped<IAuctionRepository>(s => s.GetRequiredService<AppDb>());
b.Services.AddScoped<IUnitOfWork>(s => s.GetRequiredService<AppDb>());
b.Services.AddScoped<IWatchlist>(s => s.GetRequiredService<AppDb>());
b.Services.AddScoped<IListings>(s => s.GetRequiredService<AppDb>());
b.Services.AddScoped<IContacts>(s => s.GetRequiredService<AppDb>());
b.Services.AddScoped<BidService>();
b.Services.AddSingleton(TimeProvider.System);
b.Services.AddControllersWithViews();
b.Services.AddSignalR();

var app = b.Build();
await SeedData.RunAsync(app.Services);
app.UseStaticFiles();
app.UseRequestLocalization(o => o.AddSupportedCultures("en-US").AddSupportedUICultures("en", "ar").SetDefaultCulture("en-US"));
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Auctions}/{action=Index}/{id?}");
app.MapHub<BidHub>("/bidHub");
app.Run();
