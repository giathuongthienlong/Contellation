using DTO.Interfaces.Base;

namespace DTO.Interfaces.SharedManager
{
    public interface In_ShipLine : In_Base
    {
        public string ShipNo { get; set; }

        public string DisplayName { get; set; }

        public string DisplayNameEN { get; set; }

        public string Description { get; set; }
    }
}
