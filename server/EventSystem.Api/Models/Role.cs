using EventSystem.Api.Helpers;

namespace EventSystem.Api.Models;

public class Role
{
    public int RoleId { get; set; }
    public RoleName RoleName { get; set; }

    public ICollection<User> Users { get; set; } = new List<User>();
}
