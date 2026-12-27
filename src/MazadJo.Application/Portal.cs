using System.ComponentModel.DataAnnotations;
using MazadJo.Domain;
namespace MazadJo.Application;

public interface IWatchlist
{
    Task<List<int>> WatchedAsync(string userId);
    Task ToggleAsync(string userId, int auctionId);
}
public record Contact(string Name, string Email, string Phone);
public interface IContacts { Task<Dictionary<string, Contact>> ContactsAsync(List<string> userIds); }
public interface IListings { void Add(Auction auction); }
public record DashboardVm(List<Auction> Active, List<Auction> Watched, List<Auction> Won);
public record PortalVm(List<Auction> Auctions, int Live, decimal Volume, int Bidders, double Conversion, string[] Days, int[] Counts)
{
    public static PortalVm From(List<Auction> list, DateTime now)
    {
        var bids = list.SelectMany(a => a.Bids).ToList();
        var live = list.Where(a => a.Status == AuctionStatus.Live).ToList();
        var sold = list.Count(a => a.Status == AuctionStatus.Sold);
        var closed = sold + list.Count(a => a.Status == AuctionStatus.ReserveNotMet);
        var days = Enumerable.Range(0, 14).Select(i => now.Date.AddDays(i - 13)).ToList();
        return new(list, live.Count, bids.Sum(b => b.Amount), live.SelectMany(a => a.Bids).Select(b => b.BidderId).Distinct().Count(),
            closed == 0 ? 0 : (double)sold / closed, days.Select(d => d.ToString("MMM d")).ToArray(), days.Select(d => bids.Count(b => b.PlacedAt.Date == d)).ToArray());
    }
}
public class RegisterForm
{
    [Required, StringLength(100), Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, Phone] public string Phone { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, DataType(DataType.Password), Compare(nameof(Password)), Display(Name = "Confirm password")] public string ConfirmPassword { get; set; } = "";
    public bool Seller { get; set; }
    public bool Buyer { get; set; }
}
public class ListingForm
{
    [Required] public string Title { get; set; } = "";
    [Required] public string Description { get; set; } = "";
    [Required] public string Address { get; set; } = "";
    [Required] public string City { get; set; } = "";
    public PropertyType PropertyType { get; set; }
    [Range(0, 100)] public int Bedrooms { get; set; }
    [Range(0, 100)] public int Bathrooms { get; set; }
    [Range(1, 10_000_000)] public int AreaSqFt { get; set; } = 1000;
    [Range(1, 1_000_000_000)] public decimal StartingPrice { get; set; } = 100000;
    [Range(0, 1_000_000_000)] public decimal ReservePrice { get; set; } = 120000;
    [Range(1, 10_000_000)] public decimal MinBidIncrement { get; set; } = 1000;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
}
