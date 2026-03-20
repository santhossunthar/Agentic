using Agent.Core.Controllers;
using Agent.Core.Models;
using Agent.Desktop.Data;
using CoreConstants = Agent.Core.Data.Constants;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Input;

namespace Agent.Desktop;

public partial class MainWindow : Window
{
    private const double CompactBreakpoint = 1024;
    private const double ChatSidebarFullWidth = 280;
    private const double SettingsSidebarFullWidth = 260;
    private const double CompactSidebarWidth = 240;
    private const double SidebarGapWidth = 0;

    private readonly IAssistantController _assistantController;
    private readonly ObservableCollection<ChatSession> _chatSessions = new();
    private AgentSettings _settings = new();
    private ChatSession? _activeChatSession;
    private int _newChatCounter = 1;
    private bool _isSidebarVisibleInCompact = true;

    public MainWindow(IAssistantController assistantController)
    {
        _assistantController = assistantController;
        InitializeComponent();

        LogoText.Text = Constants.DefaultLogoText;
        ChatHistoryList.ItemsSource = _chatSessions;
        InitializeSettingsSections();
        LoadSettingsIntoForm();
        ApplyThemeFromSettings();

        SwitchToChatWorkspace();
        UpdateMaximizeButtonGlyph();
        StateChanged += (_, _) => UpdateMaximizeButtonGlyph();
        SourceInitialized += MainWindow_SourceInitialized;
        SizeChanged += MainWindow_SizeChanged;
        Loaded += MainWindow_Loaded;
        UpdateResponsiveLayout();
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await LoadPersistedChatsAsync();
    }

    private void InitializeSettingsSections()
    {
        if (SettingsSectionList.Items.Count >= 4)
        {
            ((ListBoxItem)SettingsSectionList.Items[0]).Content = Constants.SettingsSectionConnection;
            ((ListBoxItem)SettingsSectionList.Items[1]).Content = Constants.SettingsSectionModel;
            ((ListBoxItem)SettingsSectionList.Items[2]).Content = Constants.SettingsSectionPrompt;
            ((ListBoxItem)SettingsSectionList.Items[3]).Content = Constants.SettingsSectionAppearance;
        }

        ThemeModeComboBox.Items.Clear();
        ThemeModeComboBox.Items.Add(Constants.ThemeOptionSystem);
        ThemeModeComboBox.Items.Add(Constants.ThemeOptionLight);
        ThemeModeComboBox.Items.Add(Constants.ThemeOptionDark);
        ThemeModeComboBox.SelectedIndex = 0;

        SettingsSectionList.SelectedIndex = 0;
    }

    private async Task LoadPersistedChatsAsync()
    {
        try
        {
            var sessions = await _assistantController.LoadChatSessionsAsync(Constants.LocalUserId);
            _chatSessions.Clear();

            foreach (var session in sessions.OrderByDescending(x => x.UpdatedAt))
            {
                _chatSessions.Add(new ChatSession(
                    session.SessionId,
                    session.Title,
                    session.CreatedAt,
                    session.UpdatedAt,
                    session.Messages));
            }

            if (_chatSessions.Count == 0)
            {
                var created = CreateNewChat();
                await PersistChatAsync(created);
                return;
            }

            ChatHistoryList.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            ToggleUi(isBusy: false, status: $"{Constants.StatusLoadChatsFailedPrefix}{ex.Message}");
            CreateNewChat();
        }
    }

    private ChatSession CreateNewChat()
    {
        var now = DateTimeOffset.UtcNow;
        var chat = new ChatSession(
            Guid.NewGuid().ToString("N"),
            $"{Constants.NewChatTitle} {_newChatCounter++}",
            now,
            now);
        chat.Messages.Add(new ChatMessage(Constants.RoleAssistant, Constants.StartupMessage, DateTimeOffset.Now));

        _chatSessions.Insert(0, chat);
        ChatHistoryList.SelectedItem = chat;
        return chat;
    }

