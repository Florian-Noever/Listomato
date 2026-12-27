using Listomato.Core.Repository.AppDataRepo;
using Listomato.Core.Repository.CatalogRepo;
using Listomato.Core.Repository.ShoppingListRepo;
using Listomato.Core.Service.AppDataServ;
using Listomato.Core.Service.LanguageServ;
using Listomato.Core.Service.MatchingServ;
using Listomato.Core.Service.ShoppingListServ;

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
            services.AddSingleton<IShoppingListRepository, ShoppingListRepository>();
            services.AddSingleton<ICatalogRepository, EmbeddedCatalogRepository>();

            // language and word recognition
            services.AddSingleton<ISystemLanguageProvider, CultureLanguageProvider>();
            services.AddSingleton<ILanguageService, LanguageService>();
            services.AddSingleton(provider => new WordIndex(provider.GetRequiredService<ICatalogRepository>().LoadLanguage(provider.GetRequiredService<ILanguageService>().Code)));
            services.AddSingleton<IArticleMatcher, ArticleMatcher>();
            services.AddSingleton<ISuggestionService, SuggestionService>();

            // shopping list
            services.AddSingleton<IUnreadableDataService, UnreadableDataService>();
            services.AddSingleton<IShoppingListService, ShoppingListService>();
            return services;
        }
    }
}
