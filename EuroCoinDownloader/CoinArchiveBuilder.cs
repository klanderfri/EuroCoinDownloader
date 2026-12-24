using System.IO.Compression;
using System.Net;

namespace EuroCoinDownloader;

/// <summary>
/// Downloads national euro coin images from the European Commission website and packages them into a ZIP archive.
/// </summary>
public class CoinArchiveBuilder
{
    private const string RequestLogFilename = "http-requests.log";
    private const string DownloadedImagesDirectory = "downloaded-images";
    private const string TextAcceptHeader = "text/plain,text/html,application/xml;q=1.0,*/*;q=0.8";
    private const string ImageAcceptHeader = "image/png,image/jpg,image/;q=1.0,/*;q=0.8";
    private const int DefaultHttpRequestDelaySeconds = 10;
    private const int MinimumRequestJitterMs = 100; //One hundred ms.
    private const int MaximumRequestJitterMs = 3000; //Three thousand ms.
    private static readonly int[] SecondsAddedToRetries = [10, 30, 75, 300];

    private readonly HttpClient _http;
    private readonly string _baseUrl;
    private DateTimeOffset? _lastRequestStartedUtc;
    private TimeSpan _nextRequestDelay = GetDefaultRequestDelay();

    /// <summary>
    /// Initializes a new instance of the <see cref="CoinArchiveBuilder"/> class.
    /// </summary>
    /// <param name="http">The <see cref="HttpClient"/> instance used to perform web requests.</param>
    /// <param name="baseUrl">The URL of the European Commission national sides overview page.</param>
    public CoinArchiveBuilder(HttpClient http, string baseUrl)
    {
        _http = http;
        _baseUrl = baseUrl;
    }

