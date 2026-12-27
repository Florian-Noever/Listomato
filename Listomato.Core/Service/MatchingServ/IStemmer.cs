namespace Listomato.Core.Service.MatchingServ;

internal interface IStemmer
{
    /// <summary>Reduces a folded word to the part its forms share, such as "tomaten" and "tomate" to "tomat".</summary>
    string Stem(string word);
}
