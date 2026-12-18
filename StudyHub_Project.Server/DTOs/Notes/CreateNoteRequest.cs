using System.ComponentModel.DataAnnotations;

namespace StudyHub_Project.Server.DTOs.Notes;

public class CreateNoteRequest
{
    [Required(ErrorMessage = "Введите заголовок")]
    [MaxLength(200, ErrorMessage = "Запись слишком длинная")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Запись не может быть пустой")]
    [MaxLength(5000, ErrorMessage = "Запись слишком длинная")]
    public string Text { get; set; } = string.Empty;
}
