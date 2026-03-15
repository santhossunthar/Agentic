using Agent.Core.Controllers;
using Agent.Core.Models;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

namespace Agent.Desktop;

public partial class MainWindow : Window
{
    private readonly IAssistantController _assistantController;
    private readonly ObservableCollection<ChatMessage> _messages = new();
    private AgentSettings _settings = new();

    public MainWindow(IAssistantController assistantController)
    {
        _assistantController = assistantController;
        InitializeComponent();

        MessagesList.ItemsSource = _messages;
        LoadSettingsIntoForm();

        _messages.Add(new ChatMessage("assistant", "Assistant is ready. Configure settings on the left, then send a command.", DateTimeOffset.Now));
    }

    private async void SendButton_Click(object sender, RoutedEventArgs e)
    {
        await SendCurrentInputAsync();
    }

    private async void InputTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
        {
            e.Handled = true;
            await SendCurrentInputAsync();
        }
    }

    private async Task SendCurrentInputAsync()
    {
        var input = InputTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(input))
        {
            return;
        }

        InputTextBox.Clear();
        ToggleUi(isBusy: true, status: "Thinking...");
        _messages.Add(new ChatMessage("user", input, DateTimeOffset.Now));

        try
        {
            var response = await _assistantController.SendMessageAsync(_settings, input);
            _messages.Add(new ChatMessage("assistant", response, DateTimeOffset.Now));
            ToggleUi(isBusy: false, status: "Ready");
        }
        catch (Exception ex)
        {
            _messages.Add(new ChatMessage("assistant", $"Error: {ex.Message}", DateTimeOffset.Now));
            ToggleUi(isBusy: false, status: "Request failed");
        }
    }

    private void SaveSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        _settings = ReadSettingsFromForm();
        _assistantController.SaveSettings(_settings);
        ToggleUi(isBusy: false, status: "Settings saved.");
    }

    private void ReloadSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        LoadSettingsIntoForm();
        ToggleUi(isBusy: false, status: "Settings reloaded");
    }

    private void ClearChatButton_Click(object sender, RoutedEventArgs e)
    {
        _messages.Clear();
        _messages.Add(new ChatMessage("assistant", "Chat cleared.", DateTimeOffset.Now));
    }

    private void LoadSettingsIntoForm()
    {
        _settings = _assistantController.LoadSettings();
        ApiKeyBox.Password = _settings.ApiKey ?? string.Empty;
        ModelTextBox.Text = _settings.Model;
        EndpointTextBox.Text = _settings.Endpoint;
        SystemPromptTextBox.Text = _settings.SystemPrompt;
    }

    private AgentSettings ReadSettingsFromForm()
    {
        return new AgentSettings
        {
            ApiKey = string.IsNullOrWhiteSpace(ApiKeyBox.Password) ? null : ApiKeyBox.Password.Trim(),
            Model = string.IsNullOrWhiteSpace(ModelTextBox.Text) ? "gpt-4.1-mini" : ModelTextBox.Text.Trim(),
            Endpoint = string.IsNullOrWhiteSpace(EndpointTextBox.Text) ? "https://api.openai.com/v1/responses" : EndpointTextBox.Text.Trim(),
            SystemPrompt = string.IsNullOrWhiteSpace(SystemPromptTextBox.Text)
                ? "You are a practical desktop assistant that gives concise, actionable responses."
                : SystemPromptTextBox.Text.Trim()
        };
    }

    private void ToggleUi(bool isBusy, string status)
    {
        SendButton.IsEnabled = !isBusy;
        InputTextBox.IsEnabled = !isBusy;
        SaveSettingsButton.IsEnabled = !isBusy;
        ReloadSettingsButton.IsEnabled = !isBusy;
        StatusText.Text = status;
    }
}
