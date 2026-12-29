namespace Listomato.Core.Service.MatchingServ;

/// <summary>Reduces the forms of a word to what they have in common, which need not be a word itself.</summary>
internal interface IStemmer
{
    string Stem(string word);
}
