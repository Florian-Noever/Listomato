namespace Listomato.Service.KeyboardServ;

/// <summary>Talks to the on-screen keyboard.</summary>
public interface IKeyboardService
{
    /// <summary>Makes the keyboard hand over the word it is still composing, so that the text box can be emptied for the next entry.</summary>
    void FinishWord();
}
