# Euro Coin Image Downloader

A zero-dependency .NET 8 console solution that downloads and saves `robots.txt` files for the `europa.eu` subdomains before scraping the European Commission's national sides of euro coins pages in a randomized country order, renames each coin image using ISO 3166-1 alpha-3 country codes and sortable denominations (`cent01`–`euro02`), and packages them into a date-stamped ZIP archive (`europe-euro-yyyy-MM-dd.zip`).

## Solution Structure

- `EuroCoinDownloader.sln` — Visual Studio / .NET solution file
- `EuroCoinDownloader/EuroCoinDownloader.csproj` — .NET 8 project file (with XML documentation generation enabled)
- `EuroCoinDownloader/Program.cs` — Application entry point
- `EuroCoinDownloader/CoinArchiveBuilder.cs` — Orchestrates page scraping, image downloading, ZIP archive creation, and timestamped HTTP request logging to `http-requests.log`
- `EuroCoinDownloader/RobotsTxtDownloader.cs` — Downloads domain robots.txt files into `robots.txt-files`
- `EuroCoinDownloader/CountryCodes.cs` — Maps participating country names to lowercase ISO 3166-1 alpha-3 codes
- `EuroCoinDownloader/HtmlParser.cs` — Regex-free HTML tag, inner text, and attribute extraction helpers
- `EuroCoinDownloader/DenominationParser.cs` — Tokenizes coin metadata into `centXX` / `euroXX` format

## How to Run

```bash
dotnet run --project EuroCoinDownloader
```
