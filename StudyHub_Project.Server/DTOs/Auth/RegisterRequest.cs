using System.ComponentModel.DataAnnotations;

namespace StudyHub_Project.Server.DTOs.Auth;

public class RegisterRequest
{
    [Required(ErrorMessage = "Заполните все поля")]
    [MaxLength(50, ErrorMessage = "Имя слишком длинное")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Заполните все поля")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Заполните все поля")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Заполните все поля")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Заполните все поля")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Заполните все поля")]
    public string PasswordRepeat { get; set; } = string.Empty;
}
