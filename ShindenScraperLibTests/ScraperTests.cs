namespace ShindenScraperLibTests;

using ShindenScraperLib;

public class ScraperTests
{
    [Test]
    public async Task ScrapeAnimeDetails()
    {
        string url = "https://shinden.pl/series/68750-boku-no-hero-academia-final-season";
        Scraper scraper = new();
        CancellationTokenSource tokenSource = new();
        Anime anime = await scraper.ScrapeAnimeDetails(url, tokenSource.Token);
        Assert.That(anime.Title, Is.EqualTo("Boku no Hero Academia: Final Season"));
        Assert.That(anime.AnimeType, Is.EqualTo("TV"));
        Assert.That(anime.Status, Is.EqualTo("Zakończone"));
        Assert.That(anime.EmmisionDate, Is.EqualTo("04.10.2025"));
        Assert.That(anime.Genres, Is.EqualTo("Akcja Fantasy"));
        Assert.That(anime.TargetGroups, Is.EqualTo("Shounen"));
        Assert.That(anime.ShindenUrl, Is.EqualTo(url));
    }

    [Test]
    public async Task MakeOgladajAnimeUrl()
    {
        Assert.That(
            Scraper.MakeOgladajAnimeUrl("Fate/strange Fake"),
            Is.EqualTo("https://ogladajanime.pl/anime/fate-strange-fake")
        );
        Assert.That(
            Scraper.MakeOgladajAnimeUrl("[Oshi no Ko] 3rd Season"),
            Is.EqualTo("https://ogladajanime.pl/anime/oshi-no-ko-3rd-season")
        );
        Assert.That(
            Scraper.MakeOgladajAnimeUrl("Cardfight!! Vanguard: Divinez Genma Seisen-hen"),
            Is.EqualTo("https://ogladajanime.pl/anime/cardfight-vanguard-divinez-genma-seisen-hen")
        );
        Assert.That(
            Scraper.MakeOgladajAnimeUrl("Mato Seihei no Slave 2nd Season"),
            Is.EqualTo("https://ogladajanime.pl/anime/mato-seihei-no-slave-2nd-season")
        );
        Assert.That(
            Scraper.MakeOgladajAnimeUrl("Douse Koishite Shimaunda. Season 2"),
            Is.EqualTo("https://ogladajanime.pl/anime/douse-koishite-shimaunda-season-2")
        );
    }
}
