using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace StudyHub_Project.Server.DTOs;

// После создания владелец может менять только вместимость, доступ и адрес.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class RoomSettings
{
    [Range(2, 50, ErrorMessage = "Вместимость от 2 до 50 человек")]
    public int Capacity { get; set; }
    [Required(ErrorMessage = "Укажите тип доступа")]
    public bool? IsPrivate { get; set; }
    public string? Address { get; set; }
}

public class RoomInput : RoomSettings
{
    [Required(ErrorMessage = "Укажите название комнаты")]
    [MaxLength(50, ErrorMessage = "Название комнаты не должно превышать 50 символов")]
    public string Name { get; set; } = "";

    [MaxLength(1000, ErrorMessage = "Описание комнаты не должно превышать 1000 символов")]
    public string? Description { get; set; }
    public string Category { get; set; } = "";
    public long? PreviousMembershipId { get; set; }
}

// Пустой запрос — вход из открытого каталога. Для других способов передают одно из двух полей.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record RoomAccess(long? InvitationId, string? Url);

public record MessageInput(string Text);
public record RoomLink(string Url);
