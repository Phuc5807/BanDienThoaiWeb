using Microsoft.AspNetCore.Identity;

namespace WebBanDT.Models
{
	public class AppUserModel :IdentityUser

	{
		public string Occupation;
		public string RoleId { get; set; }
	}
}
