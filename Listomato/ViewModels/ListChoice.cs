namespace Listomato.ViewModels;

/// <summary>One of the lists the user can open.</summary>
public sealed record ListChoice(Guid Id, string Name, string CountText, bool IsOpen);
