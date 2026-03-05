using System;
using System.Text;
using System.Windows;
using System.Windows.Input;

namespace RestaurantPOS
{
    public partial class ActivationWindow : Window
    {
        private readonly string _serialNo;
        private readonly string _crcCode;

        public ActivationWindow()
        {
            InitializeComponent();

            _serialNo = LicenseManager.GetSerialNumber();
            _crcCode  = LicenseManager.GetCrcCode(_serialNo);

            // Show actual values — customer WhatsApps these to admin
            SerialNoText.Text = _serialNo;          // 16-digit actual serial
            PIdText.Text      = _crcCode;           // 12-digit CRC (P Id)
            FIdText.Text      = _serialNo.Substring(0, 10); // First 10 digits as F Id
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            // X button pe click → poora software band karo
            Application.Current.Shutdown();
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Return || e.Key == Key.Enter)
                TryActivate();
        }

        private void ActivateButton_Click(object sender, RoutedEventArgs e)
        {
            TryActivate();
        }

        private void TryActivate()
        {
            string password = PasswordBox.Text.Trim();

            if (string.IsNullOrEmpty(password))
            {
                ShowError("Please enter the product key.");
                return;
            }

            if (LicenseManager.VerifyPassword(_serialNo, _crcCode, password))
            {
                // Save permanently — no expiry for Screen 1
                LicenseManager.SaveLicense(_serialNo, _crcCode, password);

                MessageBox.Show(
                    "Activation successful!\nThis software is now permanently activated on this machine.",
                    "Activated", MessageBoxButton.OK, MessageBoxImage.Information);

                // Move to Screen 2 — Date Subscription (FrmDateLckMaster)
                new DateLockWindow().Show();
                this.Close();
            }
            else
            {
                ShowError("Invalid product key. Please check and try again.");
                PasswordBox.SelectAll();
                PasswordBox.Focus();
            }
        }

        private void ShowError(string msg)
        {
            ErrorText.Text = msg;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}
