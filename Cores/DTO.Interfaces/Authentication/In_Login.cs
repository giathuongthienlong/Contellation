using System.ComponentModel.DataAnnotations;

namespace DTO.Interfaces.Authentication
{
    public interface In_Login : In_BaseAccess
    {
        [StringLength(200)]
        string? DeviceInfo { get; set; }
    }
}
