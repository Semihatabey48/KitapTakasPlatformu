using KitapTakasPlatformu.Models;
using KitapTakasPlatformu.Services;
using KitapTakasPlatformu.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace KitapTakasPlatformu.Controllers
{
	public class AccountController : Controller
	{
		private readonly UserManager<AppUser> _userManager;
		private readonly SignInManager<AppUser> _signInManager;
		private readonly IEmailService _emailService;
		private readonly IMemoryCache _cache;

		public AccountController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager,
			IEmailService emailService, IMemoryCache cache)
		{
			_userManager = userManager;
			_signInManager = signInManager;
			_emailService = emailService;
			_cache = cache;
		}

		[HttpGet]
		public IActionResult Login(string? returnUrl = null)
		{
			ViewData["ReturnUrl"] = returnUrl;
			return View();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
		{
			ViewData["ReturnUrl"] = returnUrl;
			if (!ModelState.IsValid) return View(model);

			var result = await _signInManager.PasswordSignInAsync(
				model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);

			if (result.Succeeded)
			{
				// Yalnızca site içi adreslere dön (open redirect önlemi)
				if (Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);

				var user = await _userManager.FindByEmailAsync(model.Email);
				if (user != null && await _userManager.IsInRoleAsync(user, "Admin"))
					return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

				return RedirectToAction("Index", "Home");
			}

			if (result.IsLockedOut)
			{
				ModelState.AddModelError("", "Çok fazla hatalı deneme yapıldı. Lütfen birkaç dakika sonra tekrar deneyin veya şifrenizi sıfırlayın.");
				return View(model);
			}

			if (result.IsNotAllowed)
			{
				// Doğrulanmamış hesap olduğunu yalnızca şifreyi bilene söyle
				var user = await _userManager.FindByEmailAsync(model.Email);
				if (user != null && await _userManager.CheckPasswordAsync(user, model.Password))
				{
					ViewData["ShowResend"] = true;
					ModelState.AddModelError("", "Giriş yapmadan önce e-posta adresinizi doğrulamalısınız.");
					return View(model);
				}
			}

			ModelState.AddModelError("", "E-posta veya şifre hatalı.");
			return View(model);
		}

		[HttpGet]
		public IActionResult Register() => View();

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Register(RegisterViewModel model)
		{
			if (!ModelState.IsValid) return View(model);

			var user = new AppUser
			{
				UserName = model.Email,
				Email = model.Email,
				FullName = model.FullName,
				StudentNumber = model.StudentNumber,
				CreatedAt = DateTime.Now
			};

			var result = await _userManager.CreateAsync(user, model.Password);
			if (result.Succeeded)
			{
				await _userManager.AddToRoleAsync(user, "User");

				if (_userManager.Options.SignIn.RequireConfirmedEmail)
				{
					bool sent = await SendConfirmationAsync(user);
					return Message("E-postanı Doğrula", sent
						? "Hesabın oluşturuldu. E-posta adresine gönderdiğimiz bağlantıya tıkladıktan sonra giriş yapabilirsin. Gelmediyse spam klasörüne de bak."
						: "Hesabın oluşturuldu ancak doğrulama e-postası gönderilemedi. Lütfen biraz sonra yeniden göndermeyi dene.", showResend: true);
				}

				await _signInManager.SignInAsync(user, isPersistent: false);
				return RedirectToAction("Index", "Home");
			}

			foreach (var error in result.Errors)
				ModelState.AddModelError("", error.Description);

			return View(model);
		}

		[HttpGet]
		public async Task<IActionResult> ConfirmEmail(string? userId, string? token)
		{
			var user = string.IsNullOrEmpty(userId) ? null : await _userManager.FindByIdAsync(userId);
			bool confirmed = user != null && !string.IsNullOrEmpty(token)
				&& (await _userManager.ConfirmEmailAsync(user, token)).Succeeded;

			return confirmed
				? Message("E-posta Doğrulandı", "E-posta adresin doğrulandı. Artık giriş yapabilirsin.")
				: Message("Bağlantı Geçersiz", "Doğrulama bağlantısı hatalı veya süresi dolmuş. Yeni bir bağlantı isteyebilirsin.", showResend: true);
		}

		[HttpGet]
		public IActionResult ResendConfirmation() => View();

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> ResendConfirmation(EmailRequestViewModel model)
		{
			if (!CanSendEmail()) return View(model);

			var user = await _userManager.FindByEmailAsync(model.Email);
			if (user != null && !user.EmailConfirmed && TryStartCooldown("confirm", user))
				await SendConfirmationAsync(user);

			// Hesabın var olup olmadığı belli edilmez
			return Message("E-postanı Kontrol Et", "Bu adrese ait doğrulanmamış bir hesap varsa yeni doğrulama bağlantısı gönderildi.");
		}

		[HttpGet]
		public IActionResult ForgotPassword() => View();

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> ForgotPassword(EmailRequestViewModel model)
		{
			if (!CanSendEmail()) return View(model);

			var user = await _userManager.FindByEmailAsync(model.Email);
			if (user != null && TryStartCooldown("reset", user))
			{
				var token = await _userManager.GeneratePasswordResetTokenAsync(user);
				await _emailService.SendLinkAsync(user.Email!, "BookLoop şifre sıfırlama",
					$"Merhaba {user.FullName}, şifreni sıfırlamak için aşağıdaki bağlantıyı kullan. Bağlantı 24 saat geçerlidir.",
					"Şifremi Sıfırla",
					Url.Action(nameof(ResetPassword), "Account", new { userId = user.Id, token })!);
			}

			return Message("E-postanı Kontrol Et", "Bu adrese ait bir hesap varsa şifre sıfırlama bağlantısı gönderildi. Gelmediyse spam klasörüne de bak.");
		}

		[HttpGet]
		public IActionResult ResetPassword(string? userId, string? token)
		{
			if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
				return RedirectToAction(nameof(ForgotPassword));

			return View(new ResetPasswordViewModel { UserId = userId, Token = token });
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
		{
			if (!ModelState.IsValid) return View(model);

			var user = await _userManager.FindByIdAsync(model.UserId);
			var result = user == null ? null : await _userManager.ResetPasswordAsync(user, model.Token, model.Password);
			if (user == null || !result!.Succeeded)
			{
				ModelState.AddModelError("", "Bağlantı geçersiz veya süresi dolmuş. Lütfen yeni bir sıfırlama bağlantısı isteyin.");
				return View(model);
			}

			// Bağlantı e-postaya gittiği için adresin sahibi olduğu da kanıtlanmış olur
			if (!user.EmailConfirmed)
			{
				user.EmailConfirmed = true;
				await _userManager.UpdateAsync(user);
			}

			// Hesabın sahibi hatalı denemeler yüzünden kilitli kalmasın
			await _userManager.SetLockoutEndDateAsync(user, null);
			await _userManager.ResetAccessFailedCountAsync(user);

			return Message("Şifren Değişti", "Yeni şifrenle giriş yapabilirsin.");
		}

		[Authorize]
		[HttpGet]
		public IActionResult ChangePassword() => View();

		[Authorize]
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
		{
			if (!ModelState.IsValid) return View(model);

			var user = await _userManager.GetUserAsync(User);
			if (user == null) return Challenge();

			var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.Password);
			if (!result.Succeeded)
			{
				ModelState.AddModelError(nameof(model.CurrentPassword), "Mevcut şifreniz hatalı.");
				return View(model);
			}

			await _signInManager.RefreshSignInAsync(user);
			TempData["Success"] = "Şifreniz değiştirildi.";
			return RedirectToAction("Index", "Home");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Logout()
		{
			await _signInManager.SignOutAsync();
			return RedirectToAction("Index", "Home");
		}

		[HttpGet]
		public IActionResult AccessDenied() => View();

		private ViewResult Message(string title, string text, bool showResend = false) =>
			View("Message", new AccountMessageViewModel(title, text, showResend));

		private bool CanSendEmail()
		{
			if (!_emailService.IsAvailable)
				ModelState.AddModelError("", "E-posta gönderimi şu anda kullanılamıyor. Lütfen site yöneticisine ulaşın.");
			return ModelState.IsValid;
		}

		// Aynı hesaba dakikada en fazla bir e-posta (e-posta bombardımanı önlemi)
		private bool TryStartCooldown(string purpose, AppUser user)
		{
			var key = $"mail:{purpose}:{user.Id}";
			if (_cache.TryGetValue(key, out _)) return false;
			_cache.Set(key, true, TimeSpan.FromMinutes(1));
			return true;
		}

		private async Task<bool> SendConfirmationAsync(AppUser user)
		{
			var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
			return await _emailService.SendLinkAsync(user.Email!, "BookLoop e-posta doğrulama",
				$"Merhaba {user.FullName}, BookLoop hesabını kullanmaya başlamak için e-posta adresini doğrula.",
				"E-postamı Doğrula",
				Url.Action(nameof(ConfirmEmail), "Account", new { userId = user.Id, token })!);
		}
	}
}
