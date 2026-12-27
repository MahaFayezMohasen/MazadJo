namespace MazadJo.Domain;

public enum PropertyType { House, Apartment, Land, Commercial }
public enum AuctionStatus { Draft, Upcoming, Live, Ended, Sold, ReserveNotMet }
public class DomainException(string message) : Exception(message);

public class Property
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Address { get; set; } = "";
    public string City { get; set; } = "";
    public PropertyType PropertyType { get; set; }
    public int Bedrooms { get; set; }
    public int Bathrooms { get; set; }
    public int AreaSqFt { get; set; }
    public string ImageUrl { get; set; } = "";
    public List<string> Photos { get; set; } = [];
    public string SellerId { get; set; } = "";
}

public class Bid
{
    public int Id { get; init; }
    public int AuctionId { get; init; }
    public string BidderId { get; init; } = "";
    public decimal Amount { get; init; }
    public DateTime PlacedAt { get; init; }
}

public class WatchlistItem
{
    public int Id { get; init; }
    public string UserId { get; init; } = "";
    public int AuctionId { get; init; }
    public DateTime CreatedAt { get; init; }
}

public class Auction
{
    static readonly TimeSpan SnipeWindow = TimeSpan.FromMinutes(2);
    private Auction() { }
    public Auction(Property property, decimal start, decimal reserve, decimal increment, DateTime from, DateTime to)
    {
        Property = property;
        SetTerms(start, reserve, increment, from, to);
    }

    public bool CanEdit => Bids.Count == 0 && Status is AuctionStatus.Draft or AuctionStatus.Upcoming;

    /// <summary>Changing terms sends the listing back for approval.</summary>
    public void SetTerms(decimal start, decimal reserve, decimal increment, DateTime from, DateTime to)
    {
        if (!CanEdit) throw new DomainException("This auction can no longer be edited.");
        if (start <= 0 || reserve < 0 || increment <= 0 || to <= from) throw new DomainException("Check the prices, and that the end is after the start.");
        (StartingPrice, ReservePrice, MinBidIncrement, StartTime, EndTime) = (start, reserve, increment, from, to);
        (Status, RowVersion) = (AuctionStatus.Draft, Guid.NewGuid());
    }

    public void Approve(DateTime now)
    {
        if (Status != AuctionStatus.Draft || EndTime <= now) throw new DomainException("Only a draft with a future end time can be approved.");
        (Status, RowVersion) = (AuctionStatus.Upcoming, Guid.NewGuid());
        Sync(now);
    }

    public int Id { get; private set; }
    public int PropertyId { get; private set; }
    public Property Property { get; private set; } = null!;
    public decimal StartingPrice { get; private set; }
    public decimal ReservePrice { get; private set; }
    public decimal MinBidIncrement { get; private set; }
    public decimal? CurrentHighestBid { get; private set; }
    public string? HighestBidderId { get; private set; }
    public DateTime StartTime { get; private set; }
    public DateTime EndTime { get; private set; }
    public AuctionStatus Status { get; private set; } = AuctionStatus.Draft;
    public Guid RowVersion { get; private set; } = Guid.NewGuid();
    public List<Bid> Bids { get; private set; } = [];

    public decimal MinimumNextBid => CurrentHighestBid is { } high ? high + MinBidIncrement : StartingPrice;

    public void Sync(DateTime now)
    {
        if (Status == AuctionStatus.Upcoming && now >= StartTime) Status = AuctionStatus.Live;
        if (Status == AuctionStatus.Live && now > EndTime)
            Status = CurrentHighestBid >= ReservePrice ? AuctionStatus.Sold : AuctionStatus.ReserveNotMet;
    }

    public Bid PlaceBid(string bidderId, decimal amount, DateTime now)
    {
        if (Status != AuctionStatus.Live || now < StartTime || now > EndTime) throw new DomainException("This auction is not open for bidding.");
        if (bidderId == Property.SellerId) throw new DomainException("You can't bid on your own property.");
        if (amount < MinimumNextBid) throw new DomainException($"Bid at least ${MinimumNextBid:N0}.");

        var bid = new Bid { AuctionId = Id, BidderId = bidderId, Amount = amount, PlacedAt = now };
        Bids.Add(bid);
        (CurrentHighestBid, HighestBidderId, RowVersion) = (amount, bidderId, Guid.NewGuid());
        if (EndTime - now <= SnipeWindow) EndTime += SnipeWindow;
        return bid;
    }
}