    /// <summary>
    /// Downloads and saves the robots.txt files for the relevant European Commission domains, fetches all country subpages,
    /// saves missing coin images in <see cref="DownloadedImagesDirectory"/> using ISO 3166-1 alpha-3 codes and sortable denominations,
    /// and writes the downloaded images to <paramref name="zipFilename"/> after processing all countries.
    /// </summary>
    /// <param name="zipFilename">The output file path for the generated ZIP archive.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous archive creation operation.</returns>
    public async Task BuildArchiveAsync(string zipFilename)
    {
        LogProgramStart();
        var baseUri = new Uri(_baseUrl);
        var robotsTxtDownloader = new RobotsTxtDownloader(GetStringWithLoggingAsync, [baseUri]);
        await robotsTxtDownloader.DownloadAsync();

        Console.WriteLine("Fetching main page...");
        var mainHtml = await GetStringWithLoggingAsync(baseUri);

        var countryLinks = ExtractCountryLinks(mainHtml, baseUri).ToArray();
        //Shuffle the country codes to randomize the download order and spread out the pressure on the European Commission's servers.
        Random.Shared.Shuffle(countryLinks);
        Directory.CreateDirectory(DownloadedImagesDirectory);

        for (var index = 0; index < countryLinks.Length; index++)
        {
            var (iso3, countryUri) = countryLinks[index];
            await ProcessCountryAsync(iso3, countryUri, index + 1, countryLinks.Length);
        }

        var zipPath = Path.GetFullPath(zipFilename);
        var downloadedFiles = Directory.EnumerateFiles(DownloadedImagesDirectory, "*", SearchOption.AllDirectories)
            .Where(file => !Path.GetFullPath(file).Equals(zipPath, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        var zipDirectory = Path.GetDirectoryName(zipPath);
        if (zipDirectory is not null)
        {
            Directory.CreateDirectory(zipDirectory);
        }

        if (File.Exists(zipPath))
        {
            File.Delete(zipPath);
        }

        using var zipStream = new FileStream(zipPath, FileMode.Create);
        using var archive = new ZipArchive(zipStream, ZipArchiveMode.Create);
        foreach (var file in downloadedFiles)
        {
            var entryPath = Path.GetRelativePath(DownloadedImagesDirectory, file).Replace('\\', '/');
            var entry = archive.CreateEntry(entryPath, CompressionLevel.Optimal);
            await using var entryStream = entry.Open();
            await using var imageStream = File.OpenRead(file);
            await imageStream.CopyToAsync(entryStream);
        }
    }

    /// <summary>
    /// Extracts a sorted dictionary mapping ISO 3166-1 alpha-3 country codes to their corresponding subpage URIs.
    /// </summary>
    /// <param name="mainHtml">The HTML content of the main euro coins overview page.</param>
    /// <param name="baseUri">The base <see cref="Uri"/> used to resolve relative country links.</param>
    /// <returns>A <see cref="SortedDictionary{TKey, TValue}"/> sorted alphabetically by ISO 3166-1 alpha-3 code.</returns>
    private static SortedDictionary<string, Uri> ExtractCountryLinks(string mainHtml, Uri baseUri)
    {
        var countryLinks = new SortedDictionary<string, Uri>();

        foreach (var (openTag, innerHtml) in HtmlParser.ExtractAnchorElements(mainHtml))
        {
            var cleanName = WebUtility.HtmlDecode(HtmlParser.StripHtmlTags(innerHtml)).Trim();

            if (CountryCodes.Iso3Map.TryGetValue(cleanName, out var iso3))
            {
                var href = HtmlParser.ExtractAttribute(openTag, "href");
                if (!string.IsNullOrWhiteSpace(href))
                {
                    countryLinks[iso3] = new Uri(baseUri, href);
                }
            }
        }

        return countryLinks;
    }

    /// <summary>
    /// Downloads missing valid euro coin images from a single country's subpage to the image folder.
    /// </summary>
    /// <param name="iso3">The lowercase ISO 3166-1 alpha-3 code for the country.</param>
    /// <param name="countryUri">The URI of the country's euro coin subpage.</param>
    /// <param name="countryNumber">The one-based position of this country in the download order.</param>
    /// <param name="totalCountries">The total number of countries to process.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous processing of the country's images.</returns>
    private async Task ProcessCountryAsync(string iso3, Uri countryUri, int countryNumber, int totalCountries)
    {
        countryUri = RemoveItokQueryParameter(countryUri);
        Console.WriteLine($"Processing {iso3.ToUpperInvariant()} ({countryUri}) country {countryNumber}/{totalCountries}...");
        var countryHtml = await GetStringWithLoggingAsync(countryUri);
        var seenFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var tag in HtmlParser.ExtractSelfClosingTags(countryHtml, "img"))
        {
            var src = HtmlParser.ExtractAttribute(tag, "src");
            if (string.IsNullOrWhiteSpace(src))
                continue;

            if (src.Contains("logo", StringComparison.OrdinalIgnoreCase) ||
                src.Contains("icon", StringComparison.OrdinalIgnoreCase))
                continue;

            var alt = HtmlParser.ExtractAttribute(tag, "alt");
            var title = HtmlParser.ExtractAttribute(tag, "title");
            var imgUri = new Uri(countryUri, src);
            var fileNameFromUrl = Path.GetFileName(imgUri.AbsolutePath);

            var context = $"{alt} {title} {fileNameFromUrl}";
            var denom = DenominationParser.Parse(context);

            if (denom is null)
                continue;

            var ext = Path.GetExtension(imgUri.AbsolutePath).ToLowerInvariant();
            if (string.IsNullOrEmpty(ext))
                ext = ".png";

            var basePath = $"{iso3}/{iso3}-{denom}";
            var relativePath = $"{basePath}{ext}";
            int seriesIdx = 2;

            while (!seenFiles.Add(relativePath))
            {
                relativePath = $"{basePath}-series{seriesIdx}{ext}";
                seriesIdx++;
            }

            var imagePath = Path.Combine(DownloadedImagesDirectory, relativePath);
            if (File.Exists(imagePath))
            {
                Console.WriteLine($"  Already downloaded {relativePath}.");
                continue;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(imagePath)!);
                await DownloadImageToFileWithLoggingAsync(imgUri, imagePath);
                Console.WriteLine($"  Saved {relativePath} (at {DateTime.Now:HH:mm:ss}).");
            }
            catch (HttpRequestException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  Failed to download {imgUri}: {ex.Message}");
            }
        }
    }

