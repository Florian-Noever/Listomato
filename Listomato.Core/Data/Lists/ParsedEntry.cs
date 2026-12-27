namespace Listomato.Core.Data.Lists;

/// <summary>An entry split into what to buy and how much of it.</summary>
public sealed record ParsedEntry(string Name, Amount? Amount);
