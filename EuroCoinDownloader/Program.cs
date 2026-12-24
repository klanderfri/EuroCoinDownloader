namespace EuroCoinDownloader;

/// <summary>
/// Application entry point for downloading national euro coin images into a structured ZIP archive.
/// </summary>
internal static class Program
{
    private const string BaseUrl = "https://economy-finance.ec.europa.eu/euro/euro-coins-and-notes/euro-coins/national-sides-euro-coins_en";
    
    /// <summary>
    /// Configures the HTTP client and initiates the euro coin archive generation process.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous execution of the program.</returns>
    private static async Task<int> Main()
    {
        var ZipFilename = $"europe-euro-{DateTime.Now:yyyy-MM-dd}.zip";

        using var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("EuroCoinDownloader/0.2 (+https://github.com/klanderfri/EuroCoinDownloader; contact: software@bjornlarsson.dev)");

        try
        {
            var builder = new CoinArchiveBuilder(http, BaseUrl);
            await builder.BuildArchiveAsync(ZipFilename);

            Console.WriteLine($"\nDone! Created {ZipFilename}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"ERROR: {ex.Message}");
            return 1;
        }
    }
}
