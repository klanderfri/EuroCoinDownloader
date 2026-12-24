namespace EuroCoinDownloader;

/// <summary>
/// Downloads and saves robots.txt files for the European Commission domains used by the application.
/// </summary>
public sealed class RobotsTxtDownloader
{
    private const string OutputDirectory = "robots.txt-files";

    private readonly Func<Uri, Task<string>> _getContentAsync;
    private readonly IReadOnlyList<string> _hosts;

    /// <summary>
    /// Initializes a new instance of the <see cref="RobotsTxtDownloader"/> class.
    /// </summary>
    /// <param name="getContentAsync">The function used to fetch a URI's text content.</param>
    /// <param name="hosts">The hosts whose robots.txt files and parent-domain files should be downloaded.</param>
    public RobotsTxtDownloader(Func<Uri, Task<string>> getContentAsync, IEnumerable<string> hosts)
    {
        ArgumentNullException.ThrowIfNull(getContentAsync);
        ArgumentNullException.ThrowIfNull(hosts);

        _getContentAsync = getContentAsync;
        _hosts = hosts
            .Where(host => !string.IsNullOrWhiteSpace(host))
            .Select(host => host.Trim().TrimEnd('.'))
            .Where(host => !string.IsNullOrWhiteSpace(host))
            .SelectMany(GetHostAndParentDomains)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (_hosts.Count == 0)
            throw new ArgumentException("At least one host must be provided.", nameof(hosts));
    }

    private static IEnumerable<string> GetHostAndParentDomains(string host)
    {
        if (System.Net.IPAddress.TryParse(host, out _))
        {
            yield return host;
            yield break;
        }

        var labels = host.Split('.');
        var minimumLabelCount = Math.Min(labels.Length, 2);

        for (var startIndex = 0; labels.Length - startIndex >= minimumLabelCount; startIndex++)
        {
            yield return string.Join('.', labels, startIndex, labels.Length - startIndex);
        }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RobotsTxtDownloader"/> class using hosts and parent domains from source URIs.
    /// </summary>
    /// <param name="getContentAsync">The function used to fetch a URI's text content.</param>
    /// <param name="sourceUris">The URIs whose hosts and parent domains should be queried for robots.txt.</param>
    public RobotsTxtDownloader(Func<Uri, Task<string>> getContentAsync, IEnumerable<Uri> sourceUris)
        : this(getContentAsync, GetHosts(sourceUris))
    {
    }

    private static IEnumerable<string> GetHosts(IEnumerable<Uri> sourceUris)
    {
        ArgumentNullException.ThrowIfNull(sourceUris);

        return sourceUris
            .Where(uri => uri is not null)
            .Select(uri => uri.Host)
            .Where(host => !string.IsNullOrWhiteSpace(host));
    }

    /// <summary>
    /// Downloads each configured robots.txt file and saves it using the host name as the filename.
    /// </summary>
    /// <returns>A task representing the asynchronous download operation.</returns>
    public async Task DownloadAsync()
    {
        Directory.CreateDirectory(OutputDirectory);

        foreach (var host in _hosts)
        {
            var robotsUri = new Uri($"https://{host}/robots.txt");
            Console.WriteLine($"Fetching robots.txt from {host} ...");
            var robotsText = await _getContentAsync(robotsUri);
            var filename = Path.Combine(OutputDirectory, $"{host}.txt");
            await File.WriteAllTextAsync(filename, robotsText);
        }
    }
}
