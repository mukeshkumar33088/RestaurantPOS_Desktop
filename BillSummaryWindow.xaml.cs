using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

namespace RestaurantPOS
{
    public partial class BillSummaryWindow : Window
    {
        public BillSummaryWindow(string tableNo, ObservableCollection<CartItem> items)
        {
            InitializeComponent();
            HeaderTextBlock.Text = $"BILL SUMMARY - TABLE {tableNo}";
            
            SummaryDataGrid.ItemsSource = items;

            decimal total = 0;
            foreach (var item in items)
            {
                if (decimal.TryParse(item.AMT, out decimal amt))
                {
                    total += amt;
                }
            }
            GrandTotalTextBlock.Text = total.ToString("0.00");
        }

        private void YesButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = true;
            this.Close();
        }

        private void NoButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                YesButton_Click(null, null);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                NoButton_Click(null, null);
                e.Handled = true;
            }
        }
    }
}
