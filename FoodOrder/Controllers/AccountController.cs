using FoodOrder.Models;
using FoodOrder.Services;
using FoodOrder.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FoodOrder.Controllers
{
    [AllowAnonymous]
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _email;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            IEmailService email)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _email = email;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
            return View("Index", new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View("Index", model);

            var user = await _userManager.FindByNameAsync(model.UserName);
            if (user == null || !user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "Sai tên đăng nhập hoặc mật khẩu.");
                return View("Index", model);
            }

            var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                    return Redirect(model.ReturnUrl);

                return RedirectToRoleHome(await _userManager.GetRolesAsync(user));
            }

            ModelState.AddModelError(string.Empty, result.IsLockedOut
                ? "Tài khoản bị khóa tạm thời, vui lòng thử lại sau."
                : "Sai tên đăng nhập hoặc mật khẩu.");
            return View("Index", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        public IActionResult AccessDenied() => View();

        [HttpGet]
        public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user != null && user.IsActive)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var link = Url.Action(nameof(ResetPassword), "Account",
                    new { userId = user.Id, token }, Request.Scheme)!;
                await _email.TrySendPasswordResetAsync(user.Email!, user.FullName ?? user.UserName!, link);
            }

            ViewData["Info"] = "Nếu email tồn tại trên hệ thống, hướng dẫn đặt lại mật khẩu đã được gửi.";
            return View(new ForgotPasswordViewModel());
        }

        [HttpGet]
        public IActionResult ResetPassword(string userId, string token)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
                return RedirectToAction(nameof(Login));

            return View(new AccountResetPasswordViewModel { UserId = userId, Token = token });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(AccountResetPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByIdAsync(model.UserId);
            if (user == null) return RedirectToAction(nameof(Login));

            var result = await _userManager.ResetPasswordAsync(user, model.Token, model.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }

            TempData["Success"] = "Đặt lại mật khẩu thành công. Hãy đăng nhập bằng mật khẩu mới.";
            return RedirectToAction(nameof(Login));
        }

        private IActionResult RedirectToRoleHome(IList<string> roles)
        {
            if (roles.Contains(AppRoles.Admin))
                return RedirectToAction("Index", "Home", new { area = "Admin" });
            if (roles.Contains(AppRoles.Cashier))
                return RedirectToAction("Index", "Home", new { area = "Cashier" });
            if (roles.Contains(AppRoles.Kitchen))
                return RedirectToAction("Index", "Queue", new { area = "Kitchen" });
            if (roles.Contains(AppRoles.Waiter))
                return RedirectToAction("Index", "Home", new { area = "Waiter" });

            return RedirectToAction("Index", "Home");
        }
    }
}
