using CloneSpotify.Data;
using CloneSpotify.Models;
using CloneSpotify.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CloneSpotify.ViewModels
{
    public class PremiumPlanDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Badge { get; set; } = string.Empty;
        public string PriceLabel { get; set; } = string.Empty;
        public string SubPriceLabel { get; set; } = string.Empty;
        public string AccentColor { get; set; } = "#FFD2D7";
        public List<string> Features { get; set; } = new List<string>();
    }

    public class PremiumPortalViewModel
    {
        public bool IsAuthenticated { get; set; }
        public string CurrentPlan { get; set; } = "Spotify Free";
        public List<PremiumPlanDto> Plans { get; set; } = new List<PremiumPlanDto>();
    }

    public class SupportFaqItemDto
    {
        public int Id { get; set; }
        public string Category { get; set; } = string.Empty;
        public string Question { get; set; } = string.Empty;
        public string Answer { get; set; } = string.Empty;
        public bool IsFeatured { get; set; }
    }

    public class SupportPortalViewModel
    {
        public string SearchQuery { get; set; } = string.Empty;
        public string SelectedCategory { get; set; } = "All";
        public List<string> Categories { get; set; } = new List<string>();
        public List<SupportFaqItemDto> Faqs { get; set; } = new List<SupportFaqItemDto>();
    }

    public class ForArtistsPortalViewModel
    {
        public int TotalArtistsCount { get; set; }
        public int TotalTracksCount { get; set; }
        public List<SearchArtistCardDto> FeaturedArtists { get; set; } = new List<SearchArtistCardDto>();
    }
}

