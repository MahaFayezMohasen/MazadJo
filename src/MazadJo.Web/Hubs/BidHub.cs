using Microsoft.AspNetCore.SignalR;
namespace MazadJo.Web.Hubs;
public class BidHub : Hub
{
    public Task Join(int auctionId) => Groups.AddToGroupAsync(Context.ConnectionId, $"auction-{auctionId}");
}
