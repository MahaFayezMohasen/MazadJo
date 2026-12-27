using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using MazadJo.Application;
using MazadJo.Domain;
using MazadJo.Web.Hubs;
namespace MazadJo.Web.Controllers;

public class AuctionsController(IAuctionRepository repo, BidService bids, IHubContext<BidHub> hub, IWatchlist watch, IContacts contacts) : Controller
{
    public async Task<IActionResult> Index(string? q, string? filter, PropertyType? type, string? city)
    {
        var now = DateTime.UtcNow;
        var all = await repo.ListAsync();
        all.ForEach(a => a.Sync(now));
        ViewData["Cities"] = all.Where(a => a.Status != AuctionStatus.Draft).Select(a => a.Property.City.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Order().ToList();
        return View(all.Where(a => a.Status != AuctionStatus.Draft && (city is null || string.Equals(a.Property.City.Trim(), city.Trim(), StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrWhiteSpace(q) || $"{a.Property.Title} {a.Property.City} {a.Property.Address} {Tr.Arabic(a.Property.Title)} {Tr.Arabic(a.Property.City)}".Contains(q, StringComparison.OrdinalIgnoreCase))
            && (type is null || a.Property.PropertyType == type)
            && filter switch
            {
                "live" => a.Status == AuctionStatus.Live,
                "soon" => a.Status == AuctionStatus.Live && a.EndTime - now < TimeSpan.FromHours(6),
                "upcoming" => a.Status == AuctionStatus.Upcoming,
                _ => true
            }).OrderBy(a => a.EndTime < now).ThenBy(a => a.EndTime).ToList());
    }

    public async Task<IActionResult> Details(int id)
    {
        var auction = await repo.GetAsync(id);
        if (auction is null) return NotFound();
        auction.Sync(DateTime.UtcNow);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (auction.Status == AuctionStatus.Draft && !User.IsInRole("Admin") && auction.Property.SellerId != userId) return NotFound();
        // Personal data: only admins and this property's seller get it.
        if (User.IsInRole("Admin") || (userId is not null && auction.Property.SellerId == userId))
            ViewData["Contacts"] = await contacts.ContactsAsync(auction.Bids.Select(x => x.BidderId).Distinct().ToList());
        ViewData["Watching"] = userId is not null && (await watch.WatchedAsync(userId)).Contains(id);
        return View(auction);
    }

    [HttpPost, Authorize(Roles = "Buyer"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Bid(int id, decimal amount)
    {
        var result = await bids.PlaceAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!, amount);
        if (!result.IsSuccess) return BadRequest(new { error = Tr.T(result.Error!) });
        await hub.Clients.Group($"auction-{id}").SendAsync("bidPlaced", result.Value);
        return Ok(result.Value);
    }
}

[Authorize(Roles = "Buyer")]
public class BuyerController(IAuctionRepository repo, IWatchlist watch) : Controller
{
    string Me => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var all = await repo.ListAsync();
        all.ForEach(a => a.Sync(DateTime.UtcNow));
        var ids = await watch.WatchedAsync(Me);
        return View(new DashboardVm(
            all.Where(a => a.Status == AuctionStatus.Live && a.Bids.Any(b => b.BidderId == Me)).ToList(),
            all.Where(a => a.Status != AuctionStatus.Draft && ids.Contains(a.Id)).ToList(),
            all.Where(a => a.Status == AuctionStatus.Sold && a.HighestBidderId == Me).ToList()));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Watch(int id)
    {
        if (await repo.GetAsync(id) is null) return NotFound();
        await watch.ToggleAsync(Me, id);
        return RedirectToAction("Details", "Auctions", new { id });
    }
}

[Authorize(Roles = "Admin,Seller")]
public class ManageController(IAuctionRepository repo, IListings listings, IUnitOfWork unit, IWebHostEnvironment env) : Controller
{
    string Me => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    bool Owns(Auction a) => User.IsInRole("Admin") || a.Property.SellerId == Me;

    public async Task<IActionResult> Index()
    {
        var mine = (await repo.ListAsync()).Where(Owns).ToList();
        mine.ForEach(a => a.Sync(DateTime.UtcNow));
        return View(PortalVm.From(mine, DateTime.UtcNow));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        var start = DateTime.UtcNow.Date.AddDays(1);
        if (id is null) return View(new ListingForm { StartTime = start, EndTime = start.AddDays(7) });
        var a = await repo.GetAsync(id.Value);
        if (a is null || !Owns(a)) return NotFound();
        var p = a.Property;
        return View(new ListingForm { Title = p.Title, Description = p.Description, Address = p.Address, City = p.City, PropertyType = p.PropertyType,
            Bedrooms = p.Bedrooms, Bathrooms = p.Bathrooms, AreaSqFt = p.AreaSqFt, StartingPrice = a.StartingPrice,
            ReservePrice = a.ReservePrice, MinBidIncrement = a.MinBidIncrement, StartTime = a.StartTime, EndTime = a.EndTime });
    }

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(45_000_000)]
    public async Task<IActionResult> Edit(int? id, ListingForm f, List<IFormFile> photos)
    {
        var a = id is null ? null : await repo.GetAsync(id.Value);
        if (id is not null && (a is null || !Owns(a))) return NotFound();
        if (PhotoStore.Validate(photos) is { } problem) ModelState.AddModelError("", problem);
        if (!ModelState.IsValid) return View(f);
        var (from, to) = (DateTime.SpecifyKind(f.StartTime, DateTimeKind.Utc), DateTime.SpecifyKind(f.EndTime, DateTimeKind.Utc));
        try
        {
            if (a is null) listings.Add(a = new Auction(new Property { SellerId = Me }, f.StartingPrice, f.ReservePrice, f.MinBidIncrement, from, to));
            else
            {
                a.Sync(DateTime.UtcNow);
                a.SetTerms(f.StartingPrice, f.ReservePrice, f.MinBidIncrement, from, to);
            }
            a.Approve(DateTime.UtcNow); // publish immediately
        }
        catch (DomainException e) { ModelState.AddModelError("", Tr.T(e.Message)); return View(f); }
        var p = a.Property;
        (p.Title, p.Description, p.Address, p.City, p.PropertyType) = (f.Title, f.Description, f.Address, f.City, f.PropertyType);
        (p.Bedrooms, p.Bathrooms, p.AreaSqFt) = (f.Bedrooms, f.Bathrooms, f.AreaSqFt);
        var old = p.Photos;
        var added = await PhotoStore.SaveAsync(photos, env.WebRootPath);
        if (added.Count > 0) (p.Photos, p.ImageUrl) = (added, added[0]);
        if (!await unit.SaveAsync()) { PhotoStore.Delete(added, env.WebRootPath); ModelState.AddModelError("", "The listing changed. Reload and try again."); return View(f); }
        if (added.Count > 0) PhotoStore.Delete(old, env.WebRootPath);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var a = await repo.GetAsync(id);
        if (a is null) return NotFound();
        try { a.Approve(DateTime.UtcNow); await unit.SaveAsync(); }
        catch (DomainException e) { TempData["Error"] = e.Message; }
        return RedirectToAction(nameof(Index));
    }
}

public class LanguageController : Controller
{
    public IActionResult Set(string culture, string? returnUrl)
    {
        Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture("en-US", culture == "ar" ? "ar" : "en")),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true });
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }
}

