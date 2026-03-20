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
        IChatHistoryRepository chatHistoryRepository = new ChatHistoryRepository();
        IAgentSettingsValidator settingsValidator = new AgentSettingsValidator();
        ISettingsService settingsService = new SettingsService(settingsRepository, settingsValidator);
        IChatHistoryService chatHistoryService = new ChatHistoryService(chatHistoryRepository);

        HttpClient httpClient = new()
        {
            Timeout = TimeSpan.FromSeconds(Constants.AgentClientTimeoutSeconds)
        };
        IOpenAiAgentClient openAiAgentClient = new OpenAiAgentClient(httpClient);
        IAzureCliClient azureCliClient = new AzureCliClient();
        ILogSanitizationService logSanitizationService = new LogSanitizationService();
        ISocSecurityPolicyService socSecurityPolicyService = new SocSecurityPolicyService();
        IConversationMemoryService conversationMemoryService = new ConversationMemoryService();
        IAuditTrailWriter auditTrailWriter = new LocalAuditTrailWriter();
        IAgentClient agentClient = openAiAgentClient;
        IAzureSocWorkflowService azureSocWorkflowService = new AzureSocWorkflowService(
            azureCliClient,
            agentClient,
            logSanitizationService,
            socSecurityPolicyService,
            auditTrailWriter);
        IAssistantService assistantService = new AssistantService(
            agentClient,
            settingsValidator,
            azureSocWorkflowService,
            conversationMemoryService);

        IAssistantController assistantController = new AssistantController(settingsService, assistantService, chatHistoryService);
        return new MainWindow(assistantController);
    }
}
