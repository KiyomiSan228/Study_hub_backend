using System.ComponentModel.DataAnnotations;

namespace StudyHub_Project.Server.DTOs.Auth;

public class UpdateAccountRequest
{
    [Required(ErrorMessage = "Заполните все поля")]
    [MaxLength(50, ErrorMessage = "Имя слишком длинное")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Заполните все поля")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Заполните все поля")]
    public string Phone { get; set; } = string.Empty;

    public string? CurrentPassword { get; set; }

    // Если поле не передано, сохраняем прежний юзернейм.
    public string? Username { get; set; }
}
