namespace Listomato.Core.Service.AmountServ;

/// <summary>A word, a number or a sign of an entry.</summary>
/// <param name="Text">The characters it consists of.</param>
/// <param name="Start">Where it starts in the entry.</param>
/// <param name="IsApart">Whether a space or the start of the entry is in front of it.</param>
internal readonly record struct AmountToken(string Text, int Start, bool IsApart);
