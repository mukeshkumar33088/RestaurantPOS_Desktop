using System;
using System.Windows;
using System.Windows.Input;

namespace RestaurantPOS
{
    public partial class DashboardWindow : Window
    {
        public DashboardWindow()
        {
            InitializeComponent();
        }

        private void SaleBill_Click(object sender, RoutedEventArgs e)
        {
            DateSelectionWindow dateWindow = new DateSelectionWindow();
            if (dateWindow.ShowDialog() == true)
            {
                // Open the Billing Screen (MainWindow) with the selected date
                MainWindow billingScreen = new MainWindow(dateWindow.SelectedBusinessDate);
                billingScreen.Show();
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                if (Keyboard.Modifiers == ModifierKeys.Shift)
                {
                    // Forward -> Go to Sale Dashboard
                    SaleBill_Click(null, null);
                    e.Handled = true;
                }
                else
                {
                    // Back -> Logout
                    Logout_Click(null, null);
                    e.Handled = true;
                }
            }
            else if (e.Key == Key.Enter)
            {
                // Enter -> Go to Sale Dashboard (Default Action)
                SaleBill_Click(null, null);
                e.Handled = true;
            }
        }
    }
}
