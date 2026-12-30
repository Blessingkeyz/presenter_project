using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using BiblePresenter.App.Models;
using BiblePresenter.App.Services;

namespace BiblePresenter.App.Views;

/// <summary>
/// Beacon AI scripture helper. Asks Groq for references, then checks each one in the selected
/// translation so the operator sees real verse text before using it.
/// </summary>
public partial class BeaconAiBibleDialog : Window
{
    private const string ReferenceSystemPrompt =
        "You find Bible verses for a worship presentation app. " +
        "The request can be a reference, a topic, a feeling, a lyric, or a paraphrase. " +
        "Always search by meaning. Match verses that say the same idea in different words. " +
        "Do NOT look for an exact phrase. For example, the request \"instead of bronze I will give gold, instead of iron silver\" must return \"Isaiah 60:17\". " +
        "Return only a valid JSON object with this exact shape: {\"references\":[\"Book Chapter:Verse\"]}. " +
        "Give up to 5 references that best match the request, best first. Use standard English book names. " +
        "Return a range like \"1 Corinthians 13:4-7\" when the whole passage fits. " +
        "Return {\"references\":[]} only when the request has no connection to the Bible at all. " +
        "Do not include verse text. No words outside the JSON.";

    private readonly SearchIndexService _searchIndex = new();
    private readonly GroqService _groq = new();
    private readonly Translation _translation;
    private readonly string _groqApiKey;

    /// <summary>The reference the user picked, e.g. "John 3:16". Null when cancelled.</summary>
    public string? ResultReference { get; private set; }

    public BeaconAiBibleDialog(Translation translation, string groqApiKey = "")
    {
        InitializeComponent();
        _translation = translation;
        _groqApiKey = groqApiKey;
        _searchIndex.Load(translation);
        Title = $"Beacon AI ({translation.Abbreviation})";
        SubtitleText.Text = $"Bible reference finder ({translation.Abbreviation})";
        Loaded += (_, _) => QueryBox.Focus();
    }

    private sealed class ReferenceResponse
    {
        public List<string>? References { get; set; }
    }

    private sealed class Suggestion
    {
        public string Reference { get; init; } = "";
        public string Preview { get; init; } = "";
    }

    private async void Search_Click(object sender, RoutedEventArgs e) => await RunSearchAsync();

    private async void QueryBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;
        await RunSearchAsync();
    }

    private async Task RunSearchAsync()
    {
        var query = QueryBox.Text.Trim();
        ResultsList.ItemsSource = null;

        if (string.IsNullOrWhiteSpace(query))
        {
            HintText.Text = "Type a topic, a memory, or a reference. Then click Search.";
            return;
        }

        if (string.IsNullOrWhiteSpace(_groqApiKey))
        {
            System.Windows.MessageBox.Show(
                "No Groq API key is set. Open Settings, then paste your free Groq API key in the Beacon AI section.",
                "Beacon AI", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        SearchButton.IsEnabled = false;
        SearchButton.Content = "Searching...";
        HintText.Text = "Beacon AI is looking for verses...";
        try
        {
            var reply = await _groq.CompleteAsync(_groqApiKey, ReferenceSystemPrompt,
                $"Translation: {_translation.Abbreviation}\nRequest: {query}");
            var parsed = JsonSerializer.Deserialize<ReferenceResponse>(GroqService.ExtractJson(reply),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            var references = parsed?.References ?? new List<string>();

            var suggestions = new List<Suggestion>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var raw in references.Take(5))
            {
                var reference = CleanReference(raw);
                if (reference.Length == 0 || !seen.Add(reference))
                    continue;

                var verses = _searchIndex.Search(reference).Verses;
                if (verses.Count == 0)
                    continue;

                var preview = verses[0].Text;
                if (verses.Count > 1)
                    preview += $"  (+{verses.Count - 1} more)";
                suggestions.Add(new Suggestion { Reference = reference, Preview = preview });
            }

            ResultsList.ItemsSource = suggestions;
            HintText.Text = suggestions.Count == 0
                ? $"Beacon AI found no verse for \"{query}\" in {_translation.Abbreviation}. Try other words."
                : $"{suggestions.Count} suggestion{(suggestions.Count == 1 ? "" : "s")}. Click Use in search beside the one you want.";
        }
        catch (GroqException ex)
        {
            HintText.Text = ex.Message;
        }
        catch (JsonException)
        {
            HintText.Text = "Beacon AI's answer could not be read. Try again.";
        }
        finally
        {
            SearchButton.IsEnabled = true;
            SearchButton.Content = "Search";
        }
    }

    /// <summary>Removes notes such as "(NIV)" or quotes that the model may add around a reference.</summary>
    private static string CleanReference(string? raw)
    {
        var text = (raw ?? "").Trim().Trim('"', '\'', '.', ';');
        var paren = text.IndexOf('(');
        if (paren > 0)
            text = text[..paren].Trim();
        return text;
    }

    private void UseVerse_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: Suggestion suggestion })
            return;

        ResultReference = suggestion.Reference;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