    private void ChatHistoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ChatHistoryList.SelectedItem is not ChatSession selected)
        {
            return;
        }

        _activeChatSession = selected;
        MessagesList.ItemsSource = selected.Messages;
        SelectedChatTitleText.Text = selected.Title;
        ScrollToLatestMessage();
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

        if (_activeChatSession is null)
        {
            CreateNewChat();
        }

        if (_activeChatSession is null)
        {
            return;
        }

        InputTextBox.Clear();
        ToggleUi(isBusy: true, status: Constants.StatusThinking);

        _activeChatSession.Messages.Add(new ChatMessage(Constants.RoleUser, input, DateTimeOffset.Now));
        UpdateChatTitleFromFirstPrompt(_activeChatSession, input);
        ScrollToLatestMessage();

        var finalStatus = Constants.StatusReady;

        try
        {
            var context = BuildRequestContext();
            var response = await _assistantController.SendMessageAsync(_settings, input, context);
            _activeChatSession.Messages.Add(new ChatMessage(Constants.RoleAssistant, response, DateTimeOffset.Now));
            _activeChatSession.UpdatedAt = DateTimeOffset.UtcNow;
            await PersistChatAsync(_activeChatSession);
        }
        catch (Exception ex)
        {
            _activeChatSession.Messages.Add(new ChatMessage(Constants.RoleAssistant, $"{Constants.UiErrorPrefix}{ex.Message}", DateTimeOffset.Now));
            finalStatus = Constants.StatusRequestFailed;
        }
        finally
        {
            ScrollToLatestMessage();
            ToggleUi(isBusy: false, status: finalStatus);
        }
    }

    private void UpdateChatTitleFromFirstPrompt(ChatSession chat, string input)
    {
        if (!chat.Title.StartsWith(Constants.NewChatTitle, StringComparison.Ordinal))
        {
            return;
        }

        chat.Title = BuildChatTitle(input);
        chat.UpdatedAt = DateTimeOffset.UtcNow;
        SelectedChatTitleText.Text = chat.Title;
        ChatHistoryList.Items.Refresh();
    }

    private static string BuildChatTitle(string input)
    {
        var compact = input.Replace("\r", " ").Replace("\n", " ").Trim();
        if (compact.Length <= Constants.ChatTitlePreviewLength)
        {
            return compact;
        }

        return compact[..Constants.ChatTitlePreviewLength] + "...";
    }

    private void ScrollToLatestMessage()
    {
        if (_activeChatSession is null || _activeChatSession.Messages.Count == 0)
        {
            return;
        }

        MessagesList.ScrollIntoView(_activeChatSession.Messages[^1]);
    }

    private void NewChatButton_Click(object sender, RoutedEventArgs e)
    {
        var chat = CreateNewChat();
        _ = PersistChatAsync(chat);
        ToggleUi(isBusy: false, status: Constants.StatusReady);
    }

    private void ClearChatButton_Click(object sender, RoutedEventArgs e)
    {
        if (_activeChatSession is null)
        {
            return;
        }

        _activeChatSession.Messages.Clear();
        _activeChatSession.Messages.Add(new ChatMessage(Constants.RoleAssistant, Constants.ChatClearedMessage, DateTimeOffset.Now));
        _activeChatSession.UpdatedAt = DateTimeOffset.UtcNow;
        ScrollToLatestMessage();
        _ = PersistChatAsync(_activeChatSession);
    }

    private void OpenSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        SwitchToSettingsWorkspace();
    }

    private void BackToChatButton_Click(object sender, RoutedEventArgs e)
    {
        SwitchToChatWorkspace();
    }

    private void SwitchToChatWorkspace()
    {
        ChatWorkspaceGrid.Visibility = Visibility.Visible;
        SettingsWorkspaceGrid.Visibility = Visibility.Collapsed;
        UpdateResponsiveLayout();
        ToggleUi(isBusy: false, status: Constants.StatusReady);
    }

    private void SwitchToSettingsWorkspace()
    {
        ChatWorkspaceGrid.Visibility = Visibility.Collapsed;
        SettingsWorkspaceGrid.Visibility = Visibility.Visible;
        SettingsSectionList.SelectedIndex = 0;
        UpdateResponsiveLayout();
        ToggleUi(isBusy: false, status: Constants.StatusReady);
    }

    private void SettingsSectionList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SettingsSectionList.SelectedItem is not ListBoxItem selectedItem)
        {
            return;
        }

        var section = selectedItem.Tag?.ToString() ?? Constants.SettingsSectionConnection;
        ShowSettingsSection(section);
    }

    private void ShowSettingsSection(string section)
    {
        ConnectionSettingsPanel.Visibility = section == Constants.SettingsSectionConnection ? Visibility.Visible : Visibility.Collapsed;
        ModelSettingsPanel.Visibility = section == Constants.SettingsSectionModel ? Visibility.Visible : Visibility.Collapsed;
        PromptSettingsPanel.Visibility = section == Constants.SettingsSectionPrompt ? Visibility.Visible : Visibility.Collapsed;
        AppearanceSettingsPanel.Visibility = section == Constants.SettingsSectionAppearance ? Visibility.Visible : Visibility.Collapsed;
        SettingsTitleText.Text = section;
    }

    private void SaveSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _settings = ReadSettingsFromForm();
            _assistantController.SaveSettings(_settings);
            ApplyThemeFromSettings();
            ToggleUi(isBusy: false, status: Constants.StatusSettingsSaved);
        }
        catch (Exception ex)
        {
            ToggleUi(isBusy: false, status: $"{Constants.StatusSaveFailedPrefix}{ex.Message}");
        }
    }

    private void ReloadSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            LoadSettingsIntoForm();
            ApplyThemeFromSettings();
            ToggleUi(isBusy: false, status: Constants.StatusSettingsReloaded);
        }
        catch (Exception ex)
        {
            ToggleUi(isBusy: false, status: $"{Constants.StatusReloadFailedPrefix}{ex.Message}");
        }
    }

    private void LoadSettingsIntoForm()
    {
        _settings = _assistantController.LoadSettings();
        ApiKeyBox.Password = _settings.ApiKey ?? string.Empty;
        ModelTextBox.Text = _settings.Model;
        EndpointTextBox.Text = _settings.Endpoint;
        SystemPromptTextBox.Text = _settings.SystemPrompt;
        ThemeModeComboBox.SelectedItem = _settings.AppearanceMode switch
        {
            CoreConstants.AppearanceLight => Constants.ThemeOptionLight,
            CoreConstants.AppearanceDark => Constants.ThemeOptionDark,
            _ => Constants.ThemeOptionSystem
        };
    }

    private AgentSettings ReadSettingsFromForm()
    {
        return new AgentSettings
        {
            ApiKey = string.IsNullOrWhiteSpace(ApiKeyBox.Password) ? null : ApiKeyBox.Password.Trim(),
            Model = string.IsNullOrWhiteSpace(ModelTextBox.Text) ? CoreConstants.DefaultModel : ModelTextBox.Text.Trim(),
            Endpoint = string.IsNullOrWhiteSpace(EndpointTextBox.Text) ? CoreConstants.DefaultEndpoint : EndpointTextBox.Text.Trim(),
            SystemPrompt = string.IsNullOrWhiteSpace(SystemPromptTextBox.Text)
                ? CoreConstants.DefaultSystemPrompt
                : SystemPromptTextBox.Text.Trim(),
            AppearanceMode = ThemeModeComboBox.SelectedItem?.ToString() switch
            {
                Constants.ThemeOptionLight => CoreConstants.AppearanceLight,
                Constants.ThemeOptionDark => CoreConstants.AppearanceDark,
                _ => CoreConstants.AppearanceSystem
            }
        };
    }

    private void ToggleUi(bool isBusy, string status)
    {
        SendButton.IsEnabled = !isBusy;
        InputTextBox.IsEnabled = !isBusy;
        NewChatButton.IsEnabled = !isBusy;
        OpenSettingsButton.IsEnabled = !isBusy;
        SaveSettingsButton.IsEnabled = !isBusy;
        ReloadSettingsButton.IsEnabled = !isBusy;
        StatusText.Text = status;
    }

    private void CopyAssistantMessageButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ChatMessage message } ||
            !string.Equals(message.Role, Constants.RoleAssistant, StringComparison.Ordinal))
        {
            return;
        }

        try
        {
            Clipboard.SetText(message.Content ?? string.Empty);
            ToggleUi(isBusy: false, status: Constants.StatusResponseCopied);
        }
        catch (Exception ex)
        {
            ToggleUi(isBusy: false, status: $"{Constants.StatusCopyFailedPrefix}{ex.Message}");
        }
    }

    private async void RegenerateAssistantMessageButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ChatMessage message })
        {
            return;
        }

        await RegenerateAssistantMessageAsync(message);
    }

    private async Task RegenerateAssistantMessageAsync(ChatMessage assistantMessage)
    {
        if (_activeChatSession is null ||
            !string.Equals(assistantMessage.Role, Constants.RoleAssistant, StringComparison.Ordinal))
        {
            return;
        }

        var assistantIndex = _activeChatSession.Messages.IndexOf(assistantMessage);
        if (assistantIndex <= 0)
        {
            ToggleUi(isBusy: false, status: Constants.StatusRegenerateNoPrompt);
            return;
        }

        ChatMessage? promptMessage = null;
        for (var i = assistantIndex - 1; i >= 0; i--)
        {
            var candidate = _activeChatSession.Messages[i];
            if (string.Equals(candidate.Role, Constants.RoleUser, StringComparison.Ordinal))
            {
                promptMessage = candidate;
                break;
            }
        }

        if (promptMessage is null || string.IsNullOrWhiteSpace(promptMessage.Content))
        {
            ToggleUi(isBusy: false, status: Constants.StatusRegenerateNoPrompt);
            return;
        }

        ToggleUi(isBusy: true, status: Constants.StatusRegenerating);

        try
        {
            var context = BuildRequestContext();
            var response = await _assistantController.SendMessageAsync(_settings, promptMessage.Content, context);
            var regenerated = new ChatMessage(Constants.RoleAssistant, response, DateTimeOffset.Now);
            _activeChatSession.Messages[assistantIndex] = regenerated;
            _activeChatSession.UpdatedAt = DateTimeOffset.UtcNow;
            await PersistChatAsync(_activeChatSession);
            ScrollToLatestMessage();
            ToggleUi(isBusy: false, status: Constants.StatusResponseRegenerated);
        }
        catch (Exception ex)
        {
            ToggleUi(isBusy: false, status: $"{Constants.StatusRegenerateFailedPrefix}{ex.Message}");
        }
    }

    private void TopBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleWindowState();
            return;
        }

        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void MinimizeWindowButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void MaximizeWindowButton_Click(object sender, RoutedEventArgs e)
    {
        ToggleWindowState();
    }

    private void ToggleWindowState()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        UpdateMaximizeButtonGlyph();
    }

    private void UpdateMaximizeButtonGlyph()
    {
        MaximizeWindowButton.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
    }

    private void CloseWindowButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateResponsiveLayout();
    }

    private void MenuToggleButton_Click(object sender, RoutedEventArgs e)
    {
        _isSidebarVisibleInCompact = !_isSidebarVisibleInCompact;
        UpdateResponsiveLayout();
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        if (PresentationSource.FromVisual(this) is HwndSource source)
        {
            source.AddHook(WindowProc);
        }
    }

    private IntPtr WindowProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmGetMinMaxInfo)
        {
            AdjustMaximizedSizeAndPosition(hwnd, lParam);
            handled = true;
        }

        return IntPtr.Zero;
    }

    private void ApplyThemeFromSettings()
    {
        var mode = _settings.AppearanceMode;
        if (string.Equals(mode, CoreConstants.AppearanceSystem, StringComparison.OrdinalIgnoreCase))
        {
            mode = IsWindowsDarkModeEnabled() ? CoreConstants.AppearanceDark : CoreConstants.AppearanceLight;
        }

        if (string.Equals(mode, CoreConstants.AppearanceDark, StringComparison.OrdinalIgnoreCase))
        {
            ApplyDarkTheme();
            return;
        }

        ApplyLightTheme();
    }

    private static bool IsWindowsDarkModeEnabled()
    {
        try
        {
            const string personalizePath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
            using var key = Registry.CurrentUser.OpenSubKey(personalizePath);
            var value = key?.GetValue("AppsUseLightTheme");
            if (value is int intValue)
            {
                return intValue == 0;
            }
        }
        catch
        {
        }

        return false;
    }

    private void ApplyLightTheme()
    {
        SetBrushColor("ShellBrush", "#EFEFF2");
        SetBrushColor("PanelBrush", "#FFFFFF");
        SetBrushColor("PanelAltBrush", "#F5F5F5");
        SetBrushColor("BorderBrushSoft", "#C8C8C8");
        SetBrushColor("PrimaryTextBrush", "#1F1F1F");
        SetBrushColor("MutedTextBrush", "#555555");
        SetBrushColor("AccentBrush", "#0078D7");
        SetBrushColor("AccentDarkBrush", "#006CBE");
        SetBrushColor("UserBubbleBrush", "#EAF2FF");
        SetBrushColor("AssistantBubbleBrush", "#F7F7F7");
        SetBrushColor("SidebarBrush", "#E6E6E6");
        SetBrushColor("SidebarAltBrush", "#DADADA");
        SetBrushColor("SidebarTextBrush", "#1F1F1F");
        SetBrushColor("SidebarMutedTextBrush", "#4B4B4B");
        SetBrushColor("SidebarItemHoverBrush", "#D0D0D0");
        SetBrushColor("SidebarItemSelectedBrush", "#C4DDF6");
        SetBrushColor("SidebarBorderBrush", "#BFBFBF");
        SetBrushColor("SidebarButtonHoverBrush", "#CFCFCF");
        SetBrushColor("SidebarItemSelectedBorderBrush", "#7DA2CE");
        SetBrushColor("InputBackgroundBrush", "#FFFFFF");
        SetBrushColor("InputBorderBrush", "#B8B8B8");
        SetBrushColor("ComboItemHoverBrush", "#EAF2FF");
        SetBrushColor("ComboItemSelectedBrush", "#D9E9FB");
        SetBrushColor("TopBarBrush", "#F3F3F3");
        SetBrushColor("FooterBrush", "#F3F3F3");
        SetBrushColor("WindowBorderBrush", "#BDBDBD");
        SetBrushColor("TitleBarButtonHoverBrush", "#E5F1FB");
    }

    private void ApplyDarkTheme()
    {
        SetBrushColor("ShellBrush", "#2D2D30");
        SetBrushColor("PanelBrush", "#252526");
        SetBrushColor("PanelAltBrush", "#333333");
        SetBrushColor("BorderBrushSoft", "#3F3F46");
        SetBrushColor("PrimaryTextBrush", "#F3F3F3");
        SetBrushColor("MutedTextBrush", "#C0C0C0");
        SetBrushColor("AccentBrush", "#0E639C");
        SetBrushColor("AccentDarkBrush", "#1177BB");
        SetBrushColor("UserBubbleBrush", "#264F78");
        SetBrushColor("AssistantBubbleBrush", "#333333");
        SetBrushColor("SidebarBrush", "#1E1E1E");
        SetBrushColor("SidebarAltBrush", "#2D2D30");
        SetBrushColor("SidebarTextBrush", "#F3F3F3");
        SetBrushColor("SidebarMutedTextBrush", "#CCCCCC");
        SetBrushColor("SidebarItemHoverBrush", "#3A3D41");
        SetBrushColor("SidebarItemSelectedBrush", "#264F78");
        SetBrushColor("SidebarBorderBrush", "#3F3F46");
        SetBrushColor("SidebarButtonHoverBrush", "#3A3D41");
        SetBrushColor("SidebarItemSelectedBorderBrush", "#3B6E99");
        SetBrushColor("InputBackgroundBrush", "#1E1E1E");
        SetBrushColor("InputBorderBrush", "#3F3F46");
        SetBrushColor("ComboItemHoverBrush", "#3A3D41");
        SetBrushColor("ComboItemSelectedBrush", "#264F78");
        SetBrushColor("TopBarBrush", "#2D2D30");
        SetBrushColor("FooterBrush", "#2D2D30");
        SetBrushColor("WindowBorderBrush", "#3F3F46");
        SetBrushColor("TitleBarButtonHoverBrush", "#3A3D41");
    }

    private void SetBrushColor(string key, string hex)
    {
        if (Resources[key] is SolidColorBrush brush)
        {
            var targetColor = (Color)ColorConverter.ConvertFromString(hex);

            if (brush.IsFrozen)
            {
                var mutableBrush = brush.Clone();
                mutableBrush.Color = targetColor;
                Resources[key] = mutableBrush;
                return;
            }

            brush.Color = targetColor;
        }
    }

    private void UpdateResponsiveLayout()
    {
        var isCompact = ActualWidth < CompactBreakpoint;

        if (!isCompact)
        {
            _isSidebarVisibleInCompact = true;
        }

        MenuToggleButton.Visibility = isCompact ? Visibility.Visible : Visibility.Collapsed;

        if (ChatWorkspaceGrid.Visibility == Visibility.Visible)
        {
            ApplySidebarLayout(ChatSidebarColumn, ChatSidebarGapColumn, isCompact, ChatSidebarFullWidth);
            ChatSidebarBorder.Visibility = SidebarShouldBeVisible(isCompact) ? Visibility.Visible : Visibility.Collapsed;
        }
        else
        {
            ApplySidebarLayout(SettingsSidebarColumn, SettingsSidebarGapColumn, isCompact, SettingsSidebarFullWidth);
            SettingsSidebarBorder.Visibility = SidebarShouldBeVisible(isCompact) ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private bool SidebarShouldBeVisible(bool isCompact)
    {
        return !isCompact || _isSidebarVisibleInCompact;
    }

    private void ApplySidebarLayout(ColumnDefinition sidebarColumn, ColumnDefinition gapColumn, bool isCompact, double fullWidth)
    {
        if (!isCompact)
        {
            sidebarColumn.Width = new GridLength(fullWidth);
            gapColumn.Width = new GridLength(SidebarGapWidth);
            return;
        }

        if (_isSidebarVisibleInCompact)
        {
            sidebarColumn.Width = new GridLength(CompactSidebarWidth);
            gapColumn.Width = new GridLength(SidebarGapWidth);
            return;
        }

        sidebarColumn.Width = new GridLength(0);
        gapColumn.Width = new GridLength(0);
    }

    private static void AdjustMaximizedSizeAndPosition(IntPtr hwnd, IntPtr lParam)
    {
        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        if (monitor == IntPtr.Zero)
        {
            return;
        }

        var monitorInfo = new MonitorInfo();
        monitorInfo.Size = Marshal.SizeOf(typeof(MonitorInfo));
        if (!GetMonitorInfo(monitor, ref monitorInfo))
        {
            return;
        }

        var minMaxInfo = Marshal.PtrToStructure<MinMaxInfo>(lParam);
        var workArea = monitorInfo.WorkArea;
        var monitorArea = monitorInfo.MonitorArea;

        minMaxInfo.MaxPosition.X = Math.Abs(workArea.Left - monitorArea.Left);
        minMaxInfo.MaxPosition.Y = Math.Abs(workArea.Top - monitorArea.Top);
        minMaxInfo.MaxSize.X = Math.Abs(workArea.Right - workArea.Left);
        minMaxInfo.MaxSize.Y = Math.Abs(workArea.Bottom - workArea.Top);

        Marshal.StructureToPtr(minMaxInfo, lParam, true);
    }

    private const int WmGetMinMaxInfo = 0x0024;
    private static readonly IntPtr MonitorDefaultToNearest = new(0x00000002);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, IntPtr flags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfo lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public Point Reserved;
        public Point MaxSize;
        public Point MaxPosition;
        public Point MinTrackSize;
        public Point MaxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect MonitorArea;
        public Rect WorkArea;
        public int Flags;
    }

    private AssistantRequestContext BuildRequestContext()
    {
        var sessionId = _activeChatSession?.Id ?? "default-session";
        return new AssistantRequestContext(sessionId, Constants.LocalUserId);
    }

    private async Task PersistChatAsync(ChatSession session)
    {
        var record = new ChatSessionRecord
        {
            SessionId = session.Id,
            UserId = Constants.LocalUserId,
            Title = session.Title,
            CreatedAt = session.CreatedAt,
            UpdatedAt = session.UpdatedAt == default ? DateTimeOffset.UtcNow : session.UpdatedAt,
            Messages = session.Messages.ToList()
        };

        await _assistantController.SaveChatSessionAsync(record);
    }

    private sealed class ChatSession(
        string id,
        string title,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt,
        IEnumerable<ChatMessage>? messages = null)
    {
        public string Id { get; } = id;
        public string Title { get; set; } = title;
        public DateTimeOffset CreatedAt { get; } = createdAt;
        public DateTimeOffset UpdatedAt { get; set; } = updatedAt;
        public ObservableCollection<ChatMessage> Messages { get; } = new(messages ?? []);
    }
}
