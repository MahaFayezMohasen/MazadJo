using MazadJo.Domain;
namespace MazadJo.Application;

public record Result<T>(T? Value, string? Error)
{
    public bool IsSuccess => Error is null;
}
public record BidUpdate(int AuctionId, decimal Amount, decimal NextMinimum, string Alias, int BidCount, DateTime EndTime, DateTime PlacedAt);

public interface IAuctionRepository
{
    Task<Auction?> GetAsync(int id);
    Task<List<Auction>> ListAsync();
}
public interface IUnitOfWork
{
    /// <summary>Atomic save. Returns false on a concurrency conflict.</summary>
    Task<bool> SaveAsync();
}

public class BidService(IAuctionRepository auctions, IUnitOfWork unit, TimeProvider clock)
{
    public static string Alias(string userId) => "Bidder " + userId[..Math.Min(6, userId.Length)];

    public async Task<Result<BidUpdate>> PlaceAsync(int auctionId, string userId, decimal amount)
    {
        var auction = await auctions.GetAsync(auctionId);
        if (auction is null) return new(null, "Auction not found.");
        var now = clock.GetUtcNow().UtcDateTime;
        try
        {
            auction.Sync(now);
            auction.PlaceBid(userId, amount, now);
        }
        catch (DomainException e) { return new(null, e.Message); }

        if (!await unit.SaveAsync()) return new(null, "Someone bid just before you. Check the new price and try again.");
        return new(new(auction.Id, amount, auction.MinimumNextBid, Alias(userId), auction.Bids.Count, auction.EndTime, now), null);
    }
}
