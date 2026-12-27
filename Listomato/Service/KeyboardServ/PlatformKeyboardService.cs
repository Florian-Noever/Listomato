namespace Listomato.Service.KeyboardServ;

/// <summary>For platforms whose keyboards hand over every letter at once.</summary>
public sealed class PlatformKeyboardService : IKeyboardService
{
    public void FinishWord()
    {
    }
}
