using HtmlAgilityPack;
using System.Net;
using System.Runtime.CompilerServices;
using System.Xml.Linq;

namespace ShindenScraperLib;

public class Scraper
{
    private const string CurrentSeasonUrl = "https://shinden.pl/series/season/current";
    private HttpClient _client = MakeHttpClient();
    private HttpClient _noRedirectClient = MakeHttpClient(false);

    public async IAsyncEnumerable<Anime?> ScrapeAll([EnumeratorCancellation]CancellationToken cancellationToken, string? season, string? year)
    {
        string seasonUrl = season is not null && year is not null
            ? $"https://shinden.pl/series/season/{year}/{season.ToLowerInvariant()}"
            : CurrentSeasonUrl;

        var rsp = await _client.GetAsync(seasonUrl, cancellationToken);
        if (!rsp.IsSuccessStatusCode)
            yield return null;

        var content = await rsp.Content.ReadAsStringAsync();
        var doc = new HtmlDocument();
        doc.LoadHtml(content);
        HtmlNodeCollection titleNodes = doc.DocumentNode
            .SelectNodes("//h3[contains(@class, 'box-title')]/a");

        foreach (var titleNode in titleNodes)
        {
            string url = $"https://shinden.pl{titleNode.Attributes["href"].Value}";
            yield return await ScrapeAnimeDetails(url, cancellationToken);
        }
    }

    public async Task<Anime> ScrapeAnimeDetails(string url, CancellationToken cancellationToken)
    {
        var rsp = await _client.GetAsync(url, cancellationToken);
        var content = await rsp.Content.ReadAsStringAsync();
        var doc = new HtmlDocument();
        doc.LoadHtml(content);

        string title = doc.DocumentNode
            .SelectNodes("//h1[contains(@class, 'page-title')]/span[contains(@class, 'title')]")
            .First()
            .InnerText
            .Replace(",", "")
            .Replace("\"", "'");
        string ogladajAnimeUrl = MakeOgladajAnimeUrl(title);
        HtmlNodeCollection infoNodes = doc.DocumentNode
            .SelectNodes("//dl[contains(@class, 'info-aside-list')]/dd");
        HtmlNodeCollection tagNodes = doc.DocumentNode
            .SelectNodes("//ul[contains(@class, 'tags')]/li/a[contains(@class, 'button-with-tip')]");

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

    private static string MakeDate(string originalDate) =>
        (originalDate.Where(c => c == '.').Count() < 2)
            ? $"??.{originalDate}"
            : originalDate;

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