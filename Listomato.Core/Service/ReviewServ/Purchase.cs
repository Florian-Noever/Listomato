using Listomato.Core.Data.Catalog;

namespace Listomato.Core.Service.ReviewServ;

/// <summary>Something that was bought on a trip.</summary>
/// <param name="Key">What all purchases of the same thing have in common.</param>
/// <param name="Name">Its usual word, or the name the user gave it.</param>
/// <param name="Look">Its symbol and department.</param>
internal sealed record Purchase(string Key, string Name, ItemLook Look);
