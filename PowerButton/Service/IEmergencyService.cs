using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PowerButton.Service
{
    public interface IEmergencyService
    {
        void StartEmergency();
        void StopEmergency();
        bool IsRunning { get; }
    }

}
