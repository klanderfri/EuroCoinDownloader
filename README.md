# Euro Coin Image Downloader

![.NET version](https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2Fklanderfri%2FEuroCoinDownloader%2Fmaster%2FEuroCoinDownloader%2FEuroCoinDownloader.csproj&query=%2F%2FTargetFramework&label=.NET&color=512BD4)
![License](https://img.shields.io/github/license/klanderfri/EuroCoinDownloader)
![Latest Release](https://img.shields.io/github/v/release/klanderfri/EuroCoinDownloader)
![Last Commit](https://img.shields.io/github/last-commit/klanderfri/EuroCoinDownloader)

![Type: AI Generated](https://img.shields.io/badge/Code--Type-AI%20Generated-blueviolet)
![Base: Google Gemini](https://img.shields.io/badge/Code--Base-Google%20Gemini-4285F4)
![Edits: GitHub Copilot](https://img.shields.io/badge/Code--Edits-GitHub%20Copilot-2F363D)
![IDE: Visual Studio 2026](https://img.shields.io/badge/IDE-Visual%20Studio%202026-5C2D91)

A zero-dependency .NET console solution that downloads and saves `robots.txt` files for the `europa.eu` subdomains before scraping the European Commission's national sides of euro coins pages in a randomized country order. Coin images are saved in the `downloaded-images` folder using ISO 3166-1 alpha-3 country codes and sortable denominations (`cent01`–`euro02`); existing images are reused without another request, and the downloaded files are packaged into a date-stamped ZIP archive (`europe-euro-yyyy-MM-dd.zip`) after country processing completes.

## Solution Structure 📂

- `EuroCoinDownloader.sln` — Visual Studio / .NET solution file
- `EuroCoinDownloader/EuroCoinDownloader.csproj` — .NET 8 project file (with XML documentation generation enabled)
- `EuroCoinDownloader/Program.cs` — Application entry point
- `EuroCoinDownloader/CoinArchiveBuilder.cs` — Orchestrates page scraping, resumable image downloading to `downloaded-images`, ZIP archive creation, and timestamped HTTP request logging to `http-requests.log`
- `EuroCoinDownloader/RobotsTxtDownloader.cs` — Downloads domain robots.txt files into `robots.txt-files`
- `EuroCoinDownloader/CountryCodes.cs` — Maps participating country names to lowercase ISO 3166-1 alpha-3 codes
- `EuroCoinDownloader/HtmlParser.cs` — Regex-free HTML tag, inner text, and attribute extraction helpers
- `EuroCoinDownloader/DenominationParser.cs` — Tokenizes coin metadata into `centXX` / `euroXX` format

## How to Run 🚀

```bash
dotnet run --project EuroCoinDownloader
```

## Crawler Policy & Rate Limiting 🚦

`EuroCoinDownloader` is designed for low-volume, non-commercial educational use and follows standard web-crawling etiquette:

- **Transparent Identification:** All requests send an RFC-compliant `User-Agent` header linking back to this repository along with a direct contact email. When available, it also includes the machine's two-letter ISO 3166-1 alpha-2 origin country code (for example, `origin: SE` for Sweden).
- **`robots.txt` Compliance:** Before scraping any pages or assets, the application fetches and saves the target subdomain's `robots.txt` file for future troubleshooting. `Crawl-delay` directives are manually read and respected.
- **Sequential Pacing & Jitter:** Requests execute strictly sequentially with a concurrency of 1 with a minimum **10-second delay** plus randomized jitter between consecutive calls to prevent burst traffic.
- **Backoff & Retry Limits:** If the server responds with `429 Too Many Requests` or `503 Service Unavailable`, the client honors the `Retry-After` header (or applies an increasing backoff) and halts after a small, bounded number of retries.
- **Request Auditing:** Every outgoing HTTP request and response status is logged with timestamps to `http-requests.log` for transparency and debugging.
- **File caching:** Downloaded images are stored locally, and checked for before sending a HTTP request, to prevent unnecessary traffic from re-download of already successful downloads.
- **Randomized request queue:** The order of country processing is randomized to spread the load across the server resources and prevent excessive requests for files belonging to countries in the beginning of the alphabet.

## AI Development Disclosure 🤖

This repository is primarily AI-generated and was built using a human-supervised AI workflow:

* **Data & Information Research:** Searched with and compiled by **Google Gemini**.
* **Initial Architecture & Base Code:** Generated with **Google Gemini**.
* **Code Iteration & Refinement:** Edited and expanded using **GitHub Copilot** (Free Tier) inside **Visual Studio 2026**.
* **Human Contribution:** Project direction, supervision, testing, and minor numerical/parameter adjustments.
