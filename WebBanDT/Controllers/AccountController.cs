using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebBanDT.Areas.Admin.Repository;
using WebBanDT.Models;
using WebBanDT.Models.ViewModels;

namespace WebBanDT.Controllers
{
	public class AccountController : Controller
	{
		private readonly UserManager<AppUserModel> _userManager;
		private readonly SignInManager<AppUserModel> _signInManager;
		private readonly IEmailSender _emailSender;
		public AccountController(SignInManager<AppUserModel> signInManager, UserManager<AppUserModel> userManager,IEmailSender emailSender)
		{
			_signInManager = signInManager;
			_userManager = userManager;
			_emailSender = emailSender;
		}

		// Hiển thị trang login - GET
		[HttpGet]
		public IActionResult Login()
		{
			//con phai chinh sua
			return View(new UserModel()); // Trả về UserModel cho View
		}

        // Xử lý dữ liệu đăng nhập - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var result = await _signInManager.PasswordSignInAsync(model.Username, model.Password, isPersistent: false, lockoutOnFailure: false);

                if (result.Succeeded)
                {
                    // Lấy người dùng từ cơ sở dữ liệu sử dụng tên đăng nhập
                    var user = await _userManager.FindByNameAsync(model.Username);
                    if (user != null)
                    {
                        TempData["success"] = "Đăng nhập thành công";

                        // Sử dụng email của người dùng để gửi email
                        var receiver = user.Email;
                        var subject = "Đăng nhập thành công";
                        var message = "Đăng nhập thành công, trải nghiệm dịch vụ nhé";
                        await _emailSender.SendEmailAsync(receiver, subject, message);

                        return Redirect(model.ReturnUrl ?? "/");
                    }

                    ModelState.AddModelError(string.Empty, "Không tìm thấy thông tin người dùng.");
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Đăng nhập không thành công.");
                }
            }

            return View(model);
        }


        // Hiển thị trang tạo user - GET
        [HttpGet]
		public IActionResult Create()
		{
			return View(new UserModel());
		}

		// Xử lý việc tạo user - POST
		[HttpPost]
		[ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserModel user)
        {
            if (ModelState.IsValid)
            {
                AppUserModel newUser = new AppUserModel { UserName = user.Username, Email = user.Email,PhoneNumber=user.Phone };
                IdentityResult result = await _userManager.CreateAsync(newUser, user.Password);

                if (result.Succeeded)
                {
                    TempData["success"] = "Tạo user thành công";
                    return Redirect("/Account/Login");
                }

                foreach (IdentityError error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }
            return View(user);
        }
		public async Task<IActionResult> Logout(string returnUlr="/")
		{
			await _signInManager.SignOutAsync();
			return Redirect(returnUlr);
		}
    }
}

