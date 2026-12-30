using SmashArena.Api.Realtime;
using SmashArena.BusinessLogic.ApiClient;
using SmashArena.BusinessLogic.Cache;
using SmashArena.BusinessLogic.Ports;
using SmashArena.BusinessLogic.Schedulers;
using SmashArena.BusinessLogic.Services;
using SmashArena.BusinessLogic.Storage;
using SmashArena.Repositories.UoW;

namespace SmashArena.Api.Configurations
{
    // The composition root: every infrastructure concern has its own Add* extension
    // next to it; feature services are registered in AddServices.
    public static class CoreDependencyConfiguration
    {
        public static void AddCoreDependencies(this IServiceCollection collection, IConfiguration configuration)
        {
            collection.AddHttpContextAccessor();
            collection.AddServices();
            collection.AddUnitOfWork(configuration);
            collection.AddCacheService(configuration);
            collection.AddApiClient();
            collection.AddQuartzScheduler(configuration);
            collection.AddStorage(configuration);
        }

        private static void AddServices(this IServiceCollection collection)
        {
            collection.AddScoped<IAuthService, AuthService>();
            collection.AddScoped<IProfileService, ProfileService>();
            collection.AddScoped<IUserService, UserService>();
            collection.AddScoped<IEmailService, EmailService>();
            collection.AddScoped<IExampleService, ExampleService>();
            collection.AddSingleton<IRealtimeNotifier, RealtimeNotifier>();
        }
    }
}
