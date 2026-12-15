using System;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MarvelChampions.Web.Client;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;

[CompilerGenerated]
internal class Program
{
	private static async Task Main(string[] args)
	{
		WebAssemblyHostBuilder webAssemblyHostBuilder = WebAssemblyHostBuilder.CreateDefault(args);
		webAssemblyHostBuilder.RootComponents.Add<App>("#app");
		webAssemblyHostBuilder.RootComponents.Add<HeadOutlet>("head::after");
		string apiBaseAddress = webAssemblyHostBuilder.Configuration["ApiBaseUrl"] ?? webAssemblyHostBuilder.HostEnvironment.BaseAddress;
		string hubUrl = apiBaseAddress.TrimEnd('/') + "/gamehub";
		webAssemblyHostBuilder.Services.AddScoped((IServiceProvider sp) => new HttpClient
		{
			BaseAddress = new Uri(apiBaseAddress)
		});
		webAssemblyHostBuilder.Services.AddAuthorizationCore();
		webAssemblyHostBuilder.Services.AddScoped<AuthenticationStateProvider, CustomAuthStateProvider>();
		webAssemblyHostBuilder.Services.AddScoped<ApiRetryService>();
		webAssemblyHostBuilder.Services.AddScoped<IGameApiService, GameApiService>();
		webAssemblyHostBuilder.Services.AddScoped<ICardDataApiService, CardDataApiService>();
		webAssemblyHostBuilder.Services.AddScoped<IDeckApiService, DeckApiService>();
		webAssemblyHostBuilder.Services.AddScoped<IDeckBuilderApiService, DeckBuilderApiService>();
		webAssemblyHostBuilder.Services.AddScoped((IServiceProvider sp) => new GameHubService(hubUrl));
		webAssemblyHostBuilder.Services.AddScoped<UiVersionService>();
		webAssemblyHostBuilder.Services.AddScoped<LabsService>();
		webAssemblyHostBuilder.Services.AddScoped<ResponsePrefs>();
		webAssemblyHostBuilder.Services.AddScoped<RecentDecksService>();
		webAssemblyHostBuilder.Services.AddScoped<CustomContentFilter>();
		webAssemblyHostBuilder.Services.AddScoped<HeroPicks>();
		webAssemblyHostBuilder.Services.AddScoped<MyNameplatesService>();
		webAssemblyHostBuilder.Services.AddScoped<GameStateService>();
		webAssemblyHostBuilder.Services.AddScoped<IToastService, ToastService>();
		webAssemblyHostBuilder.Services.AddScoped<KeyboardService>();
		webAssemblyHostBuilder.Services.AddScoped<AnimationService>();
		webAssemblyHostBuilder.Services.AddScoped<SoundService>();
		webAssemblyHostBuilder.Services.AddScoped<DemoScenarioService>();
		webAssemblyHostBuilder.Services.AddScoped<LoadingService>();
		webAssemblyHostBuilder.Services.AddScoped<SpectatorService>();
		webAssemblyHostBuilder.Services.AddScoped<TableChatService>();
		webAssemblyHostBuilder.Services.AddScoped<PerformanceService>();
		webAssemblyHostBuilder.Services.AddScoped<ReplayService>();
		webAssemblyHostBuilder.Services.AddScoped<ReplayRecorderService>();
		webAssemblyHostBuilder.Services.AddScoped<AchievementService>();
		webAssemblyHostBuilder.Services.AddScoped<SocialService>();
		webAssemblyHostBuilder.Services.AddScoped<ChallengeProgressService>();
		webAssemblyHostBuilder.Services.AddScoped<DifficultyPreferenceService>();
		webAssemblyHostBuilder.Services.AddScoped<AccountSettingsSync>();
		webAssemblyHostBuilder.Services.AddScoped<DailyChallengeService>();
		webAssemblyHostBuilder.Services.AddScoped<SupportTracker>();
		webAssemblyHostBuilder.Services.AddSingleton<NetworkMonitorService>();
		webAssemblyHostBuilder.Services.AddSingleton<PerformanceOptimizationService>();
		webAssemblyHostBuilder.Services.AddScoped<AccessibilityService>();
		WebAssemblyHost host = webAssemblyHostBuilder.Build();
		await Task.WhenAny(host.Services.GetRequiredService<AccountSettingsSync>().StartAsync(), Task.Delay(3000));
		await host.RunAsync();
	}
}
