using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ShindenScraperLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static ShindenScraper.AppState;

namespace ShindenScraper;

public partial class MainWindow : Window
{
    private MainWindowViewModel? _dataContext;
    private CancellationTokenSource _cancellationTokenSource = new();
    private Dictionary<CheckBox, DataGridColumn> _checkBoxToColumnDict = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel();
        _dataContext = DataContext as MainWindowViewModel;

        InitializeSeasonPickers();

        var appState = AppState.Load();
        if (appState is not null)
            ApplyAppState(appState);

        CorelateCheckBoxesWithColumns();
        SetColumnsVisibility();

        if (appState is not null)
            ApplyDisplayIndices(appState);
    }

    private void InitializeSeasonPickers()
    {
        int range = 10;
        SeasonPicker.ItemsSource = new List<string>() { "Spring", "Summer", "Autumn", "Winter" };
        YearPicker.ItemsSource = Enumerable.Range(System.DateTime.Now.Year - range + 1, range);
    }

    private void CorelateCheckBoxesWithColumns()
    {
        foreach (var column in AnimeListDataGrid.Columns)
        {
            switch (column.Header.ToString())
            {
                case "Kategoria": _checkBoxToColumnDict[Column_AnimeType] = column; break;
                case "Tytuł": _checkBoxToColumnDict[Column_Title] = column; break;
                case "Status": _checkBoxToColumnDict[Column_Status] = column; break;
                case "Data Emisji": _checkBoxToColumnDict[Column_EmmisionDate] = column; break;
                case "Gatunek": _checkBoxToColumnDict[Column_Genres] = column; break;
                case "Grupa Docelowa": _checkBoxToColumnDict[Column_TargetGroups] = column; break;
                case "Shinden": _checkBoxToColumnDict[Column_ShindenUrl] = column; break;
                case "OgladajAnime": _checkBoxToColumnDict[Column_OgladajAnimeUrl] = column; break;
            }
        }
    }

    private void SetColumnsVisibility()
    {
        foreach (var pair in _checkBoxToColumnDict)
            pair.Value.IsVisible = (bool)pair.Key.IsChecked!;
    }

    private IEnumerable<string> GetAcceptedAnimeTypes()
    {
        CheckBox[] controls = [Type_TV, Type_Movie, Type_OVA, Type_ONA, Type_Special];
        return controls.Where(c => (bool)c.IsChecked!).Select(c => AnimeTypeAsCorrectString(c.Content!.ToString())!);
    }

    private string AnimeTypeAsCorrectString(string animeType) => animeType switch
    {
        "Movie" => "Film",
        "Special" => "Odcinek Specjalny",
        _ => animeType
    };

    private IEnumerable<string> GetCsvHeaders() =>
        AnimeListDataGrid.Columns
            .Where(c => c.IsVisible)
            .OrderBy(c => c.DisplayIndex)
            .Select(c => c.Header.ToString())!;

    private string AnimeToCsv(Anime anime, IEnumerable<string> headers)
    {
        IEnumerable<string> fields = headers.Select(header => header switch
        {
            "Kategoria" => anime.AnimeType,
            "Tytuł" => anime.Title,
            "Status" => anime.Status,
            "Data Emisji" => anime.EmmisionDate,
            "Gatunek" => anime.Genres,
            "Grupa Docelowa" => anime.TargetGroups,
            "Shinden" => anime.ShindenUrl,
            "OgladajAnime" => anime.OgladajAnimeUrl,
            _ => throw new ArgumentException($"unknown header: {header}")
        });
        return new StringBuilder().AppendJoin(',', fields).ToString();
    }

    private Column? ColumnFromHeader(string? header) => header switch
    {
        "Kategoria" => Column.AnimeType,
        "Tytuł" => Column.Title,
        "Status" => Column.Status,
        "Data Emisji" =>Column.EmmisionDate,
        "Gatunek" => Column.Genres,
        "Grupa Docelowa" =>Column.TargetGroups,
        "Shinden" => Column.ShindenUrl,
        "OgladajAnime" => Column.OgladajAnimeUrl,
        _ => null
    };


    private void SaveAppState() => BuildAppStateFromUI().Save();

    private AppState BuildAppStateFromUI()
    {
        var types = new Dictionary<AnimeType, bool>()
        {
            [AnimeType.TV] = (bool)Type_TV.IsChecked!,
            [AnimeType.Movie] = (bool)Type_Movie.IsChecked!,
            [AnimeType.OVA] = (bool)Type_OVA.IsChecked!,
            [AnimeType.ONA] = (bool)Type_ONA.IsChecked!,
            [AnimeType.Special] = (bool)Type_Special.IsChecked!,
        };

        var columns = new Dictionary<Column, bool>()
        {
            [Column.AnimeType] = (bool)Column_AnimeType.IsChecked!,
            [Column.Title] = (bool)Column_Title.IsChecked!,
            [Column.Status] = (bool)Column_Status.IsChecked!,
            [Column.EmmisionDate] = (bool)Column_EmmisionDate.IsChecked!,
            [Column.Genres] = (bool)Column_Genres.IsChecked!,
            [Column.TargetGroups] = (bool)Column_TargetGroups.IsChecked!,
            [Column.ShindenUrl] = (bool)Column_ShindenUrl.IsChecked!,
            [Column.OgladajAnimeUrl] = (bool)Column_OgladajAnimeUrl.IsChecked!,
        };

        Dictionary<Column, int> displayIndices = new();
        foreach (var col in AnimeListDataGrid.Columns)
        {
            var columnHeader = col.Header?.ToString();
            if (string.IsNullOrEmpty(columnHeader))
                continue;

            Column? column = ColumnFromHeader(columnHeader)!;
            if (column is not null)
                displayIndices[(Column)column] = col.DisplayIndex;
        }

        return new AppState {
            TypeStates = types,
            ColumnStates = columns,
            ColumnDisplayIndices = displayIndices
        };
    }

    private void ApplyAppState(AppState state)
    {
        if (state.TypeStates is not null)
        {
            if (state.TypeStates.TryGetValue(AnimeType.TV, out var v)) Type_TV.IsChecked = v;
            if (state.TypeStates.TryGetValue(AnimeType.Movie, out var v2)) Type_Movie.IsChecked = v2;
            if (state.TypeStates.TryGetValue(AnimeType.OVA, out var v3)) Type_OVA.IsChecked = v3;
            if (state.TypeStates.TryGetValue(AnimeType.ONA, out var v4)) Type_ONA.IsChecked = v4;
            if (state.TypeStates.TryGetValue(AnimeType.Special, out var v5)) Type_Special.IsChecked = v5;
        }

        if (state.ColumnStates is not null)
        {
            if (state.ColumnStates.TryGetValue(Column.AnimeType, out var c1)) Column_AnimeType.IsChecked = c1;
            if (state.ColumnStates.TryGetValue(Column.Title, out var c2)) Column_Title.IsChecked = c2;
            if (state.ColumnStates.TryGetValue(Column.Status, out var c3)) Column_Status.IsChecked = c3;
            if (state.ColumnStates.TryGetValue(Column.EmmisionDate, out var c4)) Column_EmmisionDate.IsChecked = c4;
            if (state.ColumnStates.TryGetValue(Column.Genres, out var c5)) Column_Genres.IsChecked = c5;
            if (state.ColumnStates.TryGetValue(Column.TargetGroups, out var c6)) Column_TargetGroups.IsChecked = c6;
            if (state.ColumnStates.TryGetValue(Column.ShindenUrl, out var c7)) Column_ShindenUrl.IsChecked = c7;
            if (state.ColumnStates.TryGetValue(Column.OgladajAnimeUrl, out var c8)) Column_OgladajAnimeUrl.IsChecked = c8;
        }
    }

    private void ApplyDisplayIndices(AppState state)
    {
        if (state.ColumnDisplayIndices is null)
            return;

        foreach (var col in AnimeListDataGrid.Columns)
        {
            var columnHeader = col.Header?.ToString();
            if (string.IsNullOrEmpty(columnHeader))
                continue;

            Column? column = ColumnFromHeader(columnHeader);
            if (column is not null && state.ColumnDisplayIndices.TryGetValue((Column)column, out var idx))
            {
                try { col.DisplayIndex = idx; } catch { }
            }
        }
    }

    // Controls Handles
    private void ColumnToggleChecked(object sender, RoutedEventArgs args)
    {
        SetColumnsVisibility();
        SaveAppState();
    }

    private void TypeToggleChecked(object sender, RoutedEventArgs args)
    {
        SaveAppState();
    }

    private void CurrentSeasonToggleChecked(object sender, RoutedEventArgs args)
    {
        CheckBox? tgl = sender as CheckBox;
        if (tgl is not null)
        {
            SeasonPicker.IsEnabled = !tgl.IsChecked ?? true;
            YearPicker.IsEnabled = !tgl.IsChecked ?? true;
        }
    }

    private void ColumnReordered(object sender, DataGridColumnEventArgs args)
    {
        SaveAppState();
    }

    private async void ScrapeClicked(object sender, RoutedEventArgs args)
    {
        _cancellationTokenSource.Cancel();
        if (!_cancellationTokenSource!.TryReset())
        {
            _cancellationTokenSource.Dispose();
            _cancellationTokenSource = new();
        }
        _dataContext!.AnimeList.Clear();
        CreateCsvButton.IsEnabled = false;

        Scraper scraper = new();
        try
        {
            string? season = (bool)CurrentSeasonToggle.IsChecked! ? null : SeasonPicker.SelectedValue!.ToString();
            string? year = (bool)CurrentSeasonToggle.IsChecked! ? null : YearPicker.SelectedValue!.ToString();
            await foreach (Anime? anime in scraper.ScrapeAll(season, year, _cancellationTokenSource!.Token))
            {
                if (anime is not null)
                    _dataContext!.AnimeList.Add(anime);
            }
        }
        catch (TaskCanceledException)
        {
            return;
        }

        CreateCsvButton.IsEnabled = true;
    }

    private async void CreateCsvClicked(object sender, RoutedEventArgs args)
    {
        var file = await TopLevel.GetTopLevel(this)!.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = "anime_season",
            DefaultExtension = "csv"
        });

        var acceptedTypes = GetAcceptedAnimeTypes();
        List<Anime> sortedAnime = [.. _dataContext!.AnimeList];
        sortedAnime.Sort();

        IEnumerable<string> headers = GetCsvHeaders();
        File.WriteAllText(file!.Path.AbsolutePath, new StringBuilder().AppendJoin(',', headers) + "\n");
        foreach (Anime anime in sortedAnime)
            if (acceptedTypes.Any(t => t.Equals(anime.AnimeType, StringComparison.OrdinalIgnoreCase)))
                File.AppendAllText(file!.Path.AbsolutePath, AnimeToCsv(anime, headers) + "\n");
    }
}