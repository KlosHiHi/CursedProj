using AndesiteAvaloniaApp.Contexts;
using AndesiteAvaloniaApp.Helpers;
using AndesiteAvaloniaApp.Helpers.NoteExporter;
using AndesiteAvaloniaApp.Services;
using AndesiteAvaloniaApp.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp
{
    public static class ServiceLocator
    {
        public static IServiceProvider ServiceProvider { get; private set; }

        public static async Task ConfigureServices()
        {
            string dbPath = await SetUpLocalDb();

            var services = new ServiceCollection()
                .AddScoped<LoginViewModel>()
                .AddScoped<MenuViewModel>()

                .AddTransient<SignInWindowViewModel>()
                .AddTransient<RegisterWindowViewModel>()
                
                .AddTransient<PresentNote>()
                .AddTransient<LocalPresentNote>()

                .AddScoped<NoteListViewModel>()
                .AddScoped<ProfileViewModel>()
                .AddScoped<ArchiveViewModel>()
                .AddScoped<TrashViewModel>()
                .AddScoped<SettingViewModel>()

                .AddScoped<NoteRedactorViewModel>()

                .AddScoped<LocalNoteRedactorViewModel>()
                .AddScoped<LocalNoteListViewModel>()
                .AddScoped<LocalMenuViewModel>()
                .AddScoped<ILocalNoteNavigationService, LocalNoteNavigationService>()

                .AddScoped<IAuthService, AuthService>()
                .AddScoped<IEditProfileService, EditProfileService>()
                .AddScoped<INoteNavigationService, NoteNavigationService>()
                .AddScoped<INoteHelpService, NoteHelpService>()
                .AddScoped<INoteExporter, NoteExporterService>()

                .AddScoped<ILocalDbService, LocalDbService>()

                .AddDbContextFactory<PotassiumDbContext>(options => options.UseSqlite($"Data Source={dbPath}"))
                ;

            ServiceProvider = services.BuildServiceProvider();
        }

        private static async Task<string> SetUpLocalDb()
        {
            var appDatapath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var appFolder = Path.Combine(appDatapath, "Andesite", "PotassiumDb");

            Directory.CreateDirectory(appFolder);

            var dbPath = Path.Combine(appFolder, "potassium.db");

            var initializer = new DbInitializer(dbPath);
            await initializer.InitializeAsync();
            return dbPath;
        }
    }
}
