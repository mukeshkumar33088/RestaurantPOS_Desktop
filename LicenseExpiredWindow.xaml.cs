using System;
using System.Windows;

namespace RestaurantPOS
{
    public partial class LicenseExpiredWindow : Window
    {
        private readonly LicenseStatus _status;

        public LicenseExpiredWindow(LicenseStatus status)
        {
            InitializeComponent();
            _status = status;
            SetMessage(status);
        }

        private void SetMessage(LicenseStatus status)
        {
            switch (status)
            {
                case LicenseStatus.Expired:
                    SubtitleText.Text = "Your software license has expired.\nPlease renew to continue.";
                    break;
                case LicenseStatus.MachineChanged:
                    SubtitleText.Text = "Software location has changed.\nReactivation required.";
                    break;
                case LicenseStatus.Invalid:
                    SubtitleText.Text = "License file is corrupted or tampered.\nPlease contact company.";
                    break;
                default:
                    SubtitleText.Text = "Software is not activated.\nPlease enter a valid product key.";
                    break;
            }
        }

        private void ReactivateButton_Click(object sender, RoutedEventArgs e)
        {
            // Clear old license and show activation screen
            LicenseManager.ClearLicense();
            var activation = new ActivationWindow();
            activation.Show();
            this.Close();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}
