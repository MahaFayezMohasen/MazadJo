<<<<<<< HEAD
# MazadJo
=======
# MazadJo

Live real estate auctions: ASP.NET Core MVC (.NET 10), EF Core SQLite, Identity, SignalR.

## Run
    dotnet test
    dotnet run --project src/MazadJo.Web

Open the URL shown in the terminal. The database is created and seeded on first run; delete `mazadjo.db` to reset the timers.

## Demo logins (password `Demo123!`)
admin@mazadjo.test, seller@mazadjo.test, buyer@mazadjo.test. Only Buyer can bid.

## Architecture
Domain (rules, no dependencies) <- Application (BidService, interfaces) <- Infrastructure (EF Core, seed) <- Web.
A bid and the auction update are saved in one transaction; `RowVersion` rejects simultaneous bids.

## Portals
Buyer: /Buyer (bids, watchlist, wins). Seller and Admin: /Manage. Saving a listing publishes it (Upcoming or Live, by its start time).

## Migration
Delete any old `mazadjo.db`, then:

    dotnet tool install -g dotnet-ef
    dotnet ef migrations add InitialCreate -p src/MazadJo.Infrastructure -s src/MazadJo.Web

The app applies migrations when present, and otherwise creates the database directly.
Auction status is calculated on read and persisted on the next bid or edit.

## Accounts and photos
Register at /Account/Register as Seller, Buyer or both. Sellers upload photos on the listing form; files are stored in `wwwroot/uploads`.

**Upgrading:** the database gained a photos column. Delete `mazadjo.db` before running (this removes existing data). If you created a migration, instead run `dotnet ef migrations add PropertyPhotos -p src/MazadJo.Infrastructure -s src/MazadJo.Web`.

## Language and sample data
Switch English/Arabic from the top bar. Translations are in `src/MazadJo.Web/Tr.cs`. Delete `mazadjo.db` to load the Amman sample listings.
>>>>>>> 40e937c (initial commit)
