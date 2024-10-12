using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebBanDT.Models;
using WebBanDT.Models.Repository;

namespace WebBanDT.Areas.Admin.Controllers
{
	[Area("Admin")]
    [Route("Admin/User")]
    [Authorize(Roles = "Admin")] // Chỉ cho phép người dùng có vai trò Admin
    public class UserController : Controller
    {
        private readonly UserManager<AppUserModel> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly DataContext _dataContext;
        public UserController(DataContext context,UserManager<AppUserModel> userManager, RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _dataContext=context;
        }
        [HttpGet]
        [Route("Index")]
        public async Task<IActionResult> Index()
        {
            var usersWithRoles=await(from u in _dataContext.Users
                                     join ur in _dataContext.UserRoles on u.Id equals ur.UserId
                                     join r in _dataContext.Roles on ur.RoleId equals r.Id
                                     select new { User = u, RoleName = r.Name }).ToListAsync();
            return View(usersWithRoles);
        }
        [HttpGet]
        [Route("Create")]
        public async Task<IActionResult> Create()
        {
            var roles=await _roleManager.Roles.ToListAsync();
            ViewBag.Roles = new SelectList(roles, "Id", "Name");
            return View(new AppUserModel());
        }
        [HttpPost]
        [Route("Create")]
        public async Task<IActionResult> Create(AppUserModel user)
        {
           if(ModelState.IsValid)
            {
                var createUserResult= await _userManager.CreateAsync(user,user.PasswordHash);//tao user thanh cong
                if(createUserResult.Succeeded)
                {
                    var createUser=await _userManager.FindByEmailAsync(user.Email);//tim user dua vao email
                    var userId=createUser.Id;//lay User Id
                    var role=_roleManager.FindByIdAsync(user.RoleId);   //lay role id
                    ////gan quyen
                    var addToRoleResult = await _userManager.AddToRoleAsync(createUser, role.Result.NormalizedName);
                    if (!addToRoleResult.Succeeded)
                    {
                        foreach (var error in createUserResult.Errors)
                        {
                            ModelState.AddModelError(string.Empty, error.Description);
                        }
                    }
                    return RedirectToAction("Index","User");
                }
                else
                {
                    AddIdentityErrors(createUserResult);
                    return View(user);
                }
            }
            else
            {
                TempData["error"] = "Model có 1 vài thứ đang bị lỗi";
                List<string> errors = new List<string>();
                foreach (var value in ModelState.Values)
                {
                    foreach (var error in value.Errors)
                    {
                        errors.Add(error.ErrorMessage);
                    }
                }
                string errorMassage = string.Join("\n", errors);
                return BadRequest(errorMassage);
            }
            var roles = await _roleManager.Roles.ToListAsync();
            ViewBag.Roles = new SelectList(roles, "Id", "Name");
            return View(user);
        }
        [HttpGet]
        [Route("Edit")]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }
            var roles = await _roleManager.Roles.ToListAsync();
            ViewBag.Roles = new SelectList(roles, "Id", "Name");
            return View(user);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("Edit")]
        public async Task<IActionResult> Edit(string id,AppUserModel user)
        {
            var existingUser=await _userManager.FindByIdAsync(id);//lay user dua vao id
            if (existingUser == null)
            {
                return NotFound();
            }
            if(ModelState.IsValid)
            {
                //update
                existingUser.UserName = user.UserName;
                existingUser.Email= user.Email;
                existingUser.PhoneNumber = user.PhoneNumber;
                existingUser.RoleId = user.RoleId;
                var updateResult = await _userManager.UpdateAsync(existingUser);
                if (updateResult.Succeeded)
                {
                    return RedirectToAction("Index", "User");
                }
                else
                {
                    AddIdentityErrors(updateResult);
                    return View(existingUser);
                }
            }
            var roles = await _roleManager.Roles.ToListAsync();
            ViewBag.Roles = new SelectList(roles, "Id", "Name");
            //Model validation fail
            TempData["error"] = "Model validation failed.";
            var errors=ModelState.Values.SelectMany(v => v.Errors.Select(e=>e.ErrorMessage)).ToList();
            string errorMessage=string.Join("\n", errors);
            return View(existingUser);
        }

        [HttpGet]
        [Route("Delete")]
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }
            var user =await _userManager.FindByIdAsync(id);
            if(user == null)
            {
                return NotFound();
            }
            var daleteResult=await _userManager.DeleteAsync(user);
            if (! daleteResult.Succeeded)
            {
                return View("Error");
            }
            TempData["success"] = "Người dùng đã được xóa thành công";
            return RedirectToAction("Index");
        }

        private void AddIdentityErrors(IdentityResult identityResult)
        {
            foreach(var error in identityResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }
    }
}
