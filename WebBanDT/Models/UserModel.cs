using System.ComponentModel.DataAnnotations;

public class UserModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập UserName")]
    public string Username { get; set; }

    public string Email { get; set; }
    public string Phone { get; set; }
    [DataType(DataType.Password)]
    [Required(ErrorMessage = "Vui lòng nhập Password")]
    public string Password { get; set; }
    public string  ReturnUrl { get; set; }


}
