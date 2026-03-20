using Agent.Core.Shared.Interfaces;
using Agent.Core.Controllers;
using Agent.Core.Repositories;
using Agent.Core.Services;
using Agent.Desktop.Data;
using Agent.Infrastructure.Libs;
using Agent.Infrastructure.Libs.Interfaces;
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
        IAgentSettingsValidator settingsValidator = new AgentSettingsValidator();
        ISettingsService settingsService = new SettingsService(settingsRepository, settingsValidator);

        HttpClient httpClient = new()
        {
            Timeout = TimeSpan.FromSeconds(Constants.AgentClientTimeoutSeconds)
        };
        IOpenAiAgentClient openAiAgentClient = new OpenAiAgentClient(httpClient);
        IAgentClient agentClient = openAiAgentClient;
        IAssistantService assistantService = new AssistantService(agentClient, settingsValidator);

        IAssistantController assistantController = new AssistantController(settingsService, assistantService);
        return new MainWindow(assistantController);
    }
}
