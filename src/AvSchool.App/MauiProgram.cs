using AvSchool.App.DependencyInjection;
using AvSchool.Data;
using AvSchool.Data.DependencyInjection;
using CommunityToolkit.Maui;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AvSchool.App;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseMauiCommunityToolkit()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		var dbPath = Path.Combine(FileSystem.AppDataDirectory, "avschool.db3");
		builder.Services.AddAvSchoolData(dbPath);
		builder.Services.AddAvSchoolApp();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		var app = builder.Build();
		ApplyMigrations(app.Services);
		return app;
	}

	private static void ApplyMigrations(IServiceProvider services)
	{
		using var scope = services.CreateScope();
		var contextFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
		using var db = contextFactory.CreateDbContext();
		db.Database.Migrate();
	}
}