public class AccountController(SignInManager<IdentityUser> signIn, UserManager<IdentityUser> users) : Controller
{
    [HttpGet] public IActionResult Register() => View(new RegisterForm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterForm f)
    {
        if (!f.Seller && !f.Buyer) ModelState.AddModelError("", Tr.T("Choose Seller, Buyer or both."));
        if (!ModelState.IsValid) return View(f);
        var user = new IdentityUser { UserName = f.Email, Email = f.Email, PhoneNumber = f.Phone };
        var result = await users.CreateAsync(user, f.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors.Where(e => e.Code != "DuplicateUserName")) ModelState.AddModelError("", e.Description);
            return View(f);
        }
        // Only these two roles can be chosen. Admin is never self-assigned.
        var roles = new List<string>();
        if (f.Seller) roles.Add("Seller");
        if (f.Buyer) roles.Add("Buyer");
        await users.AddToRolesAsync(user, roles);
        await users.AddClaimAsync(user, new Claim("FullName", f.FullName));
        await signIn.SignInAsync(user, false);
        return Redirect("/");
    }

    [HttpGet] public IActionResult Login() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl)
    {
        var result = await signIn.PasswordSignInAsync(email ?? "", password ?? "", false, false);
        if (!result.Succeeded) { ViewData["Error"] = Tr.T("Email or password is incorrect."); return View(); }
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return Redirect("/");
    }
}
