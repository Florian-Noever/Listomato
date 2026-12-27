using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Listomato.Core.Data.Catalog;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Service.MatchingServ;
using Listomato.Data;
using Listomato.Service.IconServ;

namespace Listomato.ViewModels;

/// <summary>Lets the user choose one of the symbols, which can be searched by the words of their articles.</summary>
public sealed partial class IconPickerViewModel : ObservableObject
{
    private const int MaxFound = 18;

    public AppTexts Texts { get; }

    /// <summary>Raised with the name of the chosen symbol; null stands for the one the app would choose.</summary>
    public event Action<string?>? Picked;

    [ObservableProperty]
    public partial string Search { get; set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<IconChoice> Choices { get; private set; } = [];

    private readonly ISuggestionService _suggestions;
    private readonly IIconService _icons;
    private readonly Lazy<IReadOnlyList<IconChoice>> _all;

    public IconPickerViewModel(ICatalogRepository catalog, ISuggestionService suggestions, IIconService icons, AppTexts texts)
    {
        _suggestions = suggestions;
        _icons = icons;
        _all = new Lazy<IReadOnlyList<IconChoice>>(() => CreateChoices(catalog.Articles.Select(article => article.Icon)));
        Texts = texts;
    }

    public void Start()
    {
        Search = "";
        Choices = _all.Value;
    }

    [RelayCommand]
    private void Pick(IconChoice? choice) => Picked?.Invoke(choice?.Name);

    partial void OnSearchChanged(string value)
        => Choices = string.IsNullOrWhiteSpace(value) ? _all.Value : CreateChoices(_suggestions.Suggest(value, MaxFound).Select(suggestion => suggestion.Article).OfType<CatalogArticle>().Select(article => article.Icon));

    private IReadOnlyList<IconChoice> CreateChoices(IEnumerable<string> names) => [.. names.Distinct().Select(name => new IconChoice(name, _icons))];
}
