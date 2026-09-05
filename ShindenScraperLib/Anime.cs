using System.Globalization;

namespace ShindenScraperLib;

public class Anime : IComparable
{
    public required string Title { get; set; }
    public required string AnimeType { get; set; }
    public required string Status { get; set; }
    public required string EmmisionDate { get; set; }
    public required string Genres { get; set; }
    public required string TargetGroups { get; set; }
    public required string ShindenUrl { get; set; }
    public required string OgladajAnimeUrl { get; set; }

    public override string ToString()
    {
        return @$"{Title}
- Status: {Status}
- Typ: {AnimeType}
- Grupa docelowa: {TargetGroups}
- Gatunek: {Genres}
- Data emisji: {EmmisionDate}
- Shinden: {ShindenUrl}
- OgladajAnime: {OgladajAnimeUrl}";
    }

    public string ToCsv() => $"\"{TargetGroups}\",\"{Title}\",\"{EmmisionDate}\",\"{OgladajAnimeUrl}\",\"{ShindenUrl}\"";
    public static string CsvHeaders => "Grupa docelowa,Tytuł,Data emisji,Ogladajanime,Shinden";

    public int CompareTo(object? obj)
    {
        if (obj is null)
            throw new ArgumentNullException();
        
        Anime? other = obj as Anime;
        if (EmmisionDate != other!.EmmisionDate)
        {
            DateTime date1 = DateTime.ParseExact(EmmisionDate.Replace("??", "01"), "dd.MM.yyyy", CultureInfo.InvariantCulture);
            DateTime date2 = DateTime.ParseExact(other.EmmisionDate.Replace("??", "01"), "dd.MM.yyyy", CultureInfo.InvariantCulture);
            bool date1DayUnknown = EmmisionDate.Contains('?');
            bool date2DayUnknown = other.EmmisionDate.Contains('?');

            if (date1DayUnknown)
                date1 = new DateTime(date1.Year, date1.Month, DateTime.DaysInMonth(date1.Year, date1.Month));
            if (date2DayUnknown)
                date2 = new DateTime(date2.Year, date2.Month, DateTime.DaysInMonth(date2.Year, date2.Month));
            
            var cmp = date1.CompareTo(date2);
            if (cmp == 0)
            {
                if (date1DayUnknown && date2DayUnknown)
                    return 0;
                if (date1DayUnknown)
                    return 1;
                if (date2DayUnknown)
                    return -1;
            }
            return cmp;
        }
        else
        {
            return Title.CompareTo(other.Title);
        }
    }
};
