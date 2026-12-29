namespace Listomato.Core.Service.ReviewServ;

/// <summary>A trip with what is known about the things that were bought.</summary>
internal sealed record ReviewedTrip(DateTimeOffset Start, IReadOnlyList<Purchase> Purchases);
