using Microsoft.Extensions.Logging;

namespace Coursework;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
			});

		builder.Services.AddMauiBlazorWebView();
		builder.Services.AddScoped<GradebookSession>();
		builder.Services.AddScoped<Gradebook.Database>(services =>
			services.GetRequiredService<GradebookSession>().Current
			?? throw new InvalidOperationException("Open a gradebook before using account services."));
		builder.Services.AddSingleton(TimeProvider.System);
		builder.Services.AddScoped<Gradebook.Account>();
		builder.Services.AddScoped<Gradebook.Students>();
		builder.Services.AddScoped<Gradebook.Schemes>();

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
