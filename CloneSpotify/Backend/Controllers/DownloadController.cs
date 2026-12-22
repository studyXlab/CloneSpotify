using System.Text;
using CloneSpotify.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CloneSpotify.ViewModels
{
    public class DownloadPlatformDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Badge { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Requirements { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string FileSize { get; set; } = string.Empty;
    }

    public class DownloadPageViewModel
    {
        public string DetectedOs { get; set; } = "Windows";
        public string AppVersion { get; set; } = "1.2.52.442";
        public List<DownloadPlatformDto> Platforms { get; set; } = new List<DownloadPlatformDto>();
    }
}

namespace CloneSpotify.Controllers
{
    public class DownloadController : Controller
    {
        [HttpGet("/Download")]
        [HttpGet("/Download/Index")]
        public IActionResult Index()
        {
            var userAgent = Request.Headers.UserAgent.ToString();
            var detectedOs = "Windows";

            if (userAgent.Contains("Mac OS", StringComparison.OrdinalIgnoreCase) ||
                userAgent.Contains("Macintosh", StringComparison.OrdinalIgnoreCase))
            {
                detectedOs = "macOS";
            }
            else if (userAgent.Contains("Linux", StringComparison.OrdinalIgnoreCase) &&
                     !userAgent.Contains("Android", StringComparison.OrdinalIgnoreCase))
            {
                detectedOs = "Linux";
            }
            else if (userAgent.Contains("iPhone", StringComparison.OrdinalIgnoreCase) ||
                     userAgent.Contains("iPad", StringComparison.OrdinalIgnoreCase))
            {
                detectedOs = "iOS";
            }
            else if (userAgent.Contains("Android", StringComparison.OrdinalIgnoreCase))
            {
                detectedOs = "Android";
            }

            var vm = new DownloadPageViewModel
            {
                DetectedOs = detectedOs,
                AppVersion = "1.2.52.442",
                Platforms = new List<DownloadPlatformDto>
                {
                    new DownloadPlatformDto
                    {
                        Id = "windows",
                        Name = "Windows",
                        Badge = "Desktop App",
                        Description = "Full desktop experience with hardware media keys, local files, and high-bitrate streaming.",
                        Requirements = "Windows 10 or Windows 11 (64-bit)",
                        FileName = "SpotifySetup-Win64-1.2.52.txt",
                        FileSize = "112 MB"
                    },
                    new DownloadPlatformDto
                    {
                        Id = "macos",
                        Name = "macOS",
                        Badge = "Universal (Apple Silicon & Intel)",
                        Description = "Native macOS app with Touch Bar controls, AirPlay support, and background playback.",
                        Requirements = "macOS 11 Big Sur or later",
                        FileName = "SpotifyInstaller-macOS-1.2.52.txt",
                        FileSize = "138 MB"
                    },
                    new DownloadPlatformDto
                    {
                        Id = "linux",
                        Name = "Linux",
                        Badge = "Debian / Snap / Flatpak",
                        Description = "Official Linux desktop client with MPRIS media controls and system tray integration.",
                        Requirements = "Ubuntu 20.04+, Debian 11+, or Fedora 38+",
                        FileName = "spotify-client-linux-1.2.52.txt",
                        FileSize = "98 MB"
                    },
                    new DownloadPlatformDto
                    {
                        Id = "mobile",
                        Name = "iOS & Android",
                        Badge = "Mobile & Tablet",
                        Description = "Take your playlists, podcasts, and offline downloads anywhere with Spotify Connect.",
                        Requirements = "iOS 15.0+ or Android 8.0+",
                        FileName = "Spotify-Mobile-Package-Info.txt",
                        FileSize = "74 MB"
                    }
                }
            };

            return View("Index", vm);
        }

        [HttpGet("/Download/Installer")]
        public IActionResult Installer(string? platform = "windows")
        {
            var normalized = string.IsNullOrWhiteSpace(platform) ? "windows" : platform.Trim().ToLowerInvariant();
            var fileName = normalized switch
            {
                "macos" => "SpotifyInstaller-macOS-1.2.52.txt",
                "linux" => "spotify-client-linux-1.2.52.txt",
                "mobile" => "Spotify-Mobile-Package-Info.txt",
                _ => "SpotifySetup-Win64-1.2.52.txt"
            };

            var content = new StringBuilder();
            content.AppendLine("Spotify Desktop & Mobile Client Package");
            content.AppendLine($"Target Platform: {normalized.ToUpperInvariant()}");
            content.AppendLine("Version: 1.2.52.442");
            content.AppendLine("Audio Engine: 320 kbps Ogg Vorbis / AAC");
            content.AppendLine("Status: Ready for installation");

            var bytes = Encoding.UTF8.GetBytes(content.ToString());
            return File(bytes, "text/plain", fileName);
        }
    }
}