using DTO.Configs;
using DTO.Interfaces.Authentication;

namespace DTO.Authentication
{
    public class En_Login : En_BaseAccess, In_Login
    {

        public string? DeviceInfo { get; set; }
    }
}
