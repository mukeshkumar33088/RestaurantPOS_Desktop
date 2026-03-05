using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Collections.ObjectModel;
using System.Windows.Threading;

namespace RestaurantPOS
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>

    public partial class MainWindow : Window
    {
        public ObservableCollection<MenuItemPOS> MenuItemsPOS { get; set; }
        public ObservableCollection<CartItem> CartItems { get; set; }
        public ObservableCollection<TableItem> TableItems { get; set; }
        public ObservableCollection<WaiterItem> Waiters { get; set; }
        private DateTime _businessDate;
        private int _currentKotNo = 0;  // KOTNO of the table currently in payment mode

        public MainWindow(DateTime? businessDate = null)
        {
            _businessDate = businessDate ?? DateTime.Now;
            InitializeComponent();
            
            LoadMenu();
            LoadCart();
            LoadTables();
            LoadWaiters();

            DataContext = this;
            this.Loaded += MainWindow_Loaded;
            
            StartLiveClock();
        }

        private void StartLiveClock()
        {
            DispatcherTimer timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += Timer_Tick;
            timer.Start();

            // Fire once immediately
            Timer_Tick(null, null);
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;
            // Display: DD-MM-YYYY HH:mm:ss combining selected Date with current Time
            DateTime liveDateTime = new DateTime(_businessDate.Year, _businessDate.Month, _businessDate.Day, now.Hour, now.Minute, now.Second);
            DateTimeLabel.Text = liveDateTime.ToString("dd-MM-yyyy HH:mm:ss");
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            TableTextBox.Focus();
            TableTextBox.SelectAll();
        }

        private void LoadMenu()
        {
            MenuItemsPOS = new ObservableCollection<MenuItemPOS>();
            try
            {
                var dt = DatabaseHelper.ExecuteQuery("SELECT code, IT_CODE, BRAND, unit, packing, salerate FROM [item] ORDER BY BRAND");
                foreach (DataRow row in dt.Rows)
                {
                    MenuItemsPOS.Add(new MenuItemPOS 
                    { 
                        Code = row["code"].ToString(),
                        ITCode = row["IT_CODE"].ToString(),
                        Brand = row["BRAND"].ToString(), 
                        Unit = row["unit"].ToString(), 
                        Packing = row["packing"].ToString(), 
                        Rate = row["salerate"].ToString() 
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading menu: " + ex.Message);
            }
        }

        private void LoadWaiters()
        {
            Waiters = new ObservableCollection<WaiterItem>();
            try
            {
                var dt = DatabaseHelper.ExecuteQuery("SELECT name FROM Waiter ORDER BY name");
                foreach (DataRow row in dt.Rows)
                {
                    Waiters.Add(new WaiterItem { Name = row["name"].ToString() });
                }
                
                if (Waiters.Count > 0)
                {
                    WaiterComboBox.SelectedIndex = 0;
                }
            }
            catch (Exception)
            {
                // Optionally handle exception
            }
        }

        private void LoadCart()
        {
            if (CartItems == null)
            {
                CartItems = new ObservableCollection<CartItem>();
                // Hook: recalculate Grand Total whenever CartItems changes
                CartItems.CollectionChanged += (s, e) => UpdateGrandTotal();
            }
            else
            {
                CartItems.Clear();
            }
            UpdateGrandTotal();
        }

        /// <summary>Recalculates Grand Total from all CartItems and updates the UI TextBlock.</summary>
        private void UpdateGrandTotal()
        {
            if (GrandTotalTextBlock == null || CartItems == null) return;
            decimal total = 0;
            foreach (var item in CartItems)
            {
                decimal.TryParse(item.AMT, out decimal amt);
                total += amt;
            }
            GrandTotalTextBlock.Text = total.ToString("0.00");
        }

        private void LoadTables()
        {
            if (TableItems == null)
            {
                TableItems = new ObservableCollection<TableItem>();
                if (TablesItemsControl != null)
                {
                    TablesItemsControl.ItemsSource = TableItems;
                }
            }
            else
            {
                TableItems.Clear();
            }

            try
            {
                Dictionary<string, bool> tableStatuses = new Dictionary<string, bool>();

                // 1. Active KOTs: tables in KOT table (dark card)
                var dtKot = DatabaseHelper.ExecuteQuery("SELECT DISTINCT TABLE_NO FROM KOTDETAIL");
                if (dtKot != null)
                {
                    foreach (DataRow row in dtKot.Rows)
                    {
                        string tNo = row["TABLE_NO"].ToString();
                        if (!string.IsNullOrEmpty(tNo))
                            tableStatuses[tNo] = false; // IsOccupied=true, IsPrinted=false → dark card
                    }
                }

                // 2. Bill printed (F1 done): in KOTFINAL but payment pending (red card)
                var dtFinal = DatabaseHelper.ExecuteQuery("SELECT DISTINCT TABLE_NO FROM KOTFINAL");
                if (dtFinal != null)
                {
                    foreach (DataRow row in dtFinal.Rows)
                    {
                        string tNo = row["TABLE_NO"].ToString();
                        if (!string.IsNullOrEmpty(tNo))
                            tableStatuses[tNo] = true; // IsPrinted=true → red card
                    }
                }

                foreach (var kvp in tableStatuses)
                    TableItems.Add(new TableItem { TableNo = kvp.Key, IsOccupied = true, IsPrinted = kvp.Value });
            }
            catch { }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (MenuItemsPOS == null) return;
            
            var view = CollectionViewSource.GetDefaultView(MenuItemsPOS);
            if (sender is TextBox textBox)
            {
                string filterText = textBox.Text.ToLower().Trim();
                if (string.IsNullOrWhiteSpace(filterText))
                {
                    view.Filter = null;
                }
                else
                {
                    view.Filter = item =>
                    {
                        if (item is MenuItemPOS menuItem)
                        {
                            // Match by IT_CODE shortcode, code, OR brand name
                            return menuItem.ITCode?.ToLower().Contains(filterText) == true
                                || menuItem.Code?.ToLower().Contains(filterText) == true
                                || menuItem.Brand?.ToLower().Contains(filterText) == true;
                        }
                        return false;
                    };
                }
            }
        }

        private void SearchTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Down)
            {
                if (MenuItemsGrid.Items.Count > 0)
                {
                    MenuItemsGrid.Focus();
                    if (MenuItemsGrid.SelectedIndex < 0)
                    {
                        MenuItemsGrid.SelectedIndex = 0;
                    }
                    
                    var row = (DataGridRow)MenuItemsGrid.ItemContainerGenerator.ContainerFromIndex(MenuItemsGrid.SelectedIndex);
                    if (row != null)
                    {
                        row.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                    }
                    e.Handled = true;
                }
            }
            else if (e.Key == Key.Enter)
            {
                if (MenuItemsGrid.Items.Count > 0)
                {
                    MenuItemsGrid.SelectedIndex = 0;
                    var selectedItem = MenuItemsGrid.SelectedItem as MenuItemPOS;
                    if (selectedItem != null)
                    {
                        RateTextBox.Text = selectedItem.Rate;
                        QtyTextBox.Focus();
                        QtyTextBox.SelectAll();
                    }
                    e.Handled = true;
                }
            }
        }

        private void MenuItemsGrid_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                var selectedItem = MenuItemsGrid.SelectedItem as MenuItemPOS;
                if (selectedItem != null)
                {
                    RateTextBox.Text = selectedItem.Rate;
                    QtyTextBox.Focus();
                    QtyTextBox.SelectAll();
                }
                e.Handled = true;
            }
            else if (e.Key == Key.Up && MenuItemsGrid.SelectedIndex == 0)
            {
                SearchTextBox.Focus();
                e.Handled = true;
            }
        }

        private void QtyTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                RateTextBox.Focus();
                RateTextBox.SelectAll();
                e.Handled = true;
            }
        }

        private void RateTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                var selectedItem = MenuItemsGrid.SelectedItem as MenuItemPOS;
                if (selectedItem != null)
                {
                    AddItemToCart(selectedItem);
                }
                e.Handled = true;
            }
        }

        private void AddItemToCart(MenuItemPOS item)
        {
            int nextSr = CartItems.Count + 1;

            int qty = 1;
            int.TryParse(QtyTextBox.Text, out qty);
            if (qty <= 0) qty = 1;

            decimal rate = 0;
            decimal.TryParse(RateTextBox.Text, out rate);
            decimal amt = qty * rate;

            CartItems.Add(new CartItem
            {
                SR    = nextSr.ToString(),
                ITEM  = item.Brand,
                QTY   = qty.ToString(),
                RATE  = rate.ToString("0.00"),
                AMT   = amt.ToString("0.00")
            });
            // Grand Total auto-recalculates via CollectionChanged → UpdateGrandTotal()

            SearchTextBox.Text = "";
            QtyTextBox.Text    = "1";
            RateTextBox.Text   = "0.00";
            SearchTextBox.Focus();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F4)
            {
                SaveKOT();
                e.Handled = true;
            }
            else if (e.Key == Key.F1)
            {
                PrintBillSummary();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                // Esc -> Close MainWindow and return to Dashboard
                this.Close();
                e.Handled = true;
            }
        }

        private void F4Button_Click(object sender, RoutedEventArgs e)
        {
            SaveKOT();
        }

        private void F1Button_Click(object sender, RoutedEventArgs e)
        {
            PrintBillSummary();
        }

        /// <summary>
        /// F1: Show bill summary popup, then on confirm → delete from KOT, insert into KOTFINAL.
        /// KOTDETAIL stays so payment mode can reload items.
        /// </summary>
        private void PrintBillSummary()
        {
            string tableNo = TableTextBox.Text.Trim();
            if (string.IsNullOrEmpty(tableNo))
            {
                MessageBox.Show("Please enter a Table Number first.");
                return;
            }

            // If cart is empty, try loading from DB (KOTDETAIL)
            if (CartItems.Count == 0)
                LoadKOT(tableNo);

            if (CartItems.Count == 0)
            {
                MessageBox.Show($"Table {tableNo} has no items.");
                return;
            }

            BillSummaryWindow summaryWindow = new BillSummaryWindow(tableNo, CartItems);
            if (summaryWindow.ShowDialog() == true)
                SaveFinalBill(tableNo);
        }

        /// <summary>
        /// Called after F1 confirmed in BillSummaryWindow.
        /// - Gets KOTNO from KOT table for this table.
        /// - Deletes from KOT only (KOTDETAIL stays).
        /// - Inserts header row into KOTFINAL.
        /// - Switches UI to payment mode.
        /// </summary>
        private void SaveFinalBill(string tableNo)
        {
            string waiterName    = WaiterComboBox.SelectedValue?.ToString() ?? "";
            string currentDate   = _businessDate.ToString("dd/MMM/yyyy");

            decimal total = 0;
            foreach (var ci in CartItems)
            {
                decimal.TryParse(ci.AMT, out decimal a);
                total += a;
            }

            try
            {
                // Get KOTNO for this table from KOT table
                var dtKot = DatabaseHelper.ExecuteQuery(
                    $"SELECT TOP 1 BILLNO FROM KOT WHERE TABLE_NO = '{tableNo}'");

                int kotNo = 0;
                if (dtKot != null && dtKot.Rows.Count > 0 && dtKot.Rows[0]["BILLNO"] != DBNull.Value)
                    kotNo = Convert.ToInt32(dtKot.Rows[0]["BILLNO"]);

                if (kotNo == 0)
                {
                    // KOT may have already been cleared; generate new KOTNO from KOTDETAIL
                    var dtKd = DatabaseHelper.ExecuteQuery(
                        $"SELECT TOP 1 KOTNO FROM KOTDETAIL WHERE TABLE_NO = '{tableNo}'");
                    if (dtKd != null && dtKd.Rows.Count > 0 && dtKd.Rows[0]["KOTNO"] != DBNull.Value)
                        kotNo = Convert.ToInt32(dtKd.Rows[0]["KOTNO"]);
                }

                if (kotNo == 0)
                {
                    MessageBox.Show("KOT not found for this table. Please press F4 first.",
                        "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 1. Delete from KOT (header) only — KOTDETAIL stays
                DatabaseHelper.ExecuteNonQuery($"DELETE FROM KOT WHERE TABLE_NO = '{tableNo}'");

                // 2. Insert into KOTFINAL
                // Get next DAYKOT counter
                var dtMax = DatabaseHelper.ExecuteQuery("SELECT MAX(DAYKOT) FROM KOTFINAL");
                int dayKot = 1;
                if (dtMax != null && dtMax.Rows.Count > 0 && dtMax.Rows[0][0] != DBNull.Value)
                    dayKot = Convert.ToInt32(dtMax.Rows[0][0]) + 1;

                DatabaseHelper.ExecuteNonQuery(
                    $"INSERT INTO KOTFINAL (KOTNO, TABLE_NO, TOTAL, [DATE], WAITER, DAYKOT) " +
                    $"VALUES ({kotNo}, '{tableNo}', {total}, '{currentDate}', '{waiterName}', {dayKot})");

                _currentKotNo = kotNo;

                // 3. Switch UI to payment mode
                SetUIState(true);
                PaymentTotalTextBlock.Text = total.ToString("0.00");
                CashTextBox.Text = "";
                CalculateBalance();
                CashTextBox.Focus();

                // 4. Refresh table cards
                LoadTables();

                MessageBox.Show($"Bill finalised for Table {tableNo}. Total: {total:0.00}",
                    "Bill Printed", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving final bill: " + ex.Message,
                    "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TableTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string tableNo = TableTextBox.Text.Trim();
                if (!string.IsNullOrEmpty(tableNo))
                {
                    LoadKOT(tableNo);
                    WaiterComboBox.Focus();
                }
                e.Handled = true;
            }
        }

        private void WaiterComboBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                SearchTextBox.Focus();
                e.Handled = true;
            }
        }

        /// <summary>
        /// F4: Save cart to KOT (header per item) + KOTDETAIL (detail rows).
        /// Generates a new KOTNO = MAX(KOTNO)+1 across both tables.
        /// </summary>
        private void SaveKOT()
        {
            string tableNo = TableTextBox.Text.Trim();
            if (string.IsNullOrEmpty(tableNo))
            {
                MessageBox.Show("Please enter a Table Number first.");
                return;
            }
            if (CartItems.Count == 0)
            {
                MessageBox.Show("No items in the cart to save.");
                return;
            }

            string waiterName  = WaiterComboBox.SelectedValue?.ToString() ?? "";
            string currentDate = _businessDate.ToString("dd/MMM/yyyy");

            try
            {
                // --- Generate new KOTNO ---
                var dtMaxKot = DatabaseHelper.ExecuteQuery("SELECT MAX(BILLNO) FROM KOT");
                var dtMaxKd  = DatabaseHelper.ExecuteQuery("SELECT MAX(KOTNO) FROM KOTDETAIL");
                int maxKot   = (dtMaxKot?.Rows.Count > 0 && dtMaxKot.Rows[0][0] != DBNull.Value)
                                   ? Convert.ToInt32(dtMaxKot.Rows[0][0]) : 0;
                int maxKd    = (dtMaxKd?.Rows.Count > 0  && dtMaxKd.Rows[0][0]  != DBNull.Value)
                                   ? Convert.ToInt32(dtMaxKd.Rows[0][0])  : 0;
                int newKotNo = Math.Max(maxKot, maxKd) + 1;

                // --- Clear existing KOT rows for this table (re-save) ---
                DatabaseHelper.ExecuteNonQuery($"DELETE FROM KOT WHERE TABLE_NO = '{tableNo}'");
                DatabaseHelper.ExecuteNonQuery($"DELETE FROM KOTDETAIL WHERE TABLE_NO = '{tableNo}'");

                // --- Insert each item into KOT and KOTDETAIL ---
                foreach (var item in CartItems)
                {
                    // KOT: one row per item (header-like, stores BILLNO = KOTNO)
                    DatabaseHelper.ExecuteNonQuery(
                        $"INSERT INTO KOT (BILLNO, TABLE_NO, SRNO, ITEM, QTY, RATE, AMT) " +
                        $"VALUES ({newKotNo}, '{tableNo}', {item.SR}, '{item.ITEM}', {item.QTY}, {item.RATE}, {item.AMT})");

                    // KOTDETAIL: detail rows with date + waiter
                    DatabaseHelper.ExecuteNonQuery(
                        $"INSERT INTO KOTDETAIL (KOTNO, TABLE_NO, SRNO, ITEM, QTY, RATE, AMT, [DATE], WAITER) " +
                        $"VALUES ({newKotNo}, '{tableNo}', {item.SR}, '{item.ITEM}', {item.QTY}, {item.RATE}, {item.AMT}, '{currentDate}', '{waiterName}')");
                }

                MessageBox.Show($"KOT Saved! Table: {tableNo}  KOT No: {newKotNo}",
                    "KOT Saved", MessageBoxButton.OK, MessageBoxImage.Information);

                // Print to kitchen printer
                PrintKOT(tableNo, waiterName, CartItems);

                CartItems.Clear();
                LoadTables();
                TableTextBox.Focus();
                TableTextBox.SelectAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving KOT: " + ex.Message,
                    "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PrintKOT(string tableNo, string waiterName, System.Collections.ObjectModel.ObservableCollection<CartItem> items)
        {
            try
            {
                // Get KOT printer from PRINTERSETUP WHERE ID=1
                var dtPrinter = DatabaseHelper.ExecuteQuery("SELECT PATH FROM PRINTERSETUP WHERE ID=1");
                if (dtPrinter == null || dtPrinter.Rows.Count == 0) return;

                string printerName = dtPrinter.Rows[0]["PATH"].ToString();
                if (string.IsNullOrWhiteSpace(printerName)) return;

                // Build KOT Receipt
                FlowDocument doc = new FlowDocument();
                doc.PageWidth = 250; // narrow thermal paper width
                doc.PagePadding = new Thickness(10);
                doc.Blocks.Add(new Paragraph(new Run("*** KOT ***")) { FontSize = 16, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center });
                doc.Blocks.Add(new Paragraph(new Run($"Table: {tableNo}   Waiter: {waiterName}")) { FontSize = 12, TextAlignment = TextAlignment.Center });
                doc.Blocks.Add(new Paragraph(new Run(DateTime.Now.ToString("dd-MMM-yyyy HH:mm:ss"))) { FontSize = 11, TextAlignment = TextAlignment.Center });
                doc.Blocks.Add(new Paragraph(new Run(new string('-', 30))) { TextAlignment = TextAlignment.Center });

                foreach (var item in items)
                {
                    doc.Blocks.Add(new Paragraph(new Run($"{item.QTY} x  {item.ITEM}"))
                    {
                        FontFamily = new FontFamily("Consolas"),
                        FontSize = 13,
                        FontWeight = FontWeights.Bold,
                        Margin = new Thickness(0, 2, 0, 0)
                    });
                }

                doc.Blocks.Add(new Paragraph(new Run(new string('-', 30))) { TextAlignment = TextAlignment.Center });

                PrintDialog printDlg = new PrintDialog();
                // Find the specific printer queue
                bool printerFound = false;
                try
                {
                    using (var server = new System.Printing.PrintServer())
                    {
                        foreach (System.Printing.PrintQueue pq in server.GetPrintQueues())
                        {
                            if (pq.FullName.Equals(printerName, StringComparison.OrdinalIgnoreCase))
                            {
                                printDlg.PrintQueue = pq;
                                printerFound = true;
                                break;
                            }
                        }
                    }
                }
                catch { }

                if (!printerFound)
                {
                    MessageBox.Show($"KOT Printer '{printerName}' not found. Please check Printer Setup.", "Printer Not Found", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                IDocumentPaginatorSource idpSource = doc;
                printDlg.PrintDocument(idpSource.DocumentPaginator, "KOT Print");
            }
            catch (Exception ex)
            {
                MessageBox.Show("KOT Print Error: " + ex.Message, "Print Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void PrinterSetupMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var win = new PrinterSetupWindow();
            win.Owner = this;
            win.ShowDialog();
        }

        /// <summary>
        /// Recall: load table data.
        /// Priority: KOTDETAIL (active KOT) → KOTFINAL+KOTDETAIL (payment mode) → free table.
        /// </summary>
        private void LoadKOT(string tableNo)
        {
            CartItems.Clear();
            _currentKotNo = 0;
            try
            {
                // ── 1. Check KOTDETAIL for active KOT ────────────────────────────────
                var dtKd = DatabaseHelper.ExecuteQuery(
                    $"SELECT SRNO, ITEM, QTY, RATE, AMT, WAITER FROM KOTDETAIL " +
                    $"WHERE TABLE_NO = '{tableNo}' ORDER BY SRNO");

                if (dtKd != null && dtKd.Rows.Count > 0)
                {
                    // Active KOT — check if it's NOT yet in KOTFINAL
                    var dtKf = DatabaseHelper.ExecuteQuery(
                        $"SELECT KOTNO, TOTAL, WAITER FROM KOTFINAL WHERE TABLE_NO = '{tableNo}'");

                    if (dtKf == null || dtKf.Rows.Count == 0)
                    {
                        // Normal active KOT (dark card)
                        SetUIState(false);
                        foreach (DataRow row in dtKd.Rows)
                        {
                            CartItems.Add(new CartItem
                            {
                                SR   = row["SRNO"].ToString(),
                                ITEM = row["ITEM"].ToString(),
                                QTY  = row["QTY"].ToString(),
                                RATE = Convert.ToDecimal(row["RATE"]).ToString("0.00"),
                                AMT  = Convert.ToDecimal(row["AMT"]).ToString("0.00")
                            });
                        }
                        string w = dtKd.Rows[0]["WAITER"].ToString();
                        if (!string.IsNullOrEmpty(w)) WaiterComboBox.SelectedValue = w;
                        UpdateGrandTotal();
                        return;
                    }
                    else
                    {
                        // KOTDETAIL exists AND KOTFINAL exists → bill printed, payment pending (red card)
                        SetUIState(true);
                        _currentKotNo = Convert.ToInt32(dtKf.Rows[0]["KOTNO"]);
                        decimal total = Convert.ToDecimal(dtKf.Rows[0]["TOTAL"]);
                        string w      = dtKf.Rows[0]["WAITER"].ToString();
                        if (!string.IsNullOrEmpty(w)) WaiterComboBox.SelectedValue = w;

                        // Load items from KOTDETAIL for display
                        foreach (DataRow row in dtKd.Rows)
                        {
                            CartItems.Add(new CartItem
                            {
                                SR   = row["SRNO"].ToString(),
                                ITEM = row["ITEM"].ToString(),
                                QTY  = row["QTY"].ToString(),
                                RATE = Convert.ToDecimal(row["RATE"]).ToString("0.00"),
                                AMT  = Convert.ToDecimal(row["AMT"]).ToString("0.00")
                            });
                        }

                        PaymentTotalTextBlock.Text = total.ToString("0.00");
                        CashTextBox.Text = "";
                        CalculateBalance();
                        CashTextBox.Focus();
                        CashTextBox.SelectAll();
                        return;
                    }
                }

                // ── 2. No KOTDETAIL → check KOTFINAL alone (edge case) ───────────────
                var dtKfOnly = DatabaseHelper.ExecuteQuery(
                    $"SELECT KOTNO, TOTAL, WAITER FROM KOTFINAL WHERE TABLE_NO = '{tableNo}'");
                if (dtKfOnly != null && dtKfOnly.Rows.Count > 0)
                {
                    SetUIState(true);
                    _currentKotNo = Convert.ToInt32(dtKfOnly.Rows[0]["KOTNO"]);
                    decimal total = Convert.ToDecimal(dtKfOnly.Rows[0]["TOTAL"]);
                    string w      = dtKfOnly.Rows[0]["WAITER"].ToString();
                    if (!string.IsNullOrEmpty(w)) WaiterComboBox.SelectedValue = w;
                    PaymentTotalTextBlock.Text = total.ToString("0.00");
                    CashTextBox.Text = "";
                    CalculateBalance();
                    CashTextBox.Focus();
                    return;
                }

                // ── 3. Free / new table ──────────────────────────────────────────────
                SetUIState(false);
                WaiterComboBox.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading table data: " + ex.Message,
                    "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SetUIState(bool isPaymentMode)
        {
            if (isPaymentMode)
            {
                // Payment mode: subtle red tint indicator on header
                TopHeaderBorder.Background = new SolidColorBrush(Color.FromRgb(255, 235, 235));
                NormalTotalPanel.Visibility = Visibility.Collapsed;
                PaymentPanel.Visibility = Visibility.Visible;
            }
            else
            {
                // Normal mode: clean white header
                TopHeaderBorder.Background = Brushes.White;
                NormalTotalPanel.Visibility = Visibility.Visible;
                PaymentPanel.Visibility = Visibility.Collapsed;
                SChargeTextBox.Text = "0";
                DiscountTextBox.Text = "0";
                CashTextBox.Text = "0";
                PaymentTotalTextBlock.Text = "0";
                BalanceTextBlock.Text = "0";
            }
        }

        private void CashTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            CalculateBalance();
        }

        private void CalculateBalance()
        {
            if (PaymentTotalTextBlock == null || CashTextBox == null || BalanceTextBlock == null)
                return;

            decimal.TryParse(PaymentTotalTextBlock.Text, out decimal total);
            decimal.TryParse(CashTextBox.Text, out decimal cash);
            // In POS, if balance is positive, customer owes. If negative, it's change to give back.
            BalanceTextBlock.Text = (total - cash).ToString("0.00");
        }

        private void CashTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                FinalizePayment();
                e.Handled = true;
            }
        }
        
        /// <summary>
        /// Payment success: 
        ///   1. Copy KOTFINAL → KOTFINAL_DAYEND
        ///   2. Copy KOTDETAIL → KOTDETAIL_DAYEND
        ///   3. Delete from KOTFINAL + KOTDETAIL
        /// </summary>
        private void FinalizePayment()
        {
            if (_currentKotNo <= 0)
            {
                MessageBox.Show("No active payment found. Please recall the table first.",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Use DatabaseHelper.GetConnection() for proper ACE/Jet fallback
                using (var conn = DatabaseHelper.GetConnection())
                {


                    // ── Step 1: Read KOTFINAL row ──────────────────────────────
                    object kfKotNo = null, kfTableNo = null, kfTotal = null,
                           kfDate  = null, kfWaiter  = null, kfDayKot = null;

                    using (var cmd = new System.Data.OleDb.OleDbCommand(
                        "SELECT KOTNO, TABLE_NO, TOTAL, [DATE], WAITER, DAYKOT FROM KOTFINAL WHERE KOTNO = ?", conn))
                    {
                        cmd.Parameters.AddWithValue("KOTNO", _currentKotNo);
                        using (var rdr = cmd.ExecuteReader())
                        {
                            if (rdr.Read())
                            {
                                kfKotNo  = rdr.GetValue(0);
                                kfTableNo= rdr.GetValue(1);
                                kfTotal  = rdr.GetValue(2);
                                kfDate   = rdr.GetValue(3);
                                kfWaiter = rdr.GetValue(4);
                                kfDayKot = rdr.GetValue(5);
                            }
                        }
                    }

                    if (kfKotNo != null)
                    {
                        // Insert into KOTFINAL_DAYEND with same typed values
                        using (var ins = new System.Data.OleDb.OleDbCommand(
                            "INSERT INTO KOTFINAL_DAYEND (KOTNO, TABLE_NO, TOTAL, [DATE], WAITER, DAYKOT) VALUES (?,?,?,?,?,?)", conn))
                        {
                            ins.Parameters.AddWithValue("KOTNO",   kfKotNo);
                            ins.Parameters.AddWithValue("TABLE_NO",kfTableNo);
                            ins.Parameters.AddWithValue("TOTAL",   kfTotal  == DBNull.Value ? 0 : kfTotal);
                            ins.Parameters.AddWithValue("DATE",    kfDate);
                            ins.Parameters.AddWithValue("WAITER",  kfWaiter);
                            ins.Parameters.AddWithValue("DAYKOT",  kfDayKot == DBNull.Value ? 0 : kfDayKot);
                            ins.ExecuteNonQuery();
                        }
                    }

                    // ── Step 2: Read + copy all KOTDETAIL rows ─────────────────
                    var kdRows = new System.Collections.Generic.List<object[]>();
                    using (var cmd2 = new System.Data.OleDb.OleDbCommand(
                        "SELECT KOTNO, TABLE_NO, SRNO, ITEM, QTY, RATE, AMT, [DATE], WAITER FROM KOTDETAIL WHERE KOTNO = ?", conn))
                    {
                        cmd2.Parameters.AddWithValue("KOTNO", _currentKotNo);
                        using (var rdr2 = cmd2.ExecuteReader())
                        {
                            while (rdr2.Read())
                            {
                                kdRows.Add(new object[] {
                                    rdr2.GetValue(0), rdr2.GetValue(1), rdr2.GetValue(2),
                                    rdr2.GetValue(3), rdr2.GetValue(4), rdr2.GetValue(5),
                                    rdr2.GetValue(6), rdr2.GetValue(7), rdr2.GetValue(8)
                                });
                            }
                        }
                    }

                    foreach (var r in kdRows)
                    {
                        using (var ins2 = new System.Data.OleDb.OleDbCommand(
                            "INSERT INTO KOTDETAIL_DAYEND (KOTNO, TABLE_NO, SRNO, ITEM, QTY, RATE, AMT, [DATE], WAITER) VALUES (?,?,?,?,?,?,?,?,?)", conn))
                        {
                            for (int i = 0; i < 9; i++)
                                ins2.Parameters.AddWithValue("p" + i, r[i] == DBNull.Value ? (object)DBNull.Value : r[i]);
                            ins2.ExecuteNonQuery();
                        }
                    }

                    // ── Step 3: Delete originals ───────────────────────────────
                    using (var del1 = new System.Data.OleDb.OleDbCommand("DELETE FROM KOTFINAL WHERE KOTNO = ?", conn))
                    {
                        del1.Parameters.AddWithValue("KOTNO", _currentKotNo);
                        del1.ExecuteNonQuery();
                    }
                    using (var del2 = new System.Data.OleDb.OleDbCommand("DELETE FROM KOTDETAIL WHERE KOTNO = ?", conn))
                    {
                        del2.Parameters.AddWithValue("KOTNO", _currentKotNo);
                        del2.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Payment Successful! Bill moved to Day-End records.",
                    "Payment Done", MessageBoxButton.OK, MessageBoxImage.Information);

                CartItems.Clear();
                TableTextBox.Text = "";
                WaiterComboBox.SelectedIndex = -1;
                _currentKotNo = 0;
                SetUIState(false);
                LoadTables();
                TableTextBox.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error finalizing payment: " + ex.Message,
                    "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            var loginWin = new LoginWindow();
            loginWin.Show();
            this.Close();
        }
    }

    public class MenuItemPOS
    {
        public string Code { get; set; }
        public string ITCode { get; set; }
        public string Brand { get; set; }
        public string Unit { get; set; }
        public string Packing { get; set; }
        public string Rate { get; set; }
    }

    public class CartItem
    {
        public string SR { get; set; }
        public string ITEM { get; set; }
        public string QTY { get; set; }
        public string RATE { get; set; }
        public string AMT { get; set; }
    }

    public class TableItem
    {
        public string TableNo { get; set; }
        public bool IsOccupied { get; set; }
        public bool IsPrinted { get; set; }

        // Modern card background: Soft Red for printed, Soft Teal for active, White for free
        public Brush BackgroundColor
        {
            get
            {
                if (IsPrinted) return new SolidColorBrush(Color.FromRgb(255, 235, 235));   // Soft Red (Light) - bill printed
                if (IsOccupied) return new SolidColorBrush(Color.FromRgb(224, 242, 241));  // Soft Teal (Light) - KOT active
                return Brushes.White;                                                     // White - free table
            }
        }

        // Border color: matching accent tone
        public Brush BorderColor
        {
            get
            {
                if (IsPrinted) return new SolidColorBrush(Color.FromRgb(239, 83, 80));    // Soft Red Border
                if (IsOccupied) return new SolidColorBrush(Color.FromRgb(38, 166, 154));   // Primary Teal Border
                return new SolidColorBrush(Color.FromRgb(224, 228, 232));                  // Light gray border
            }
        }

        // Text color: Deep Gray for all in light theme
        public Brush TextColor
        {
            get
            {
                return new SolidColorBrush(Color.FromRgb(55, 71, 79)); // DeepGray
            }
        }
    }

    public class WaiterItem
    {
        public string Name { get; set; }
    }
}