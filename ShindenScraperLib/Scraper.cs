using HtmlAgilityPack;
using System.Net;
using System.Runtime.CompilerServices;
using System.Xml.Linq;

namespace ShindenScraperLib;

public class Scraper
{
    private HttpClient _client = MakeHttpClient();
    private HttpClient _noRedirectClient = MakeHttpClient(false);

    public async IAsyncEnumerable<Anime?> ScrapeAll(string? season, string? year, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string seasonUrl = season is not null && year is not null
            ? $"https://shinden.pl/series/season/{year}/{season.ToLowerInvariant()}"
            : await GetCurrentSeasonUrl(cancellationToken);

        HtmlNodeCollection? titleNodes;
        for (int pageNumber = 1; true; pageNumber += 1)
        {
            titleNodes = await GetTitleNodesFromPage(seasonUrl, pageNumber, cancellationToken);
            if (titleNodes is null)
                break;
     
            foreach (var titleNode in titleNodes)
            {
                string url = $"https://shinden.pl{titleNode.Attributes["href"].Value}";
                yield return await ScrapeAnimeDetails(url, cancellationToken);
            }
        }
    }

    private async Task<string> GetCurrentSeasonUrl([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string currentSeasonUrl = "https://shinden.pl/series/season/current";
        var rsp = await _client.GetAsync(currentSeasonUrl, cancellationToken);
        return rsp.RequestMessage!.RequestUri!.AbsoluteUri;
    }

    private async Task<HtmlNodeCollection?> GetTitleNodesFromPage(string seasonUrl, int pageNumber, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var rsp = await _client.GetAsync($"{seasonUrl}?page={pageNumber}", cancellationToken);
        if (!rsp.IsSuccessStatusCode)
            return null;

        var content = await rsp.Content.ReadAsStringAsync();
        var doc = new HtmlDocument();
        doc.LoadHtml(content);
        return doc.DocumentNode.SelectNodes("//li[contains(@class, 'sh-tagi-wynik')]/a[1]");
    }

    public async Task<Anime?> ScrapeAnimeDetails(string url, CancellationToken cancellationToken)
    {
        var rsp = await _client.GetAsync(url, cancellationToken);
        if (!rsp.IsSuccessStatusCode)
            return null;

        var content = await rsp.Content.ReadAsStringAsync();
        var doc = new HtmlDocument();
        doc.LoadHtml(content);

        string title = doc.DocumentNode
            .SelectNodes("//div[contains(@class, 'sh-tp-head')]/h1")
            .First()
            .InnerText
            .ConvertHTMLEntities()
            .Replace(",", "")
            .Replace("\"", "'");
        string ogladajAnimeUrl = MakeOgladajAnimeUrl(title);
        HtmlNodeCollection infoNodes = doc.DocumentNode
            .SelectNodes("//dl[contains(@class, 'sh-tp-info')]/dd");
        HtmlNodeCollection tagNodes = doc.DocumentNode
            .SelectNodes("//ul[contains(@class, 'sh-tp-tags')]/li/a[contains(@class, 'sh-tp-tag')]");

        string genres = "";
        string targetGroups = "";
        if (tagNodes is not null)
        {
            genres = string.Join(' ',
                tagNodes
                    .Where(node => node.Attributes["href"].Value.Contains("/genre/"))
                    .Select(node => node.InnerText.Trim()).ToArray()
                );
            targetGroups = string.Join(' ',
                tagNodes
                    .Where(node => node.Attributes["href"].Value.Contains("/targetgroup/"))
                    .Select(node => node.InnerText.Trim()).ToArray()
                );
        }

        return new()
        {
            Title = title.Trim(),
            AnimeType = infoNodes[0].InnerText.Trim(),
            Status = infoNodes[1].InnerText.Trim(),
            EmmisionDate = MakeDate(infoNodes[2].InnerText.Trim()),
            Genres = genres.Trim(),
            TargetGroups = targetGroups.Trim(),
            ShindenUrl = url.Trim(),
            OgladajAnimeUrl = await ValidateOgladajAnimeUrl(ogladajAnimeUrl, cancellationToken) ? ogladajAnimeUrl.Trim() : ""
        };
    }

    private static string MakeDate(string originalDate)
    {
        bool multiDate = originalDate.Contains(' ');
        if (multiDate)
        {
            int spaceIndex = originalDate.IndexOf(' ');
            originalDate = originalDate.Substring(0, spaceIndex);
        }

        return (originalDate.Where(c => c == '.').Count() < 2)
            ? $"??.{originalDate}"
            : originalDate;
    }

    public static string MakeOgladajAnimeUrl(string title)
    {
        title = title.Replace(" ", "-").Replace("/", "-");
        string path = string.Join("",
            title.Where(c => char.IsAsciiLetter(c) || char.IsAsciiDigit(c) || c == '-')
            .ToArray());
        return $"https://ogladajanime.pl/anime/{path}".ToLower();
    }

    private async Task<bool> ValidateOgladajAnimeUrl(string url, CancellationToken cancellationToken)
    {
        var rsp = await _noRedirectClient.GetAsync(url, cancellationToken);
        if (rsp.StatusCode == HttpStatusCode.OK)
        {
            return true;
        }
        else if (rsp.StatusCode == HttpStatusCode.Found)
        {
            IEnumerable<string>? location = new List<string>();
            if (!rsp.Headers.TryGetValues("location", out location))
                return false;
            return location.First() != "/";
        }
        else
        {
            return false;
        }
    }

    private static HttpClient MakeHttpClient(bool autoRedirect = true)
    {
        var handler = new HttpClientHandler
        {
            CookieContainer = new CookieContainer(),
            UseCookies = true,
            AllowAutoRedirect = autoRedirect
        };
        HttpClient client = new(handler);
        client.DefaultRequestHeaders.Add("Accept-Language", "pl,en-US;q=0.7,en;q=0.3");
        client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (X11; Linux x86_64; rv:143.0) Gecko/20100101 Firefox/143.0");
        return client;
    }
}

public static class StringExtensions
{
    extension(string str)
    {
        public string ConvertHTMLEntities() =>
        str.Replace("&amp;", "&")
           .Replace("&lt;", "<")
           .Replace("&gt;", ">")
           .Replace("&quot;", "'")
           .Replace("&#39;", "'")
           .Replace("&#039;", "'");
    }
}