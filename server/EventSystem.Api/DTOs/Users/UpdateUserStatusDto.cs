using System.ComponentModel.DataAnnotations;

namespace EventSystem.Api.DTOs.Users;

public class UpdateUserStatusDto
{
    [Required(ErrorMessage = "Account status is required. Allowed values: Active, Suspended.")]
    public string AccountStatus { get; set; } = string.Empty;
}

public class UpdateUserRoleDto
{
    [Required(ErrorMessage = "Role is required. Allowed values: Administrator, Organizer, Participant.")]
    public string Role { get; set; } = string.Empty;
}

public class UserFilterDto
{
    public string? Search { get; set; }
    public string? Role { get; set; }
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
