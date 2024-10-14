using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebBanDT.Models;
using WebBanDT.Models.Repository;

namespace WebBanDT.Areas.Admin.Controllers
{
    [Area("Admin")]

    [Authorize(Roles = "Admin")] // Chỉ cho phép người dùng có vai trò Admin
    public class ContactController : Controller
    {
        private readonly DataContext _dataContext;
        private readonly IWebHostEnvironment _webHostEnviroment;
        public ContactController(DataContext context, IWebHostEnvironment webHostEnvironment)
        {
            _webHostEnviroment = webHostEnvironment;
            _dataContext = context;
        }
        public IActionResult Index()
        {
            var contact = _dataContext.Contacts.ToList();
            return View(contact);
        }
        public async Task<IActionResult> Edit()
        {
            ContactModel contact=await _dataContext.Contacts.FirstOrDefaultAsync();
            return View(contact);   
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int Id, ContactModel contact)
        {

            var existed_contact = _dataContext.Contacts.FirstOrDefault();
            if (ModelState.IsValid)//neu tinh trang cua cac model chuan 
            {

               
                if (contact.ImageUpload != null)
                {

                    string uploadDir = Path.Combine(_webHostEnviroment.WebRootPath, "media/logo");//luu anh vua update vao wwwroot/meida/products
                                                                                                      //  string imageName = Guid.NewGuid().ToString() + "_" + product.ImageUpload.FileName;//chuoi random cai nay co the bo
                    string imageName = contact.ImageUpload.FileName;
                    string filePath = Path.Combine(uploadDir, imageName);
                    //xoa anh cu
                    string oldfileImage = Path.Combine(uploadDir, existed_contact.LogoImage);
                    try
                    {
                        if (System.IO.File.Exists(oldfileImage))
                        {
                            System.IO.File.Delete(oldfileImage);
                        }
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("", "An error occurred while deleteing the product image");
                    }
                    FileStream fs = new FileStream(filePath, FileMode.Create);
                    await contact.ImageUpload.CopyToAsync(fs);
                    fs.Close();
                    existed_contact.LogoImage = imageName;

                }
                existed_contact.Name = contact.Name;
                existed_contact.Description = contact.Description;
                existed_contact.Phone = contact.Phone;
                existed_contact.Map = contact.Map;
                existed_contact.Email = contact.Email;

                _dataContext.Update(existed_contact);
                await _dataContext.SaveChangesAsync();
                TempData["success"] = "Cập nhật liên hệ thành công";
                return RedirectToAction("Index");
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
            return View(contact);
        }
    }
}
