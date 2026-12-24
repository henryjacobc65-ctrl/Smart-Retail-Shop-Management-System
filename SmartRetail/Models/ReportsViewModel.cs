namespace SmartRetail.Models
{
    /// <summary>
    /// Everything the Reports page needs. ReportsController fills this from
    /// SQL Server with real GROUP BY queries, then the Razor view renders it.
    /// (<c>decimal</c> for money, same as the database columns.)
    /// </summary>
    public class ReportsViewModel
    {
        // ---- Date filter (nullable: empty means "all time") ----
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }

        // ---- KPI cards ----
        public decimal Revenue { get; set; }
        public int Orders { get; set; }
        public decimal AvgOrder { get; set; }
        public decimal GrowthPct { get; set; }

        // ---- Sales report ----
        public List<ChartPoint> DailySales { get; set; } = new();   // last 7 days
        public List<ChartPoint> MonthlySales { get; set; } = new(); // last 6 months
        public List<TopProductRow> TopProducts { get; set; } = new();
        public List<ChartPoint> CategoryShare { get; set; } = new();

        // ---- Stock report ----
        public int TotalUnits { get; set; }
        public decimal StockValue { get; set; }
        public int LowStockCount { get; set; }
        public int OutOfStockCount { get; set; }

        // ---- Purchase report ----
        public int PurchaseCount { get; set; }
        public decimal PurchaseTotal { get; set; }
        public List<Purchase> RecentPurchases { get; set; } = new();

        // ---- Revenue summary (all real DB numbers) ----
        public decimal AvgDailySales { get; set; }
        public decimal WeekSales { get; set; }
        public decimal MonthSales { get; set; }
        public string BestDay { get; set; } = "-";
    }

    /// <summary>One point of a chart (label + value).</summary>
    public class ChartPoint
    {
        public string Label { get; set; } = "";
        public decimal Value { get; set; }
    }

    /// <summary>A row of the "Top Selling Products" list.</summary>
    public class TopProductRow
    {
        public string Name { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public string Icon { get; set; } = "fa-box";
        public string Color { get; set; } = "#0F5257";
        public int Qty { get; set; }
        public decimal Revenue { get; set; }
    }
}
