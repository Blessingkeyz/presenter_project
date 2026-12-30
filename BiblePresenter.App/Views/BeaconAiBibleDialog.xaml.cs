using System.Windows;
using System.Windows.Input;
using BiblePresenter.App.Models;
using BiblePresenter.App.Services;

namespace BiblePresenter.App.Views;

/// <summary>
/// Beacon AI scripture helper. For now the results come from the normal search index; the AI
/// suggestion step can replace <see cref="RunSearch"/> later without changing the window flow.
/// </summary>
public partial class BeaconAiBibleDialog : Window
{
    private readonly SearchIndexService _searchIndex = new();
    private readonly Translation _translation;

    /// <summary>The reference the user picked, e.g. "John 3:16". Null when cancelled.</summary>
    public string? ResultReference { get; private set; }

    public BeaconAiBibleDialog(Translation translation)
    {
        InitializeComponent();
        _translation = translation;
        _searchIndex.Load(translation);
        Title = $"Beacon AI ({translation.Abbreviation})";
        SubtitleText.Text = $"Bible reference finder ({translation.Abbreviation})";
        Loaded += (_, _) => QueryBox.Focus();
    }

    private void Search_Click(object sender, RoutedEventArgs e) => RunSearch();

    private void QueryBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        RunSearch();
        e.Handled = true;
    }

    private void RunSearch()
    {
        var query = QueryBox.Text.Trim();
        ResultsList.ItemsSource = null;

        if (string.IsNullOrWhiteSpace(query))
        {
            HintText.Text = "Type a topic, a memory, or a reference. Then click Search.";
            return;
        }

        var result = _searchIndex.Search(query);
        ResultsList.ItemsSource = result.Verses;
        HintText.Text = result.Verses.Count == 0
            ? $"No verses match \"{query}\" in {_translation.Abbreviation}. Try other words or a reference."
            : $"{result.Verses.Count} verse{(result.Verses.Count == 1 ? "" : "s")} found. Click Use in search beside the one you want.";
    }

    private void UseVerse_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: Verse verse })
            return;

        ResultReference = verse.Reference;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
