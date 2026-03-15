using Agent.Core.Shared.Interfaces;
using Agent.Core.Controllers;
using Agent.Core.Repositories;
using Agent.Core.Services;
using Agent.Infrastructure.libs;
using Agent.Infrastructure.libs.Interfaces;
using Agent.Infrastructure.Repositories;
using Agent.Infrastructure.Repositories.Interfaces;
using System.Net.Http;
using System.Windows;

namespace Agent.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var mainWindow = BuildMainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    private static MainWindow BuildMainWindow()
    {
        IDesktopSettingsRepository desktopSettingsRepository = new DesktopSettingsRepository();
        ISettingsRepository settingsRepository = desktopSettingsRepository;
        ISettingsService settingsService = new SettingsService(settingsRepository);

        HttpClient httpClient = new();
        IOpenAiAgentClient openAiAgentClient = new OpenAiAgentClient(httpClient);
        IAgentClient agentClient = openAiAgentClient;
        IAssistantService assistantService = new AssistantService(agentClient);

        IAssistantController assistantController = new AssistantController(settingsService, assistantService);
        return new MainWindow(assistantController);
    }
}
