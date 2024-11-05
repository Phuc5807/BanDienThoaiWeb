using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NuGet.Protocol;
using System.Security.Claims;
using WebBanDT.Areas.Admin.Repository;
using WebBanDT.Models;
using WebBanDT.Models.Repository;
using WebBanDT.Models.ViewModels;
using static NuGet.Packaging.PackagingConstants;

namespace WebBanDT.Controllers
{
	public class AccountController : Controller
	{
		private readonly UserManager<AppUserModel> _userManager;
		private readonly SignInManager<AppUserModel> _signInManager;
		private readonly IEmailSender _emailSender;
        private readonly DataContext _dataContext;
        public AccountController(SignInManager<AppUserModel> signInManager, UserManager<AppUserModel> userManager,IEmailSender emailSender, DataContext _context)
		{
			_signInManager = signInManager;
			_userManager = userManager;
			_emailSender = emailSender;
            _dataContext = _context;
        }

		// Hiển thị trang login - GET
		[HttpGet]
		public IActionResult Login()
		{
			//con phai chinh sua
			return View(); // Trả về UserModel cho View
		}
        public async Task<IActionResult> UpdateAccount()
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return RedirectToAction("Login", "Account");
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return NotFound();
            }

            // Tạo một thể hiện AppUserModel với thông tin người dùng
            var model = new AppUserModel
            {
                UserName = user.UserName,
                Email = user.Email,
                Phone = user.PhoneNumber, // Giả sử bạn muốn lấy số điện thoại
                PasswordHash = user.PasswordHash
            };

