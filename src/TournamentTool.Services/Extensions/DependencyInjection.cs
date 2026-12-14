using Microsoft.Extensions.DependencyInjection;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Serialization;
using TournamentTool.Domain.Interfaces;
using TournamentTool.Services.Background;
using TournamentTool.Services.Configuration;
using TournamentTool.Services.External;
using TournamentTool.Services.Factories;
using TournamentTool.Services.Logging;
using TournamentTool.Services.Managers;
using TournamentTool.Services.Managers.Lua;
using TournamentTool.Services.Managers.Preset;
using TournamentTool.Services.Obs;
using TournamentTool.Services.Obs.Binding;

namespace TournamentTool.Services.Extensions;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public void AddServices()
        {
            services.AddOBS();
            services.AddSettings();
            services.AddHttpAPIs();
            services.AddPreset();
        
            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<IBackgroundCoordinator, BackgroundCoordinator>();
            services.AddSingleton<IPopupNotificationService, PopupNotificationService>();
        
            services.AddSingleton<IPresetSaver, PresetService>();
            services.AddSingleton<ITwitchService, TwitchService>();
        
            services.AddSingleton<ILeaderboardManager, LeaderboardManager>();
            services.AddSingleton<ILuaScriptsManager, LuaScriptsManager>();
        
            services.AddSingleton<ILoggingService, LoggingService>();
            services.AddSingleton<ILogStore, LogStore>();
        }
        
        private void AddOBS()
        {
            services.AddSingleton<IObsController, ObsController>();
            services.AddSingleton<IObsUpdateBatcher, ObsUpdateBatcher>();
        
            services.AddSingleton<IBindingSchemaInitializer, BindingSchemaInitializer>();
            services.AddSingleton<IBindingEngine, BindingEngine>();

            services.AddSingleton<IBindingDataGetter, BindingDataGetter>();                 //to jest do binding node pod sciaganie aktualnych zmian
        
            services.AddSingleton<IBindingNodeFactory, BindingNodeFactory>();
        
            services.AddObsWebSocketClient();
            // services.AddSingleton<JsonMessageSerializer>();
            // services.AddSingleton<IWebSocketMessageSerializer>(sp => sp.GetRequiredService<JsonMessageSerializer>());
        }
        
        private void AddSettings()
        {
            services.AddSingleton<SettingsProvider>();
            services.AddSingleton<ISettingsProvider>(s => s.GetRequiredService<SettingsProvider>());
            services.AddSingleton<ISettingsSaver>(s => s.GetRequiredService<SettingsProvider>());
        }
        
        private void AddHttpAPIs()
        {
            services.AddSingleton<IMinecraftDataService, MinecraftDataService>();
            services.AddSingleton<IPacemanAPIService, PacemanAPIService>();
            services.AddSingleton<IRankedAPIService, RankedAPIService>();
            services.AddSingleton<IUpdateCheckerService, UpdateCheckerService>();
        }
        
        private void AddPreset()
        {
            services.AddSingleton<ITournamentState, TournamentState>();
            services.AddSingleton<ITournamentPresetManager, TournamentPresetManager>();
            services.AddSingleton<ITournamentPlayerRepository, TournamentPlayerRepository>();
            services.AddSingleton<ITournamentLeaderboardRepository, TournamentLeaderboardRepository>();
        
            services.AddSingleton<IManagementDataContextFactory, ManagementDataContextFactory>();
        }
    }
}