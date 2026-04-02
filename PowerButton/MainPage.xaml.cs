using PowerButton.Service;

namespace PowerButton
{
    public partial class MainPage : ContentPage
    {


        int count = 0;
        private readonly IEmergencyService _emergencyService;


        public MainPage(IEmergencyService emergencyService)
        {
            InitializeComponent();
            _emergencyService = emergencyService;
        }

       
        private void OnForegroundClicked(object? sender, EventArgs e)
        {
            _emergencyService.StartEmergency();

        }

        private void OnStopForegroundClicked(object? sender, EventArgs e)
        {
            _emergencyService.StopEmergency();

        }

    }
}