            return View(model); // Trả về AppUserModel cho view
        }


        [HttpPost]
        public async Task<IActionResult> UpdateInfoAccount(AppUserModel user)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Lấy người dùng theo ID
            var userById = await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (userById == null)
            {
                return NotFound();
            }
            else
            {
                // Cập nhật các thuộc tính người dùng
                userById.PhoneNumber = user.Phone; // Cập nhật số điện thoại
                                                   // Thêm các thuộc tính khác nếu cần thiết, ví dụ:
                                                   // userById.Email = user.Email; // nếu bạn cho phép cập nhật email
                                                   //update user với mật khẩu mới
               
                var passwordHasher = new PasswordHasher<AppUserModel>();

                var passwordHash = passwordHasher.HashPassword(userById, user.PasswordHash);

                userById.PasswordHash = passwordHash;
                _dataContext.Update(userById);
                await _dataContext.SaveChangesAsync();
                TempData["success"] = "Cập nhật tài khoản thành công";

              
            }
            return RedirectToAction("UpdateAccount", "Account");
        }


        public async Task<IActionResult> NewPass(AppUserModel user , string token)
        {
            var checkUser = await _userManager.Users
                .Where(u => u.Email == user.Email)
                .Where(u => u.Token == user.Token).FirstOrDefaultAsync();
            if (checkUser != null)
            {
                ViewBag.Email=checkUser.Email;
                ViewBag.Token=token;
            }
            else
            {
                TempData["error"] = "Email không tồn tại hoặc token không đúng";
                return RedirectToAction("ForgotPass","Account");

            }
            return View(); 
        }

        [HttpPost]
        public async Task<IActionResult> UpdateNewPassword(AppUserModel user, string token)
        {
            var checkUser = await _userManager.Users
                .FirstOrDefaultAsync(u => u.Email == user.Email && u.Token == token);

            if (checkUser != null)
            {
                // Tạo token mới và hash mật khẩu mới
                string newToken = Guid.NewGuid().ToString();
                var passwordHasher = new PasswordHasher<AppUserModel>();
                var passwordHash = passwordHasher.HashPassword(checkUser, user.PasswordHash);

                // Cập nhật thông tin người dùng
                checkUser.PasswordHash = passwordHash;
                checkUser.Token = newToken;
                await _userManager.UpdateAsync(checkUser);

                TempData["success"] = "Đặt lại mật khẩu thành công";
                return RedirectToAction("Login", "Account");
            }
            else
            {
                TempData["error"] = "Email không tồn tại hoặc token không đúng";
                return RedirectToAction("ForgotPass", "Account");
            }
        }


        [HttpPost]
        public async Task<IActionResult> SendMailForgotPass(AppUserModel user)
        {
            var checkMail = await _userManager.Users.FirstOrDefaultAsync(u => u.Email == user.Email);
            if (checkMail == null)
            {
                TempData["error"] = "Email không hợp lệ";
                return RedirectToAction("ForgotPass", "Account");
            }
            else
            {
                string token = Guid.NewGuid().ToString();
                checkMail.Token = token;
                _dataContext.Update(checkMail);
                await _dataContext.SaveChangesAsync();
                string receiver = checkMail.Email;
                string subject = "Change password for user " + checkMail.Email;
                string message = $"Bấm vào link này để thay đổi mật khẩu <a href='{Request.Scheme}://{Request.Host}/Account/NewPass?email={checkMail.Email}&Token={token}'>Click here</a>";
                await _emailSender.SendEmailAsync(receiver, subject, message);
            }
            TempData["success"] = "Đã xác nhận email thành công. Vui lòng kiểm tra email để đặt lại mật khẩu.";
            return RedirectToAction("ForgotPass", "Account");
        }

        public async Task<IActionResult> ForgotPass()
        {
          
            return View(); 
        }
        //Xử lý dữ liệu đăng nhập - POST
        //   [HttpPost]
        //   [ValidateAntiForgeryToken]
        //    public async Task<IActionResult> Login(UserModel model)
        //    {
        //        if (ModelState.IsValid)
        //        {

        //var result = await _signInManager.PasswordSignInAsync(model.Username, model.Password, isPersistent: false, lockoutOnFailure: false);

        //            if (result.Succeeded)
        //            {
        //                // Lấy người dùng từ cơ sở dữ liệu sử dụng tên đăng nhập
        //                var user = await _userManager.FindByNameAsync(model.Username);
        //                if (user != null)
        //                {
        //                    TempData["success"] = "Đăng nhập thành công";

        //                    // Sử dụng email của người dùng để gửi email
        //                    var receiver = user.Email;
        //                    var subject = "Đăng nhập thành công";
        //                    var message = "Đăng nhập thành công, trải nghiệm dịch vụ nhé";
        //                    await _emailSender.SendEmailAsync(receiver, subject, message);

        //                    return Redirect(model.ReturnUrl ?? "/");
        //                }

        //                ModelState.AddModelError(string.Empty, "Không tìm thấy thông tin người dùng.");
        //            }
        //            else
        //            {
        //                ModelState.AddModelError(string.Empty, "Đăng nhập không thành công.");
        //            }
        //        }

        //        return View(model);
        //    }
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Login(UserModel model)
        //{
        //	if (ModelState.IsValid)
        //	{
        //		var result = await _signInManager.PasswordSignInAsync(model.Username, model.Password, isPersistent: false, lockoutOnFailure: false);

        //		if (result.Succeeded)
        //		{
        //			// Lấy người dùng từ cơ sở dữ liệu sử dụng tên đăng nhập
        //			var user = await _userManager.FindByNameAsync(model.Username);
        //			if (user != null)
        //			{
        //				// Gửi email thông báo
        //				TempData["success"] = "Đăng nhập thành công";
        //				var receiver = user.Email;
        //				var subject = "Đăng nhập thành công";
        //				var message = "Đăng nhập thành công, trải nghiệm dịch vụ nhé";
        //				await _emailSender.SendEmailAsync(receiver, subject, message);

        //				// Chuyển đổi RoleId sang kiểu int nếu cần thiết
        //				if (int.TryParse(user.RoleId, out int roleNumericId))
        //				{
        //					// Thiết lập ViewData cho layout dựa trên RoleId
        //					if (roleNumericId == 3)
        //					{
        //						ViewData["Layout"] = "_LayoutAdmin";
        //					}
        //					else
        //					{
        //						ViewData["Layout"] = "_Layout"; // Layout cho người dùng bình thường
        //					}
        //				}
        //				else
        //				{
        //					// Xử lý trường hợp không thể chuyển đổi RoleId
        //					ModelState.AddModelError(string.Empty, "Vai trò người dùng không hợp lệ.");
        //					return View(model);
        //				}

        //				// Chuyển hướng người dùng đến trang chính hoặc trang đã yêu cầu
        //				return RedirectToAction("Index", "Home"); // Hoặc trang mong muốn khác
        //			}
        //			else
        //			{
        //				ModelState.AddModelError(string.Empty, "Không tìm thấy thông tin người dùng.");
        //			}
        //		}
        //		else
        //		{
        //			ModelState.AddModelError(string.Empty, "Đăng nhập không thành công.");
        //		}
        //	}

        //	// Nếu có lỗi, quay lại với model đã nhập
        //	return View(model);
        //}



        // Xử lý dữ liệu đăng nhập - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(UserModel model)
        {
            if (ModelState.IsValid)
            {
                var result = await _signInManager.PasswordSignInAsync(model.Username, model.Password, isPersistent: false, lockoutOnFailure: false);

                if (result.Succeeded)
                {
                    // Lấy người dùng từ cơ sở dữ liệu dựa trên tên đăng nhập
                    var user = await _userManager.FindByNameAsync(model.Username);
                    if (user != null)
                    {
                        TempData["success"] = "Đăng nhập thành công";

                        // Kiểm tra quyền của người dùng
                        var roles = await _userManager.GetRolesAsync(user);
                        if (roles.Contains("Admin"))
                        {
                            // Nếu người dùng có quyền Admin, điều hướng tới Admin Area
                            return RedirectToAction("IndexAdmin", "Home");
                        }
                        else
                        {
                            return RedirectToAction("Index", "Home");
                        }

                        // Sử dụng email của người dùng để gửi email thông báo đăng nhập thành công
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
        [HttpGet]
        public async Task<IActionResult> History()
        {
            if ((bool)!User.Identity?.IsAuthenticated)
            {
                return RedirectToAction("Login", "Account");
            }


            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userName = User.FindFirstValue(ClaimTypes.Name);
            var Orders = await _dataContext.Orders
                .Where(od => od.UserName == userName)
                .OrderByDescending(od => od.Id)
                .ToListAsync();

            ViewBag.UserName=userName;
            
            return View(Orders);
        }
        public async Task<IActionResult> CancelOrder(string ordercode)
        {
            if ((bool)!User.Identity?.IsAuthenticated)
            {
                return RedirectToAction("Login", "Account");
            }
            try
            {
                var order = await _dataContext.Orders.Where(o => o.OrderCode == ordercode).FirstAsync();
                order.Status = 3;
                _dataContext.Update(order);
                await _dataContext.SaveChangesAsync();
            }
            catch (Exception ex) 
            {
                return BadRequest("Xảy ra lỗi trong quá trình xóa đơn hàng");       
            }
            return RedirectToAction("History", "Account");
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
            await HttpContext.SignOutAsync();
            await _signInManager.SignOutAsync();
           
			return Redirect(returnUlr);
		}

        public async Task LoginByGoogle()
        {
            await HttpContext.ChallengeAsync(GoogleDefaults.AuthenticationScheme,

                new AuthenticationProperties
                { 
                    RedirectUri = Url.Action("GoogleResponse")
                });
        }
        public async Task<IActionResult> GoogleResponse()
        {
            
            var result = await HttpContext
               .AuthenticateAsync(GoogleDefaults.AuthenticationScheme);
            if(!result.Succeeded)
            {
                //Nếu xác thực ko thành công quay về trang login
                return RedirectToAction("Login");
            }
            var claims = result.Principal.Identities.FirstOrDefault().Claims.Select(claim => new
            {
                claim.Issuer,
                claim.OriginalIssuer,
                claim.Type,
                claim.Value
            });
           // return Json(claims);
           var email=claims.FirstOrDefault(c=>c.Type==ClaimTypes.Email)?.Value;
            string UserName = email.Split('@')[0];
            //check xem user có tồn tại không
            var existingUser=await _userManager.FindByEmailAsync(email);
            if(existingUser==null)
            {
                //nếu user không tồn tại trong db thì tạo user mới với password hashed mặc định 1-9
                var passwordHasher = new PasswordHasher<AppUserModel>();
                var hasedPassword = passwordHasher.HashPassword(null, "123456789");
                //tạo user mới 
                var newUser = new AppUserModel { UserName = UserName, Email = email, };
                newUser.PasswordHash = hasedPassword;
                var CreateUserResult=await _userManager.CreateAsync(newUser);
                if(!CreateUserResult.Succeeded)
                {
                    TempData["error"] = "Đăng ký tài khoản thất bai vui lòng thử lại sau";
                    return RedirectToAction("Login","Account");
                }
                else
                {
                    await _signInManager.SignInAsync(newUser,isPersistent:false);
                    TempData["success"] = "Đăng ký tài khoản thành công";
                    return RedirectToAction("Index","Home");
                }
            }
            else
            {
                //User đã tồn tại thì đăng nhập luôn vs existingUser
                await _signInManager.SignInAsync(existingUser, isPersistent: false);
                TempData["success"] = "Đăng nhập thành công";
            }
            return RedirectToAction("Index","Home");
        }
    }
}

