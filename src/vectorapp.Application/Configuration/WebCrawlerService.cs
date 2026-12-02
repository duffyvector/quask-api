using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using HtmlAgilityPack;
using Abp.Dependency;
using Abp.UI;
using Castle.Core.Logging;
using vectorapp.Configuration.Dtos;
using Microsoft.EntityFrameworkCore;
using PuppeteerSharp;

namespace vectorapp.Configuration;

/// <summary>
/// Service for crawling websites and extracting text content
/// </summary>
public interface IWebCrawlerService
{
    /// <summary>
    /// Crawls a website starting from baseUrl with the given configuration
    /// </summary>
    Task<List<CrawledPageInfo>> CrawlWebsiteAsync(
        string baseUrl,
        WebCrawlConfig config);
}

public class WebCrawlerService : IWebCrawlerService, ITransientDependency
{
    private readonly HttpClient _httpClient;
    private IBrowser _browser;
    public ILogger Logger { get; set; } = NullLogger.Instance;

    public WebCrawlerService()
    {
        _httpClient = new HttpClient();
    }

    /// <summary>
    /// Crawls a website and extracts text content from pages
    /// </summary>
    public async Task<List<CrawledPageInfo>> CrawlWebsiteAsync(
        string baseUrl,
        WebCrawlConfig config)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new UserFriendlyException("Base URL is required.");

        if (config == null)
            throw new UserFriendlyException("Web crawl configuration is required.");

        Logger.Info($"[CrawlWebsiteAsync] Starting website crawl for {baseUrl}");

        var crawledPages = new List<CrawledPageInfo>();
        var visitedUrls = new HashSet<string>();
        var urlsToVisit = new Queue<(string url, int depth)>();

