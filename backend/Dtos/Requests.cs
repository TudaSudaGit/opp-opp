using System.ComponentModel.DataAnnotations;
using bugtracker.Enums;

namespace bugtracker.Dtos;

public sealed class CreateSoftwareRequest
{
    [Required, StringLength(200)]
    public string Name { get; init; } = string.Empty;

    [Required, StringLength(2000)]
    public string Description { get; init; } = string.Empty;

    [Required, StringLength(50)]
    public string CurrentVersion { get; init; } = string.Empty;

    [Required, Url]
    public string RepositoryUrl { get; init; } = string.Empty;
}
public sealed class CreateTicketRequest
{
    [Range(1, int.MaxValue)]
    public required int SoftwareId { get; init; }

    [Required, StringLength(200)]
    public string Title { get; init; } = string.Empty;

    [Required, StringLength(4000)]
    public string Description { get; init; } = string.Empty;

    [Required, StringLength(4000)]
    public string StepsToReproduce { get; init; } = string.Empty;

    [EnumDataType(typeof(Priority))]
    public required Priority Priority { get; init; }
}

public sealed class AssignTicketRequest
{
    [Range(1, int.MaxValue)]
    public required int AssigneeId { get; init; }

    public required DateTime Deadline { get; init; }

    [Required, StringLength(1800)]
    public string Justification { get; init; } = string.Empty;

    [EnumDataType(typeof(Priority))]
    public Priority? Priority { get; init; }
}

public sealed class ChangePriorityRequest
{
    [EnumDataType(typeof(Priority))]
    public required Priority Priority { get; init; }
}

public sealed class SubmitForReviewRequest
{
    [Required, Url, StringLength(500)]
    public string CommitOrMergeRequestUrl { get; init; } = string.Empty;

    [StringLength(1800)]
    public string? Comment { get; init; }
}

public sealed class ReturnToDevelopmentRequest
{
    [Required, StringLength(1800)]
    public string Reason { get; init; } = string.Empty;
}

public sealed class CloseTicketRequest
{
    [Required, StringLength(50)]
    public string ReleaseVersion { get; init; } = string.Empty;
}

public sealed class RegisterRequest : IValidatableObject
{
    [Required(ErrorMessage = "Укажите имя и фамилию.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Имя и фамилия: от 3 до 100 символов.")]
    [RegularExpression(
        @"^\s*\p{L}+(?:[-'’]\p{L}+)*(?:\s+\p{L}+(?:[-'’]\p{L}+)*)+\s*$",
        ErrorMessage = "Укажите имя и фамилию через пробел: только буквы, допускаются дефис и апостроф.")]
    public string Name { get; init; } = string.Empty;

    [Required]
    [EnumDataType(typeof(Role))]
    public Role? Role { get; init; }

    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Role is not (Enums.Role.Tester or Enums.Role.Developer or Enums.Role.TeamLead))
        {
            yield return new ValidationResult(
                "Подать заявку можно на роль тестировщика, разработчика или тимлида.",
                [nameof(Role)]);
        }
    }
}

public sealed class LoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}
