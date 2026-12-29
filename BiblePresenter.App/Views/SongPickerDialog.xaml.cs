using System.Windows;
using System.Windows.Input;
using BiblePresenter.App.Models;
using BiblePresenter.App.Services;
using MessageBox = System.Windows.MessageBox;

namespace BiblePresenter.App.Views;

public partial class SongPickerDialog : Window
{
    private readonly SongLibraryService _songLibrary;
    private List<(string Title, string FilePath)> _allSongs = new();

    public SetItem? Result { get; private set; }

    public SongPickerDialog(SongLibraryService songLibrary)
    {
        InitializeComponent();
        _songLibrary = songLibrary;
        Title = $"Add Song ({songLibrary.Folder})";
        RefreshList();
    }

    private void RefreshList()
    {
        _allSongs = _songLibrary.ListSongs();
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var filter = FilterBox.Text;
        List<(string Title, string FilePath)> filtered;
        if (string.IsNullOrWhiteSpace(filter))
        {
            filtered = _allSongs;
        }
        else if (LyricsModeRadio.IsChecked == true)
        {
            var matches = _songLibrary.Search(filter, byLyrics: true)
                .Select(r => r.Title)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            filtered = _allSongs.Where(s => matches.Contains(s.Title)).ToList();
        }
        else
        {
            filtered = _allSongs.Where(s => s.Title.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        SongsList.ItemsSource = filtered.Select(s => s.Title).ToList();
    }

    private void FilterBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) => ApplyFilter();

    private void Mode_Changed(object sender, RoutedEventArgs e)
    {
        if (FilterBox is null)
            return; // fires once during InitializeComponent, before the named elements exist yet

        ApplyFilter();
    }

    private void SongsList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        AddButton.IsEnabled = SongsList.SelectedItem is not null;
    }

    private void Add_Click(object sender, RoutedEventArgs e) => TryAddAndClose();

    private void SongsList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => TryAddAndClose();

    private void TryAddAndClose()
    {
        if (SongsList.SelectedItem is not string title)
            return;

        var match = _allSongs.FirstOrDefault(s => s.Title == title);
        if (match.FilePath is null)
            return;

        try
        {
            Result = _songLibrary.ResolveByTitle(title);
            DialogResult = true;
        }
        catch (BibleImportException ex)
        {
            MessageBox.Show(ex.Message, "Import failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
