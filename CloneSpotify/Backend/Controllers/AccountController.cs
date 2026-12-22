using CloneSpotify.Models;
using CloneSpotify.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CloneSpotify.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var input = model.EmailOrUsername.Trim();
            var user = await _userManager.FindByEmailAsync(input)
                       ?? await _userManager.FindByNameAsync(input);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Incorrect username or password.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: false);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                {
                    return LocalRedirect(model.ReturnUrl);
                }
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(string.Empty, "Incorrect username or password.");
            return View(model);
        }

        [HttpGet]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> QuickDemoLogin()
        {
            var demoUser = await _userManager.FindByNameAsync("admin")
                           ?? await _userManager.FindByEmailAsync("admin@spotify.com")
                           ?? await _userManager.Users.FirstOrDefaultAsync();

            if (demoUser == null)
            {
                demoUser = new ApplicationUser
                {
                    UserName = "admin",
                    Email = "admin@spotify.com",
                    DisplayName = "admin",
                    PlanName = "Spotify Free",
                    Country = "Ukraine",
                    EmailConfirmed = true
                };
                await _userManager.CreateAsync(demoUser, "Admin123!");
            }

            await _signInManager.SignInAsync(demoUser, isPersistent: true);
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new RegisterViewModel());
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var existingByEmail = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (existingByEmail != null)
            {
                ModelState.AddModelError(nameof(model.Email), "This email is already connected to an account.");
                return View(model);
            }

            var cleanUserName = model.DisplayName.Trim().Replace(" ", "").ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(cleanUserName))
            {
                cleanUserName = "listener" + Random.Shared.Next(1000, 9999);
            }
            if (await _userManager.FindByNameAsync(cleanUserName) != null)
            {
                cleanUserName += Random.Shared.Next(100, 999);
            }

            var newUser = new ApplicationUser
            {
                UserName = cleanUserName,
                Email = model.Email.Trim(),
                DisplayName = model.DisplayName.Trim(),
                Country = string.IsNullOrWhiteSpace(model.Country) ? "Ukraine" : model.Country.Trim(),
                PlanName = "Spotify Free",
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(newUser, model.Password);
            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(model);
            }

            await _signInManager.SignInAsync(newUser, isPersistent: true);
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Manage()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            var vm = new AccountManageViewModel
            {
                UserName = user.UserName ?? "user",
                Email = user.Email ?? string.Empty,
                DisplayName = string.IsNullOrWhiteSpace(user.DisplayName) ? (user.UserName ?? "User") : user.DisplayName,
                Country = string.IsNullOrWhiteSpace(user.Country) ? "Ukraine" : user.Country,
                PlanName = string.IsNullOrWhiteSpace(user.PlanName) ? "Spotify Free" : user.PlanName,
                AvatarUrl = user.AvatarUrl ?? string.Empty,
                StatusMessage = TempData["AccountStatus"] as string,
                ErrorMessage = TempData["AccountError"] as string
            };

            return View(vm);
        }

        [Authorize]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> UpdateProfile(AccountManageViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            if (string.IsNullOrWhiteSpace(model.DisplayName) || string.IsNullOrWhiteSpace(model.Email))
            {
                TempData["AccountError"] = "Display name and email cannot be empty.";
                return RedirectToAction("Manage");
            }

            user.DisplayName = model.DisplayName.Trim();
            user.Email = model.Email.Trim();
            user.NormalizedEmail = model.Email.Trim().ToUpperInvariant();
            user.Country = string.IsNullOrWhiteSpace(model.Country) ? "Ukraine" : model.Country.Trim();
            if (!string.IsNullOrWhiteSpace(model.AvatarUrl))
            {
                user.AvatarUrl = model.AvatarUrl.Trim();
            }

            var result = await _userManager.UpdateAsync(user);
            TempData["AccountStatus"] = result.Succeeded
                ? "Profile saved."
                : "Could not save profile changes.";

            return RedirectToAction("Manage");
        }

        [Authorize]
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> ChangePassword(AccountManageViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            if (string.IsNullOrWhiteSpace(model.CurrentPassword) || string.IsNullOrWhiteSpace(model.NewPassword))
            {
                TempData["AccountError"] = "Please fill in your current and new password.";
                return RedirectToAction("Manage");
            }

            if (model.NewPassword != model.ConfirmNewPassword)
            {
                TempData["AccountError"] = "New passwords do not match.";
                return RedirectToAction("Manage");
            }

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                TempData["AccountStatus"] = "Password updated successfully.";
            }
            else
            {
                TempData["AccountError"] = result.Errors.FirstOrDefault()?.Description ?? "Could not change password.";
            }

            return RedirectToAction("Manage");
        }
    }
}