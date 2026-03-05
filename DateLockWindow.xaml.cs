using System;
using System.Windows;
using System.Windows.Input;

namespace RestaurantPOS
{
    public partial class DateLockWindow : Window
    {
        private readonly string _serialNo;
        private readonly string _crcCode;

        public DateLockWindow()
        {
            InitializeComponent();

            _serialNo = LicenseManager.GetSerialNumber();
            _crcCode  = LicenseManager.GetCrcCode(_serialNo);

            // Show numeric Serial (16-digit) and CRC (12-digit)
            // exactly like FrmDateLckMaster
            SerialNumberText.Text = _serialNo;
            CrcCodeText.Text      = _crcCode;

            PasswordBox.Focus();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            // X button pe click → poora software band karo
            Application.Current.Shutdown();
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Return || e.Key == Key.Enter)
                TryUnlock();
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            TryUnlock();
        }

        private void TryUnlock()
        {
            string password = PasswordBox.Text.Trim();

            if (string.IsNullOrEmpty(password))
            {
                ShowError("Please enter the password.");
                return;
            }

            DateTime expiryDate;
            if (LicenseManager.VerifyDatePassword(_serialNo, _crcCode, password, out expiryDate))
            {
                // Save the date license
                LicenseManager.SaveDateLicense(_serialNo, _crcCode, password, expiryDate);

                int days = (int)(expiryDate.Date - DateTime.Today).TotalDays;
                string info = days == 0
                    ? "Software unlocked until today."
                    : "Software unlocked until " + expiryDate.ToString("dd MMM yyyy") + " (" + days + " days remaining).";

                MessageBox.Show(info, "Unlocked", MessageBoxButton.OK, MessageBoxImage.Information);

                // Open the main POS login
                var login = new LoginWindow();
                login.Show();
                this.Close();
            }
            else
            {
                ShowError("Invalid password. Please check and try again.");
                PasswordBox.SelectAll();
                PasswordBox.Focus();
            }
        }

        private void ShowError(string msg)
        {
            ErrorText.Text       = msg;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}
