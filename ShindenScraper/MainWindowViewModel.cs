using CommunityToolkit.Mvvm.ComponentModel;
using ShindenScraperLib;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ShindenScraper
{
    public class MainWindowViewModel : ObservableObject
    {
        public ObservableCollection<Anime> AnimeList { get; } = new(new List<Anime>());
    }
}
