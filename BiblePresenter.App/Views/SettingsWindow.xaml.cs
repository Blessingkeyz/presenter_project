using System.Collections.ObjectModel;
using System.Windows;
using BiblePresenter.App.Models;
using BiblePresenter.App.Services;
using BiblePresenter.App.ViewModels;
using Screen = System.Windows.Forms.Screen;

namespace BiblePresenter.App.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _viewModel;
    private readonly GroqService _groq = new();

    public TextStyle? ResultScripture { get; private set; }
    public TextStyle? ResultSong { get; private set; }
    public Screen? ResultScreen { get; private set; }
    public string ResultGroqApiKey { get; private set; } = "";

    public SettingsWindow(TextStyle scripture, TextStyle song, ObservableCollection<BackgroundMedia> backgrounds,
        MediaLibraryService mediaService, IReadOnlyList<Screen> screens, Screen? selectedScreen, string groqApiKey = "")
    {
        InitializeComponent();
        _viewModel = new SettingsViewModel(scripture, song, backgrounds, mediaService, screens, selectedScreen);
        DataContext = _viewModel;
        GroqKeyBox.Password = groqApiKey;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        ResultScripture = _viewModel.Scripture.ToTextStyle();
        ResultSong = _viewModel.Song.ToTextStyle();
        ResultScreen = _viewModel.SelectedScreen;
        ResultGroqApiKey = GroqKeyBox.Password.Trim();
        DialogResult = true;
    }

    private void GroqPaste_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (System.Windows.Clipboard.ContainsText())
            {
                GroqKeyBox.Password = System.Windows.Clipboard.GetText().Trim();
                GroqTestStatus.Text = "Key pasted. Click Test to check it, then Save Settings.";
            }
            else
            {
                GroqTestStatus.Text = "The clipboard has no text to paste.";
            }
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            GroqTestStatus.Text = "Could not read the clipboard. Try again.";
        }
    }

    private async void GroqTest_Click(object sender, RoutedEventArgs e)
    {
        var key = GroqKeyBox.Password.Trim();
        if (key.Length == 0)
        {
            GroqTestStatus.Text = "Paste a Groq API key first.";
            return;
        }

        GroqTestButton.IsEnabled = false;
        GroqTestStatus.Text = "Checking the key...";
        try
        {
            await _groq.TestKeyAsync(key);
            GroqTestStatus.Text = "Key works. Click Save Settings to keep it.";
        }
        catch (GroqException ex)
        {
            GroqTestStatus.Text = ex.Message;
        }
        finally
        {
            GroqTestButton.IsEnabled = true;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
