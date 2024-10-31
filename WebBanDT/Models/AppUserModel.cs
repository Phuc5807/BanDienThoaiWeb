using Microsoft.AspNetCore.Identity;

namespace WebBanDT.Models
{
	public class AppUserModel :IdentityUser

	{
		public string Occupation {  get; set; }
		public string RoleId { get; set; }
        public string Token { get; set; }
        public string Phone { get; set; }
    }
}
