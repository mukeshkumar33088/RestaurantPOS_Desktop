using System;
using System.Data;
using System.Windows;
using System.Windows.Input;

namespace RestaurantPOS
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            UsernameTextBox.Focus();
        }

        private void UsernameTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                PasswordBox.Focus();
            }
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AttemptLogin();
            }
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (PasswordVisibleTextBox.Text != PasswordBox.Password)
            {
                PasswordVisibleTextBox.Text = PasswordBox.Password;
            }
            UpdatePlaceholder();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                ExitButton_Click(null, null);
                e.Handled = true;
            }
        }

        private void PasswordVisibleTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (PasswordBox.Password != PasswordVisibleTextBox.Text)
            {
                PasswordBox.Password = PasswordVisibleTextBox.Text;
            }
            UpdatePlaceholder();
        }

        private void UpdatePlaceholder()
        {
            if (PasswordPlaceholder != null)
            {
                PasswordPlaceholder.Visibility = string.IsNullOrEmpty(PasswordBox.Password) ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void EyeToggle_Click(object sender, RoutedEventArgs e)
        {
            if (EyeToggle.IsChecked == true)
            {
                PasswordBox.Visibility = Visibility.Collapsed;
                PasswordVisibleTextBox.Visibility = Visibility.Visible;
                PasswordVisibleTextBox.Focus();
                PasswordVisibleTextBox.CaretIndex = PasswordVisibleTextBox.Text.Length;
            }
            else
            {
                PasswordBox.Visibility = Visibility.Visible;
                PasswordVisibleTextBox.Visibility = Visibility.Collapsed;
                PasswordBox.Focus();
                // PasswordBox doesn't have CaretIndex, but it focuses.
            }
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            AttemptLogin();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void AttemptLogin()
        {
            string username = UsernameTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ShowError("Please enter both Username and Password.");
                return;
            }

            try
            {
                string query = $"SELECT COUNT(*) FROM Login WHERE Uname = '{username}' AND passward = '{password}'";
                var dt = DatabaseHelper.ExecuteQuery(query);

                if (dt != null && dt.Rows.Count > 0 && Convert.ToInt32(dt.Rows[0][0]) > 0)
                {
                    // Login successful! Open DashboardWindow
                    DashboardWindow dashboard = new DashboardWindow();
                    dashboard.Show();
                    
                    // Close the login window
                    this.Close();
                }
                else
                {
                    ShowError("Invalid Username or Password.");
                    PasswordBox.Clear();
                    PasswordBox.Focus();
                }
            }
            catch (Exception ex)
            {
                ShowError("Database Error: " + ex.Message);
            }
        }

        private void ShowError(string message)
        {
            ErrorMessageTextBlock.Text = "❌ " + message;
            ErrorMessageTextBlock.Visibility = Visibility.Visible;
            // Clear password on error
            PasswordBox.Clear();
            PasswordBox.Focus();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Escape)
            {
                Application.Current.Shutdown();
            }
        }
    }
}
