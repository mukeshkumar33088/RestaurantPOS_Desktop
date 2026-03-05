using System;
using System.Collections.Generic;
using System.Data;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace RestaurantPOS
{
    public partial class PrinterSetupWindow : Window
    {
        // ID=1 => KOT/Kitchen, ID=2 => Bill
        private List<string> _installedPrinters = new List<string>();

        public PrinterSetupWindow()
        {
            InitializeComponent();
            LoadInstalledPrinters();
            LoadCurrentSettings();
        }

        private void LoadInstalledPrinters()
        {
            _installedPrinters.Clear();
            try
            {
                using (var server = new PrintServer())
                {
                    foreach (PrintQueue pq in server.GetPrintQueues())
                    {
                        _installedPrinters.Add(pq.FullName);
                    }
                }
            }
            catch { }

            // Always add a "None" option
            _installedPrinters.Insert(0, "(None)");

            KotPrinterCombo.ItemsSource = null;
            KotPrinterCombo.ItemsSource = _installedPrinters;

            BillPrinterCombo.ItemsSource = null;
            BillPrinterCombo.ItemsSource = _installedPrinters;
        }

        private void LoadCurrentSettings()
        {
            try
            {
                var dt = DatabaseHelper.ExecuteQuery("SELECT ID, PATH FROM PRINTERSETUP");
                foreach (DataRow row in dt.Rows)
                {
                    int id = Convert.ToInt32(row["ID"]);
                    string path = row["PATH"].ToString();

                    if (id == 1)
                    {
                        KotPrinterCombo.SelectedItem = _installedPrinters.Contains(path) ? path : "(None)";
                    }
                    else if (id == 2)
                    {
                        BillPrinterCombo.SelectedItem = _installedPrinters.Contains(path) ? path : "(None)";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading printer settings: " + ex.Message);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string kotPrinter = KotPrinterCombo.SelectedItem?.ToString() ?? "(None)";
                string billPrinter = BillPrinterCombo.SelectedItem?.ToString() ?? "(None)";

                // Upsert for ID=1 (KOT)
                UpsertPrinter(1, kotPrinter == "(None)" ? "" : kotPrinter);
                // Upsert for ID=2 (Bill)
                UpsertPrinter(2, billPrinter == "(None)" ? "" : billPrinter);

                MessageBox.Show("Printer settings saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving settings: " + ex.Message);
            }
        }

        private void UpsertPrinter(int id, string printerPath)
        {
            // Check if exists
            var dt = DatabaseHelper.ExecuteQuery($"SELECT COUNT(*) FROM PRINTERSETUP WHERE ID={id}");
            int count = 0;
            if (dt != null && dt.Rows.Count > 0)
                count = Convert.ToInt32(dt.Rows[0][0]);

            if (count > 0)
                DatabaseHelper.ExecuteNonQuery($"UPDATE PRINTERSETUP SET PATH='{printerPath}' WHERE ID={id}");
            else
                DatabaseHelper.ExecuteNonQuery($"INSERT INTO PRINTERSETUP (ID, PATH) VALUES ({id}, '{printerPath}')");
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
