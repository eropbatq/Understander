using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Plugin.Maui.OCR;
using Understander.Services;
using Understander.ViewModels;
using Understander.Views;

namespace Understander;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>()
               .UseMauiCommunityToolkit()
               .UseOcr();

        // Database path
        string dbPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "understander_history.db");
        builder.Services.AddSingleton<HistoryDatabase>(serviceProvider =>
            new HistoryDatabase(dbPath, serviceProvider.GetRequiredService<ILogger<HistoryDatabase>>()));
        
        builder.Services.AddSingleton<HttpClient>();
        builder.Services.AddSingleton<ITranslator, GoogleTranslator>();
        builder.Services.AddSingleton<ITranslator, MyMemoryTranslator>();
        // Lara виден в списке движков, но создаёт SDK только при наличии
        // внешних credentials. Секреты не хранятся в исходниках.
        builder.Services.AddSingleton<ITranslator, LaraTranslator>();
        builder.Services.AddSingleton<OcrService>();
        builder.Services.AddSingleton<HistoryViewModel>();

        builder.Services.AddSingleton<MainViewModel>();
        builder.Services.AddSingleton<MainPage>();

        builder.Services.AddSingleton<HistoryPage>();

        builder.Services.AddSingleton<DialogueViewModel>();
        builder.Services.AddSingleton<DialoguePage>();

#if ANDROID
        // Activity здесь не кэшируется: сервис сам берёт актуальный контекст
        // при каждом запуске записи, поэтому пересоздание Activity не ломает микрофон.
        builder.Services.AddSingleton<ISpeechRecognizer, AndroidSpeechRecognizer>();
#else
        builder.Services.AddSingleton<ISpeechRecognizer, NoOpSpeechRecognizer>();
#endif

        return builder.Build();
    }
}
