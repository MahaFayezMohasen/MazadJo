using MazadJo.Domain;
public class AuctionTests
{
    static readonly DateTime T = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    static Auction Live(int minutes = 60)
    {
        var a = new Auction(new Property { SellerId = "seller" }, 100, 150, 10, T.AddHours(-1), T.AddMinutes(minutes));
        a.Approve(T);
        return a;
    }

    [Fact] public void Enforces_minimum_bid()
    {
        var a = Live();
        Assert.Throws<DomainException>(() => a.PlaceBid("x", 99, T));
        a.PlaceBid("x", 100, T);
        Assert.Throws<DomainException>(() => a.PlaceBid("y", 109, T));
        a.PlaceBid("y", 110, T);
        Assert.Equal(110, a.CurrentHighestBid);
    }
    [Fact] public void Draft_rejects_bids_until_approved()
    {
        var a = new Auction(new Property(), 100, 150, 10, T.AddHours(-1), T.AddHours(1));
        Assert.Throws<DomainException>(() => a.PlaceBid("x", 100, T));
        a.Approve(T);
        a.PlaceBid("x", 100, T);
        Assert.False(a.CanEdit);
    }
    [Fact] public void Seller_cannot_bid() => Assert.Throws<DomainException>(() => Live().PlaceBid("seller", 100, T));
    [Fact] public void Closed_auction_rejects_bid() => Assert.Throws<DomainException>(() => Live().PlaceBid("x", 100, T.AddHours(2)));

    [Theory]
    [InlineData(150, AuctionStatus.Sold)]
    [InlineData(140, AuctionStatus.ReserveNotMet)]
    public void Evaluates_reserve(int amount, AuctionStatus expected)
    {
        var a = Live();
        a.PlaceBid("x", amount, T);
        a.Sync(T.AddHours(2));
        Assert.Equal(expected, a.Status);
    }

    [Theory]
    [InlineData(1, 3)]
    [InlineData(2, 4)]
    [InlineData(5, 5)]
    public void Anti_sniping(int left, int expected)
    {
        var a = Live(left);
        a.PlaceBid("x", 100, T);
        Assert.Equal(T.AddMinutes(expected), a.EndTime);
    }
}