namespace CloneSpotify.Controllers
{
    public class PortalController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public PortalController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet("/Portal/Premium")]
        [HttpGet("/Premium")]
        public async Task<IActionResult> Premium()
        {
            var isAuthenticated = User.Identity?.IsAuthenticated == true;
            var currentPlan = "Spotify Free";

            if (isAuthenticated)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null && !string.IsNullOrWhiteSpace(user.PlanName))
                {
                    currentPlan = user.PlanName;
                }
            }

            var vm = new PremiumPortalViewModel
            {
                IsAuthenticated = isAuthenticated,
                CurrentPlan = currentPlan,
                Plans = new List<PremiumPlanDto>
                {
                    new PremiumPlanDto
                    {
                        Id = "individual",
                        Name = "Premium Individual",
                        Badge = "Free for 1 month",
                        PriceLabel = "$0 for 1 month",
                        SubPriceLabel = "$11.99 / month after",
                        AccentColor = "#FFD2D7",
                        Features = new List<string>
                        {
                            "1 Premium account",
                            "Cancel anytime",
                            "Ad-free music listening",
                            "Download to listen offline",
                            "Very high audio quality (320 kbps)"
                        }
                    },
                    new PremiumPlanDto
                    {
                        Id = "duo",
                        Name = "Premium Duo",
                        Badge = "For couples",
                        PriceLabel = "$16.99 / month",
                        SubPriceLabel = "2 accounts under one roof",
                        AccentColor = "#FFC862",
                        Features = new List<string>
                        {
                            "2 Premium accounts",
                            "Cancel anytime",
                            "Ad-free music listening",
                            "Download to listen offline",
                            "Duo Mix shared playlist"
                        }
                    },
                    new PremiumPlanDto
                    {
                        Id = "family",
                        Name = "Premium Family",
                        Badge = "Best value",
                        PriceLabel = "$19.99 / month",
                        SubPriceLabel = "Up to 6 accounts",
                        AccentColor = "#A5BBD1",
                        Features = new List<string>
                        {
                            "Up to 6 Premium accounts",
                            "Control content marked as explicit",
                            "Cancel anytime",
                            "Ad-free music listening",
                            "Download to listen offline"
                        }
                    },
                    new PremiumPlanDto
                    {
                        Id = "student",
                        Name = "Premium Student",
                        Badge = "Free for 1 month",
                        PriceLabel = "$0 for 1 month",
                        SubPriceLabel = "$5.99 / month after",
                        AccentColor = "#C4B1D4",
                        Features = new List<string>
                        {
                            "1 verified Premium account",
                            "Discount for eligible students",
                            "Cancel anytime",
                            "Ad-free music listening",
                            "Download to listen offline"
                        }
                    }
                }
            };

            return View("Premium", vm);
        }

        [HttpPost("/Portal/UpgradePlan")]
        public async Task<IActionResult> UpgradePlan(string? planName)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var allowedPlans = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Spotify Free",
                "Premium Individual",
                "Premium Duo",
                "Premium Family",
                "Premium Student"
            };

            var selected = string.IsNullOrWhiteSpace(planName) ? "Premium Individual" : planName.Trim();
            if (!allowedPlans.Contains(selected))
            {
                selected = "Premium Individual";
            }

            user.PlanName = selected;
            await _userManager.UpdateAsync(user);

            TempData["PremiumStatus"] = $"Your subscription is now set to {selected}.";
            return RedirectToAction(nameof(Premium));
        }

        [HttpGet("/Portal/Support")]
        [HttpGet("/Support")]
        public IActionResult Support(string? q = "", string? category = "All")
        {
            var query = (q ?? string.Empty).Trim();
            var selectedCategory = string.IsNullOrWhiteSpace(category) ? "All" : category.Trim();

            var allFaqs = new List<SupportFaqItemDto>
            {
                new SupportFaqItemDto
                {
                    Id = 1,
                    Category = "Manage your account",
                    Question = "Can't reset password or log in to your account?",
                    Answer = "Open Account Settings and check your registered email address. You can update your password or display name anytime from the Account Manage page.",
                    IsFeatured = true
                },
                new SupportFaqItemDto
                {
                    Id = 2,
                    Category = "Premium plans",
                    Question = "How do I upgrade, switch, or cancel my Premium plan?",
                    Answer = "Visit the Premium Plans page, choose Individual, Duo, Family, or Student, and confirm your selection. You can switch back to Spotify Free anytime with no penalty.",
                    IsFeatured = true
                },
                new SupportFaqItemDto
                {
                    Id = 3,
                    Category = "Payments & billing",
                    Question = "Where can I view my current subscription and billing status?",
                    Answer = "Click your profile avatar in the top-right corner of the Web Player and choose Account to inspect your active plan, country, and billing cycle.",
                    IsFeatured = true
                },
                new SupportFaqItemDto
                {
                    Id = 4,
                    Category = "In-app features",
                    Question = "How do I create playlists and save tracks to Liked Songs?",
                    Answer = "Click the + Create button in Your Library on the left sidebar to create a new playlist, or click the heart/plus icon next to any song to save it to Liked Songs.",
                    IsFeatured = true
                },
                new SupportFaqItemDto
                {
                    Id = 5,
                    Category = "Devices & troubleshooting",
                    Question = "How do I install the Spotify desktop or mobile app?",
                    Answer = "Click Install App in the top navigation bar or open the Download page to get the recommended installer package for Windows, macOS, Linux, iOS, or Android.",
                    IsFeatured = false
                },
                new SupportFaqItemDto
                {
                    Id = 6,
                    Category = "In-app features",
                    Question = "How does the Queue and continuous playback work?",
                    Answer = "Use the three-dots menu on any song to click Add to queue. Playback continues seamlessly while you browse artists, albums, and search results.",
                    IsFeatured = false
                }
            };

            var categories = new List<string>
            {
                "All",
                "Payments & billing",
                "Manage your account",
                "Premium plans",
                "In-app features",
                "Devices & troubleshooting"
            };

            IEnumerable<SupportFaqItemDto> filtered = allFaqs;
            if (!string.Equals(selectedCategory, "All", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(f => string.Equals(f.Category, selectedCategory, StringComparison.OrdinalIgnoreCase));
            }
            if (!string.IsNullOrEmpty(query))
            {
                filtered = filtered.Where(f =>
                    f.Question.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    f.Answer.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    f.Category.Contains(query, StringComparison.OrdinalIgnoreCase));
            }

            var vm = new SupportPortalViewModel
            {
                SearchQuery = query,
                SelectedCategory = selectedCategory,
                Categories = categories,
                Faqs = filtered.ToList()
            };

            return View("Support", vm);
        }

        [HttpGet("/Portal/ForArtists")]
        [HttpGet("/ForArtists")]
        public async Task<IActionResult> ForArtists()
        {
            var totalArtists = await _context.Artists.CountAsync();
            var totalTracks = await _context.Tracks.CountAsync();

            var featuredArtists = await _context.Artists
                .OrderByDescending(a => a.MonthlyListeners)
                .Take(6)
                .Select(a => new SearchArtistCardDto
                {
                    Id = a.Id,
                    Name = a.Name,
                    AvatarUrl = a.AvatarUrl,
                    Genre = a.Genre,
                    MonthlyListeners = a.MonthlyListeners,
                    IsVerified = a.IsVerified
                })
                .ToListAsync();

            var vm = new ForArtistsPortalViewModel
            {
                TotalArtistsCount = totalArtists,
                TotalTracksCount = totalTracks,
                FeaturedArtists = featuredArtists
            };

            return View("ForArtists", vm);
        }
    }
}