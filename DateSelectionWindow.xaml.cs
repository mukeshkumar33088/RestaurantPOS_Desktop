using System;
using System.Windows;
using System.Windows.Input;

namespace RestaurantPOS
{
    public partial class DateSelectionWindow : Window
    {
        public DateTime SelectedBusinessDate { get; private set; }

        public DateSelectionWindow()
        {
            InitializeComponent();
            BusinessDatePicker.SelectedDate = DateTime.Now; // Default to system date
            BusinessDatePicker.Focus();
        }

        private void Confirm_Click(object sender, RoutedEventArgs e)
        {
            ConfirmSelection();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                ConfirmSelection();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                this.DialogResult = false;
                this.Close();
                e.Handled = true;
            }
        }

        private void DatePicker_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Allow Enter directly on the DatePicker to submit
            if (e.Key == Key.Enter)
            {
                ConfirmSelection();
                e.Handled = true;
            }
        }

        private void ConfirmSelection()
        {
            if (BusinessDatePicker.SelectedDate.HasValue)
            {
                SelectedBusinessDate = BusinessDatePicker.SelectedDate.Value;
                this.DialogResult = true; // Returns true to the caller
                this.Close();
            }
            else
            {
                MessageBox.Show("Please select a valid date.");
            }
        }
    }
}
