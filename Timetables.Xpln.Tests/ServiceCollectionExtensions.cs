using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Tellurian.Trains.Models.Timetables;
using Tellurian.Trains.Models.Timetables.Json;
using Tellurian.Trains.Models.Timetables.Xpln.DataSetProviders;

namespace Tellurian.Trains.Models.Timetables.Xpln.Tests;

internal static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddTestServices()
        {
            services.AddLogging(config =>
            {
                config.AddConsole();
                config.SetMinimumLevel(LogLevel.Debug); // Global minimum log level
                config.AddFilter("System", LogLevel.Information); // Filter for specific namespace
                config.AddFilter("Microsoft", LogLevel.Warning); // Filter for specific namespace
            });
            services.AddSingleton<IDataSetProvider, OdsDataSetProvider>();
            services.AddSingleton<ICompaniesService, CompaniesFromJsonService>();
            services.AddSingleton<ITrainCategoriesService, TrainCategoriesFromCsvService>();
            return services;
        }

        public static IServiceProvider CreateTestsServiceProvider() => new ServiceCollection().AddTestServices().BuildServiceProvider();
    }

}
