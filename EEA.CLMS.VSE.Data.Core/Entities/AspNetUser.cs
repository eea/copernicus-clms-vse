using EEA.CLMS.VSE.Core;
using Microsoft.AspNetCore.Identity;

namespace EEA.CLMS.VSE.Data.Core.Entities;

public class AspNetUser : IdentityUser
{
    public bool IsActive { get; set; } = true;
    public string? Name { get; set; }
    public DateTime? LastLogin { get; set; }
}
