using AvSchool.App.DependencyInjection;
using AvSchool.Data;
using AvSchool.Data.DependencyInjection;
using AvSchool.Domain.Abstractions;
using AvSchool.Domain.Entities;
using AvSchool.Domain.Enums;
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
		EnsureDatabaseReady(app.Services);
		return app;
	}

	/// <summary>Applies migrations and, until the first-run setup flow (M4) exists to create the real
	/// admin account, seeds one default login so the auth flow is testable end-to-end.</summary>
	private static void EnsureDatabaseReady(IServiceProvider services)
	{
		using var scope = services.CreateScope();
		var contextFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
		using var db = contextFactory.CreateDbContext();
		db.Database.Migrate();

		if (!db.Users.Any())
		{
			var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
			db.Users.Add(new User
			{
				FullName = "Administrator",
				Username = "admin",
				PasswordHash = hasher.Hash("admin123"),
				Role = UserRole.Admin,
				IsActive = true,
				CreatedAtUtc = DateTime.UtcNow
			});
			db.SaveChanges();
		}
	}
}
