using Contellation.General;
using DTO.Interfaces.Base;

namespace DTO.Entties.Base
{
    public abstract class En_Base : OnChanged, In_Base
    {

        private DateTime? _CreateTime = default(DateTime?);
        public DateTime? CreateTime
        {
            get { return _CreateTime; }
            set { _CreateTime = value; OnPropertyChanged(nameof(CreateTime)); }
        }

        private bool _IsDelete = false;
        public bool IsDelete
        {
            get { return _IsDelete; }
            set { _IsDelete = value; OnPropertyChanged(nameof(IsDelete)); }
        }

    }
}

