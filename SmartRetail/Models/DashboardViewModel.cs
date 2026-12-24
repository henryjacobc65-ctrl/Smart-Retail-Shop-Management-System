namespace SmartRetail.Models
{
    // Same shape the Dashboard view already expects.
    public class DashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalSuppliers { get; set; }
        public decimal TodaySales { get; set; }
        public decimal MonthSales { get; set; }
        public decimal TotalSales { get; set; }
        public int LowStockCount { get; set; }
        public List<Sale> RecentSales { get; set; } = new();
        public List<Product> LowStockProducts { get; set; } = new();

        // ---- Real "trend" numbers for the stat cards (no hard-coded %) ----
        public decimal YesterdaySales { get; set; }      // to compare with today
        public int NewProductsThisMonth { get; set; }
        public int NewCustomersThisMonth { get; set; }
        public int PendingSaleCount { get; set; }
    }
}