    private async Task<string> GetStringWithLoggingAsync(Uri uri)
    {
        using var response = await SendWithRetryAsync(uri, TextAcceptHeader);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    private async Task DownloadImageToFileWithLoggingAsync(Uri uri, string imagePath)
    {
        using var response = await SendWithRetryAsync(uri, ImageAcceptHeader);
        response.EnsureSuccessStatusCode();

        var temporaryPath = $"{imagePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using var imageStream = await response.Content.ReadAsStreamAsync();
            await using (var fileStream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await imageStream.CopyToAsync(fileStream);
            }

            File.Move(temporaryPath, imagePath);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private async Task<HttpResponseMessage> SendWithRetryAsync(Uri uri, string acceptHeader)
    {
        uri = RemoveItokQueryParameter(uri);
        var attempt = 0;

        while (true)
        {
            if (_lastRequestStartedUtc is DateTimeOffset lastRequestStartedUtc)
            {
                var elapsed = DateTimeOffset.UtcNow - lastRequestStartedUtc;
                var remaining = _nextRequestDelay - elapsed;

                if (remaining > TimeSpan.Zero)
                    await Task.Delay(remaining);
            }

            LogHttpRequest(uri);
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.TryAddWithoutValidation("Accept", acceptHeader);
            _lastRequestStartedUtc = DateTimeOffset.UtcNow;
            var response = await _http.SendAsync(request);
            attempt++;

            //Handle the response based on its status code.

            //Successfull response, reset the delay and return the response.
            if (response.StatusCode is HttpStatusCode.OK)
            {
                _nextRequestDelay = GetDefaultRequestDelay();
                return response;
            }

            //Response indicates that the server is busy or rate limiting, retry after a delay if we haven't exceeded the maximum number of retries.
            if (response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
            {
                if (attempt > SecondsAddedToRetries.Length)
                {
                    response.Dispose();
                    _nextRequestDelay = GetDefaultRequestDelay();
                    throw new HttpRequestException(
                        $"Request for {uri} failed with HTTP {(int)response.StatusCode} ({response.ReasonPhrase}) after {attempt} attempts. Stopping.",
                        null,
                        response.StatusCode);
                }

                var delay = TimeSpan.FromSeconds(SecondsAddedToRetries[attempt - 1]) + GetRequestJitter() + GetDefaultRequestDelay();
                response.Dispose();

                var retryAt = DateTime.Now.Add(delay);
                Console.WriteLine($"  Received HTTP {(int)response.StatusCode}. Retrying {uri} after {delay:mm\\:ss\\.fff} (at {retryAt:HH:mm:ss}).");
                _nextRequestDelay = delay;
                await Task.Delay(delay);
                continue;
            }

            //Response specifically indicates that access is denied, stop retrying and throw an exception.
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                response.Dispose();
                _nextRequestDelay = GetDefaultRequestDelay();
                throw new HttpRequestException(
                    $"Request for {uri} failed with HTTP {(int)response.StatusCode} ({response.ReasonPhrase}). Access was denied; stopping.",
                    null,
                    response.StatusCode);
            }

            //Response indicates some other error, stop retrying and throw an exception.
            response.Dispose();
            _nextRequestDelay = GetDefaultRequestDelay();
            throw new HttpRequestException(
                $"Request for {uri} failed with HTTP {(int)response.StatusCode} ({response.ReasonPhrase}). Stopping.",
                null,
                response.StatusCode);
        }
    }

    private static Uri RemoveItokQueryParameter(Uri uri)
    {
        var query = uri.Query;
        if (string.IsNullOrEmpty(query) || query == "?")
            return uri;

        var parameters = query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
        var filteredParameters = parameters.Where(parameter =>
        {
            var separatorIndex = parameter.IndexOf('=');
            var name = separatorIndex >= 0 ? parameter[..separatorIndex] : parameter;
            return !Uri.UnescapeDataString(name).Equals("itok", StringComparison.OrdinalIgnoreCase);
        }).ToArray();

        if (filteredParameters.Length == parameters.Length)
            return uri;

        var builder = new UriBuilder(uri)
        {
            Query = string.Join("&", filteredParameters)
        };

        return builder.Uri;
    }

    private static TimeSpan GetDefaultRequestDelay()
    {
        return TimeSpan.FromSeconds(DefaultHttpRequestDelaySeconds) + GetRequestJitter();
    }

    private static TimeSpan GetRequestJitter()
    {
        return TimeSpan.FromMilliseconds(Random.Shared.Next(MinimumRequestJitterMs, MaximumRequestJitterMs + 1));
    }

    private static void LogProgramStart()
    {
        var timestamp = DateTimeOffset.UtcNow.ToString("O");
        File.AppendAllText(RequestLogFilename, $"{Environment.NewLine}{Environment.NewLine}{timestamp} Program started{Environment.NewLine}");
    }

    private static void LogHttpRequest(Uri uri)
    {
        var timestamp = DateTimeOffset.UtcNow.ToString("O");
        File.AppendAllText(RequestLogFilename, $"{timestamp} {uri.AbsoluteUri}{Environment.NewLine}");
    }
}
