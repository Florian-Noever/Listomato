using Listomato.Core.Data.History;
using Listomato.Core.Data.Lists;
using Listomato.Core.Data.Settings;
using Listomato.Core.Data.Vocabulary;
using Listomato.Core.Repository.AppDataRepo;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Repository.DocumentRepo;
using Listomato.Core.Service.AmountServ;
using Listomato.Core.Service.AppDataServ;
using Listomato.Core.Service.EntryServ;
using Listomato.Core.Service.HistoryServ;
using Listomato.Core.Service.LanguageServ;
using Listomato.Core.Service.LookServ;
using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.ReviewServ;
using Listomato.Core.Service.SettingsServ;
using Listomato.Core.Service.ShareServ;
using Listomato.Core.Service.ShoppingListServ;
using Listomato.Core.Service.TranslationServ;
using Listomato.Core.Service.VocabularyServ;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Listomato.Core.Extensions;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the services of the core. Hosts must also register logging (<c>AddLogging</c>) and may replace
        /// <see cref="IAppDataStore"/> or <see cref="ISystemLanguageProvider"/> with platform implementations afterwards.
        /// </summary>
        public IServiceCollection AddListomatoCore()
        {
            ArgumentNullException.ThrowIfNull(services);

            services.TryAddSingleton(TimeProvider.System);

            // repositories
            services.AddSingleton<IAppDataStore, FileSystemAppDataStore>();
            services.AddSingleton<IDocumentRepository<ShoppingListFile>>(provider => new JsonDocumentRepository<ShoppingListFile>(provider.GetRequiredService<IAppDataStore>(), DocumentFormats.ShoppingLists));
            services.AddSingleton<IDocumentRepository<AppSettings>>(provider => new JsonDocumentRepository<AppSettings>(provider.GetRequiredService<IAppDataStore>(), DocumentFormats.Settings));
            services.AddSingleton<IDocumentRepository<PersonalVocabulary>>(provider => new JsonDocumentRepository<PersonalVocabulary>(provider.GetRequiredService<IAppDataStore>(), DocumentFormats.Vocabulary));
            services.AddSingleton<IDocumentRepository<PurchaseHistory>>(provider => new JsonDocumentRepository<PurchaseHistory>(provider.GetRequiredService<IAppDataStore>(), DocumentFormats.History));
            services.AddSingleton<ICatalogRepository, EmbeddedCatalogRepository>();

            // language and word recognition
            services.AddSingleton<ISystemLanguageProvider, CultureLanguageProvider>();
            services.AddSingleton<ILanguageService, LanguageService>();
            services.AddSingleton(provider => provider.GetRequiredService<ICatalogRepository>().LoadLanguage(provider.GetRequiredService<ILanguageService>().Language.Code));
            services.AddSingleton<WordIndex>();
            services.AddSingleton<IArticleMatcher, ArticleMatcher>();
            services.AddSingleton<ISuggestionService, SuggestionService>();
            services.AddSingleton<ICorrectionService, CorrectionService>();
            services.AddSingleton<IAmountService, AmountService>();
            services.AddSingleton<ITranslationService, TranslationService>();

            // stored data
            services.AddSingleton<IUnreadableDataService, UnreadableDataService>();
            services.AddSingleton<ISettingsService, SettingsService>();
            services.AddSingleton<IVocabularyService, VocabularyService>();
            services.AddSingleton<ILookService, LookService>();
            services.AddSingleton<IShoppingListService, ShoppingListService>();
            services.AddSingleton<IHistoryService, HistoryService>();
            services.AddSingleton<IEntryService, EntryService>();
            services.AddSingleton<IEntrySuggestionService, EntrySuggestionService>();
            services.AddSingleton<IReviewService, ReviewService>();

            // sharing
            services.AddSingleton(ShareAddress.Default);
            services.AddSingleton<IListSharingService, ListSharingService>();
            return services;
        }
    }
}