        try
        {
            // Initialize headless browser for JavaScript-rendered pages
            Logger.Info("[CrawlWebsiteAsync] Initializing headless browser...");
            await InitializeBrowserAsync();
            Logger.Info("[CrawlWebsiteAsync] Browser initialized successfully");

            // Normalize base URL
            var normalizedBaseUrl = NormalizeUrl(baseUrl);

            // NEW: Try to fetch from sitemap first if enabled
            if (config.UseSitemaps)
            {
                Logger.Info("[CrawlWebsiteAsync] UseSitemaps enabled - attempting to fetch sitemap.xml...");
                var sitemapUrls = await FetchSitemapUrlsAsync(normalizedBaseUrl, config);

                if (sitemapUrls.Count > 0)
                {
                    Logger.Info($"[CrawlWebsiteAsync] Fetched {sitemapUrls.Count} URLs from sitemap");
                    foreach (var url in sitemapUrls)
                    {
                        if (IsUrlAllowed(url, config) && !visitedUrls.Contains(url))
                        {
                            urlsToVisit.Enqueue((url, 0));
                        }
                    }
                }
                else
                {
                    Logger.Info("[CrawlWebsiteAsync] No sitemap found or it was empty, falling back to crawling from base URL");
                    urlsToVisit.Enqueue((normalizedBaseUrl, 0));
                }
            }
            else
            {
                Logger.Info("[CrawlWebsiteAsync] UseSitemaps disabled, crawling from base URL");
                urlsToVisit.Enqueue((normalizedBaseUrl, 0));
            }

            // Set default user agent if not provided
            if (string.IsNullOrWhiteSpace(config.UserAgent))
                config.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36";

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("User-Agent", config.UserAgent);

            Logger.Info($"[CrawlWebsiteAsync] Starting crawl with MaxPages={config.MaxPages}, MaxDepth={config.MaxDepth}");

            while (urlsToVisit.Count > 0 && crawledPages.Count < config.MaxPages)
            {
                var (currentUrl, depth) = urlsToVisit.Dequeue();

                // Skip if already visited
                if (visitedUrls.Contains(currentUrl))
                {
                    Logger.Debug($"[CrawlWebsiteAsync] Already visited {currentUrl}, skipping");
                    continue;
                }

                // Check depth
                if (depth > config.MaxDepth)
                {
                    Logger.Debug($"[CrawlWebsiteAsync] {currentUrl} exceeds max depth {config.MaxDepth}, skipping");
                    continue;
                }

                // Check URL against patterns
                if (!IsUrlAllowed(currentUrl, config))
                {
                    Logger.Debug($"[CrawlWebsiteAsync] {currentUrl} rejected by URL filters, skipping");
                    continue;
                }

                visitedUrls.Add(currentUrl);

                try
                {
                    Logger.Info($"[CrawlWebsiteAsync] Crawling: {currentUrl} (depth: {depth}, page {crawledPages.Count + 1}/{config.MaxPages})");

                    var pageInfo = await CrawlPageAsync(currentUrl, config);

                    if (pageInfo != null)
                    {
                        crawledPages.Add(pageInfo);
                        Logger.Info($"[CrawlWebsiteAsync] Added page {currentUrl} - Status: {pageInfo.StatusCode}, Content: {pageInfo.Content?.Length ?? 0} chars");

                        // Extract links from page and add to queue
                        if (depth < config.MaxDepth && pageInfo.HtmlDocument != null)
                        {
                            var htmlDoc = pageInfo.HtmlDocument as HtmlDocument;
                            if (htmlDoc != null)
                            {
                                var links = ExtractLinksFromHtml(htmlDoc, currentUrl, config);
                                Logger.Debug($"[CrawlWebsiteAsync] Extracted {links.Count} links from {currentUrl}");
                                foreach (var link in links)
                                {
                                    if (!visitedUrls.Contains(link))
                                        urlsToVisit.Enqueue((link, depth + 1));
                                }
                            }
                        }
                    }
                    else
                    {
                        Logger.Warn($"[CrawlWebsiteAsync] pageInfo was null for {currentUrl}");
                    }
                }
                catch (Exception ex)
                {
                    Logger.Warn($"[CrawlWebsiteAsync] Error crawling {currentUrl}: {ex.Message}");
                }
            }

            Logger.Info($"[CrawlWebsiteAsync] Website crawl completed. Pages crawled: {crawledPages.Count}");
            return crawledPages;
        }
        catch (Exception ex)
        {
            Logger.Error($"[CrawlWebsiteAsync] Error during website crawl: {ex.Message}", ex);
            throw new UserFriendlyException($"Website crawl failed: {ex.Message}");
        }
        finally
        {
            // Clean up browser resources
            if (_browser != null)
            {
                try
                {
                    Logger.Info("[CrawlWebsiteAsync] Closing browser...");
                    await _browser.CloseAsync();
                    _browser = null;
                    Logger.Info("[CrawlWebsiteAsync] Browser closed successfully");
                }
                catch (Exception ex)
                {
                    Logger.Warn($"[CrawlWebsiteAsync] Error closing browser: {ex.Message}");
                }
            }
        }
    }

    /// <summary>
    /// Crawls a single page using headless browser to handle JavaScript-rendered content
    /// </summary>
    private async Task<CrawledPageInfo> CrawlPageAsync(string url, WebCrawlConfig config)
    {
        try
        {
            Logger.Info($"[CrawlPageAsync] Fetching with headless browser: {url}");

            // Check if browser is initialized
            if (_browser == null)
            {
                Logger.Error("[CrawlPageAsync] Browser is null - cannot crawl page");
                return new CrawledPageInfo
                {
                    Url = url,
                    ErrorMessage = "Browser not initialized",
                    StatusCode = 0
                };
            }

            // Use headless browser to render JavaScript
            var page = await _browser.NewPageAsync();

            try
            {
                Logger.Info($"[CrawlPageAsync] Navigating to {url}...");

                // Navigate to page with timeout
                await page.GoToAsync(url, new NavigationOptions
                {
                    WaitUntil = new[] { WaitUntilNavigation.Networkidle2 },
                    Timeout = 30000  // 30 second timeout
                });

                Logger.Info($"[CrawlPageAsync] Successfully navigated to {url}");

                // Get the rendered HTML content
                var htmlContent = await page.GetContentAsync();
                Logger.Info($"[CrawlPageAsync] Retrieved HTML content ({htmlContent?.Length ?? 0} chars)");

                var pageInfo = new CrawledPageInfo
                {
                    Url = url,
                    StatusCode = 200
                };

                // Parse HTML
                var doc = new HtmlDocument();
                doc.LoadHtml(htmlContent);

                // Extract title
                var titleNode = doc.DocumentNode.SelectSingleNode("//title");
                pageInfo.Title = titleNode?.InnerText?.Trim() ?? "Untitled";
                Logger.Info($"[CrawlPageAsync] Page title: {pageInfo.Title}");

                // Extract text content from rendered HTML
                var textContent = ExtractTextContent(doc);
                Logger.Info($"[CrawlPageAsync] Raw extracted text length: {textContent?.Length ?? 0}");

                pageInfo.Content = CleanText(textContent);
                Logger.Info($"[CrawlPageAsync] After cleaning: {pageInfo.Content?.Length ?? 0} chars");

                if (string.IsNullOrWhiteSpace(pageInfo.Content))
                {
                    pageInfo.ErrorMessage = "No text content extracted";
                    Logger.Warn($"[CrawlPageAsync] No usable text extracted from {url}");
                }
                else
                {
                    Logger.Info($"[CrawlPageAsync] Successfully extracted content from {url}");
                }

                // Store the original HTML doc for link extraction
                pageInfo.HtmlDocument = doc;

                return pageInfo;
            }
            finally
            {
                // Close page to free resources
                try
                {
                    await page.CloseAsync();
                    Logger.Debug($"[CrawlPageAsync] Page closed successfully");
                }
                catch (Exception ex)
                {
                    Logger.Warn($"[CrawlPageAsync] Error closing page: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"[CrawlPageAsync] Error crawling {url}: {ex.Message}", ex);
            return new CrawledPageInfo
            {
                Url = url,
                ErrorMessage = $"Browser error: {ex.Message}",
                StatusCode = 0
            };
        }
    }

    /// <summary>
    /// Extracts text content from HTML document, removing script/style/header/footer tags
    /// </summary>
    private string ExtractTextContent(HtmlDocument doc)
    {
        // Get the full text BEFORE removing anything, to see what we're working with
        var fullText = doc.DocumentNode.InnerText;
        Logger.Debug($"[ExtractTextContent] Full document InnerText length: {fullText?.Length ?? 0}");

        // Remove script tags
        var scriptNodes = doc.DocumentNode.SelectNodes("//script")?.ToList() ?? new List<HtmlNode>();
        foreach (var scriptNode in scriptNodes)
        {
            scriptNode.Remove();
        }

        // Remove style tags
        var styleNodes = doc.DocumentNode.SelectNodes("//style")?.ToList() ?? new List<HtmlNode>();
        foreach (var styleNode in styleNodes)
        {
            styleNode.Remove();
        }

        // Remove header elements (navigation, logos, etc.)
        var headerNodes = doc.DocumentNode.SelectNodes("//header")?.ToList() ?? new List<HtmlNode>();
        foreach (var headerNode in headerNodes)
        {
            headerNode.Remove();
        }

        // Remove footer elements (copyright, links, etc.)
        var footerNodes = doc.DocumentNode.SelectNodes("//footer")?.ToList() ?? new List<HtmlNode>();
        foreach (var footerNode in footerNodes)
        {
            footerNode.Remove();
        }

        // Remove nav elements (often used for side navigation)
        var navNodes = doc.DocumentNode.SelectNodes("//nav")?.ToList() ?? new List<HtmlNode>();
        foreach (var navNode in navNodes)
        {
            navNode.Remove();
        }

        // Now extract text after all removals
        var text = doc.DocumentNode.InnerText;

        Logger.Debug($"[ExtractTextContent] Removed: {scriptNodes.Count} scripts, {styleNodes.Count} styles, " +
                     $"{headerNodes.Count} headers, {footerNodes.Count} footers, {navNodes.Count} navs. " +
                     $"Final text length: {text?.Length ?? 0} chars");

        return text;
    }

    /// <summary>
    /// Cleans and normalizes extracted text, removing common non-content patterns
    /// </summary>
    private string CleanText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        // Remove common non-content messages
        // Remove "Enable JavaScript" messages (indicates JS-rendered content)
        text = Regex.Replace(text, @"Enable JavaScript\s+to\s+ensure\s+website\s+accessibility", " ", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"Please enable JavaScript", " ", RegexOptions.IgnoreCase);

        // Remove @context, @type patterns (JSON-LD remnants)
        text = Regex.Replace(text, @"@(context|type|ListItem|BreadcrumbList|LocalBusiness|PostalAddress|GeoCoordinates)\b", " ");

        // Remove URLs (they're not useful as text content)
        text = Regex.Replace(text, @"https?://[^\s]+", " ");
        text = Regex.Replace(text, @"www\.[^\s]+", " ");

        // Remove extra whitespace
        text = Regex.Replace(text, @"\s+", " ");
        text = text.Trim();

        return text;
    }

    /// <summary>
    /// Extracts links from an HtmlDocument (before text extraction)
    /// </summary>
    private List<string> ExtractLinksFromHtml(HtmlDocument doc, string currentUrl, WebCrawlConfig config)
    {
        var links = new List<string>();

        try
        {
            var currentUri = new Uri(currentUrl);

            var anchorNodes = doc.DocumentNode.SelectNodes("//a[@href]");
            if (anchorNodes == null || anchorNodes.Count == 0)
            {
                Logger.Debug($"No anchor tags found on page {currentUrl}");
                return links;
            }

            Logger.Debug($"Found {anchorNodes.Count} anchor tags on page {currentUrl}");

            foreach (var anchor in anchorNodes)
            {
                var href = anchor.GetAttributeValue("href", "");
                if (string.IsNullOrWhiteSpace(href))
                    continue;

                // Skip anchors and javascript
                if (href.StartsWith("#") || href.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase))
                    continue;

                try
                {
                    // Handle relative URLs
                    var absoluteUrl = new Uri(currentUri, new Uri(href, UriKind.RelativeOrAbsolute)).AbsoluteUri;
                    var normalizedUrl = NormalizeUrl(absoluteUrl);

                    // Filter by allowed hosts
                    if (!IsHostAllowed(normalizedUrl, config))
                    {
                        Logger.Debug($"URL {normalizedUrl} rejected by host filter");
                        continue;
                    }

                    links.Add(normalizedUrl);
                }
                catch (Exception ex)
                {
                    Logger.Debug($"Error processing URL {href}: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error extracting links from HTML: {ex.Message}");
        }

        Logger.Info($"Extracted {links.Count} valid links from {currentUrl}");
        return links.Distinct().ToList();
    }

    /// <summary>
    /// Extracts links from HTML content (deprecated - use ExtractLinksFromHtml instead)
    /// </summary>
    private List<string> ExtractLinks(string content, string currentUrl, WebCrawlConfig config)
    {
        var links = new List<string>();

        try
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(content);

            var currentUri = new Uri(currentUrl);

            var anchorNodes = doc.DocumentNode.SelectNodes("//a[@href]");
            if (anchorNodes == null || anchorNodes.Count == 0)
            {
                Logger.Debug($"No anchor tags found on page {currentUrl}");
                return links;
            }

            Logger.Debug($"Found {anchorNodes.Count} anchor tags on page {currentUrl}");

            foreach (var anchor in anchorNodes)
            {
                var href = anchor.GetAttributeValue("href", "");
                if (string.IsNullOrWhiteSpace(href))
                    continue;

                // Skip anchors and javascript
                if (href.StartsWith("#") || href.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase))
                    continue;

                try
                {
                    // Handle relative URLs
                    var absoluteUrl = new Uri(currentUri, new Uri(href, UriKind.RelativeOrAbsolute)).AbsoluteUri;
                    var normalizedUrl = NormalizeUrl(absoluteUrl);

                    // Filter by allowed hosts
                    if (!IsHostAllowed(normalizedUrl, config))
                    {
                        Logger.Debug($"URL {normalizedUrl} rejected by host filter");
                        continue;
                    }

                    links.Add(normalizedUrl);
                }
                catch (Exception ex)
                {
                    Logger.Debug($"Error processing URL {href}: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error extracting links: {ex.Message}");
        }

        Logger.Info($"Extracted {links.Count} valid links from {currentUrl}");
        return links.Distinct().ToList();
    }

    /// <summary>
    /// Checks if a URL is allowed based on patterns and hosts
    /// </summary>
    private bool IsUrlAllowed(string url, WebCrawlConfig config)
    {
        // Skip image files (.jpg, .jpeg, .png, .gif, .webp, .svg, etc.)
        var imageExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".svg", ".ico", ".bmp", ".tiff" };
        var lowerUrl = url.ToLowerInvariant();
        foreach (var ext in imageExtensions)
        {
            if (lowerUrl.EndsWith(ext) || lowerUrl.Contains(ext + "?"))
            {
                Logger.Debug($"[IsUrlAllowed] Skipping image file: {url}");
                return false;
            }
        }

        // Skip PDF files
        if (lowerUrl.EndsWith(".pdf") || lowerUrl.Contains(".pdf?"))
        {
            Logger.Debug($"[IsUrlAllowed] Skipping PDF file: {url}");
            return false;
        }

        // Skip video files
        var videoExtensions = new[] { ".mp4", ".avi", ".mov", ".wmv", ".mkv", ".webm" };
        foreach (var ext in videoExtensions)
        {
            if (lowerUrl.EndsWith(ext) || lowerUrl.Contains(ext + "?"))
            {
                Logger.Debug($"[IsUrlAllowed] Skipping video file: {url}");
                return false;
            }
        }

        // Check deny patterns first
        if (config.DenyPatterns != null && config.DenyPatterns.Any())
        {
            foreach (var pattern in config.DenyPatterns)
            {
                try
                {
                    if (Regex.IsMatch(url, pattern))
                        return false;
                }
                catch { /* Invalid regex */ }
            }
        }

        // Check allow patterns
        if (config.AllowPatterns != null && config.AllowPatterns.Any())
        {
            var matched = false;
            foreach (var pattern in config.AllowPatterns)
            {
                try
                {
                    if (Regex.IsMatch(url, pattern))
                    {
                        matched = true;
                        break;
                    }
                }
                catch { /* Invalid regex */ }
            }
            if (!matched)
                return false;
        }

        // Check allowed hosts
        if (!IsHostAllowed(url, config))
            return false;

        return true;
    }

    /// <summary>
    /// Checks if a URL's host is allowed
    /// </summary>
    private bool IsHostAllowed(string url, WebCrawlConfig config)
    {
        try
        {
            var uri = new Uri(url);
            var host = uri.Host;
            var domain = uri.Host.StartsWith("www.") ? uri.Host.Substring(4) : uri.Host;

            // If no specific hosts configured, allow all
            if (config.AllowedHosts == null || config.AllowedHosts.Count == 0)
            {
                Logger.Debug($"No host restrictions, allowing {host}");
                return true;
            }

            // Check if host matches any allowed host
            foreach (var allowedHost in config.AllowedHosts)
            {
                var allowedDomain = allowedHost.StartsWith("www.") ? allowedHost.Substring(4) : allowedHost;

                if (host.Equals(allowedHost, StringComparison.OrdinalIgnoreCase) ||
                    host.Equals(allowedDomain, StringComparison.OrdinalIgnoreCase) ||
                    domain.Equals(allowedDomain, StringComparison.OrdinalIgnoreCase) ||
                    host.EndsWith("." + allowedHost, StringComparison.OrdinalIgnoreCase) ||
                    host.EndsWith("." + allowedDomain, StringComparison.OrdinalIgnoreCase))
                {
                    Logger.Debug($"Host {host} allowed (matches {allowedHost})");
                    return true;
                }
            }

            Logger.Debug($"Host {host} rejected (not in allowed list: {string.Join(", ", config.AllowedHosts)})");
            return false;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error checking if host is allowed: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Normalizes a URL
    /// </summary>
    private string NormalizeUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            // Remove fragment
            return uri.GetLeftPart(UriPartial.Query);
        }
        catch
        {
            return url;
        }
    }

    /// <summary>
    /// Fetches and parses sitemap.xml (or sitemap index) to get all URLs.
    /// Handles both regular sitemaps and sitemap indexes that point to other sitemaps.
    /// </summary>
    private async Task<List<string>> FetchSitemapUrlsAsync(string baseUrl, WebCrawlConfig config)
    {
        var urls = new List<string>();
        var visitedSitemaps = new HashSet<string>();

        try
        {
            var baseUri = new Uri(baseUrl);
            var sitemapUrl = $"{baseUri.GetLeftPart(UriPartial.Authority)}/sitemap.xml";
            Logger.Info($"Fetching sitemap from {sitemapUrl}");

            // Recursively fetch all URLs from sitemap index and child sitemaps
            await ProcessSitemapAsync(sitemapUrl, urls, visitedSitemaps, config);

            Logger.Info($"Successfully fetched {urls.Count} URLs from sitemap(s)");
            return urls;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error fetching sitemap: {ex.Message}");
            return urls;
        }
    }

    /// <summary>
    /// Recursively processes a sitemap, handling both regular sitemaps and sitemap indexes.
    /// </summary>
    private async Task ProcessSitemapAsync(string sitemapUrl, List<string> allUrls, HashSet<string> visitedSitemaps, WebCrawlConfig config)
    {
        // Prevent infinite loops
        if (visitedSitemaps.Contains(sitemapUrl))
        {
            Logger.Debug($"Sitemap already processed: {sitemapUrl}");
            return;
        }

        visitedSitemaps.Add(sitemapUrl);

        try
        {
            Logger.Info($"Processing sitemap: {sitemapUrl}");

            var response = await _httpClient.GetAsync(sitemapUrl);
            if (!response.IsSuccessStatusCode)
            {
                Logger.Warn($"Failed to fetch sitemap {sitemapUrl} (HTTP {response.StatusCode})");
                return;
            }

            var xmlContent = await response.Content.ReadAsStringAsync();
            var doc = new HtmlDocument();
            doc.LoadHtml(xmlContent);

            // Check if this is a sitemap index (contains <sitemapindex>)
            var sitemapIndexNode = doc.DocumentNode.SelectSingleNode("//sitemapindex");

            if (sitemapIndexNode != null)
            {
                Logger.Info("Detected sitemap index. Processing child sitemaps...");

                // This is a sitemap index - extract child sitemap URLs
                var childSitemapNodes = doc.DocumentNode.SelectNodes("//sitemapindex/sitemap/loc");

                if (childSitemapNodes != null && childSitemapNodes.Count > 0)
                {
                    Logger.Info($"Found {childSitemapNodes.Count} child sitemaps in index");

                    foreach (var node in childSitemapNodes)
                    {
                        var childSitemapUrl = node.InnerText?.Trim();
                        if (!string.IsNullOrWhiteSpace(childSitemapUrl) && childSitemapUrl.StartsWith("http"))
                        {
                            var normalizedUrl = NormalizeUrl(childSitemapUrl);

                            // Recursively process each child sitemap
                            await ProcessSitemapAsync(normalizedUrl, allUrls, visitedSitemaps, config);
                        }
                    }
                }
                else
                {
                    Logger.Info("No child sitemaps found in sitemap index");
                }
            }
            else
            {
                // This is a regular sitemap - extract URLs
                Logger.Info("Processing regular sitemap");

                var urlNodes = doc.DocumentNode.SelectNodes("//urlset/url/loc");

                if (urlNodes != null && urlNodes.Count > 0)
                {
                    Logger.Info($"Found {urlNodes.Count} URLs in sitemap");

                    foreach (var node in urlNodes)
                    {
                        var url = node.InnerText?.Trim();
                        if (!string.IsNullOrWhiteSpace(url) && url.StartsWith("http"))
                        {
                            var normalizedUrl = NormalizeUrl(url);

                            // Only add if not already in list (avoid duplicates)
                            if (!allUrls.Contains(normalizedUrl))
                            {
                                allUrls.Add(normalizedUrl);
                            }
                        }
                    }
                }
                else
                {
                    Logger.Info("No URLs found in sitemap");
                }
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error processing sitemap {sitemapUrl}: {ex.Message}");
        }
    }

    /// <summary>
    /// Initializes the headless browser for JavaScript rendering
    /// </summary>
    private async Task InitializeBrowserAsync()
    {
        try
        {
            if (_browser != null)
            {
                Logger.Info("[InitializeBrowserAsync] Browser already initialized, skipping...");
                return;
            }

            Logger.Info("[InitializeBrowserAsync] Starting browser initialization...");

            // Download chromium if not already present
            Logger.Info("[InitializeBrowserAsync] Checking for Chromium...");
            var browserFetcher = new BrowserFetcher();
            await browserFetcher.DownloadAsync();
            Logger.Info("[InitializeBrowserAsync] Chromium download complete");

            // Launch browser
            Logger.Info("[InitializeBrowserAsync] Launching Puppeteer browser...");
            _browser = await Puppeteer.LaunchAsync(new LaunchOptions
            {
                Headless = true,
                Args = new[]
                {
                    "--no-sandbox",
                    "--disable-setuid-sandbox",
                    "--disable-dev-shm-usage"  // Helps with memory in Docker/low-memory systems
                }
            });

            Logger.Info("[InitializeBrowserAsync] Browser launched successfully");
        }
        catch (Exception ex)
        {
            Logger.Error($"[InitializeBrowserAsync] Failed to initialize headless browser: {ex.Message}", ex);
            throw new UserFriendlyException($"Failed to initialize web crawler: {ex.Message}");
        }
    }
}

