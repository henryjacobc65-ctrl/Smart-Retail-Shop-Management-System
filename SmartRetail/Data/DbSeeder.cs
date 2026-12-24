using SmartRetail.Models;
using SmartRetail.Services;
namespace SmartRetail.Data
{
    /// <summary>
    /// First-run demo data. Runs only when the Users table is empty, so it can
    /// never duplicate rows. DEV LOGINS (see README):
    ///   Admin -> admin@smartretail.in / admin123
    ///   Staff -> staff@smartretail.in / staff123
    /// </summary>
    public static class DbSeeder
    {
        public static void Seed(AppDbContext db)
        {
            if (db.Users.Any()) return; // already seeded

            // ---------- 1. Users (passwords hashed, never plain text) ----------
            var admin = new User { Name = "Rajesh Patel", Email = "admin@smartretail.in", PasswordHash = PasswordHasher.Hash("admin123"), Role = "Admin" };
            var staff = new User { Name = "Neha Verma", Email = "staff@smartretail.in", PasswordHash = PasswordHasher.Hash("staff123"), Role = "Staff" };
            db.Users.AddRange(admin, staff);
            db.SaveChanges();
            int adminId = admin.UserId, staffId = staff.UserId;

            // ---------- 2. Shop settings (single row) ----------
            db.ShopSettings.Add(new ShopSetting
            {
                ShopName = "Smart Retail Store",
                Phone = "+91 98765 43210",
                Email = "hello@smartretail.in",
                Address = "12, MG Road, Ahmedabad, Gujarat 380001",
                GstNumber = "24ABCDE1234F1Z5"
            });

            // ---------- 3. Suppliers ----------
            var s1 = new Supplier { Name = "Amul Distributor", Phone = "98765 00001", Email = "amul@supplier.in", Address = "Ahmedabad" };
            var s2 = new Supplier { Name = "ITC Foods", Phone = "98765 00002", Email = "itc@supplier.in", Address = "Ahmedabad" };
            var s3 = new Supplier { Name = "HUL Traders", Phone = "98765 00003", Email = "hul@supplier.in", Address = "Surat" };
            var s4 = new Supplier { Name = "Parle Agencies", Phone = "98765 00004", Email = "parle@supplier.in", Address = "Vadodara" };
            db.Suppliers.AddRange(s1, s2, s3, s4);
            db.SaveChanges();

            // ---------- 4. Categories ----------
            var g = new Category { Name = "Grocery", Description = "Rice, atta, oil & staples", Icon = "fa-wheat-awn", Color = "#0F5257" };
            var b = new Category { Name = "Beverages", Description = "Cold drinks & juices", Icon = "fa-mug-saucer", Color = "#7C4D0E" };
            var n = new Category { Name = "Snacks", Description = "Biscuits & chips", Icon = "fa-cookie-bite", Color = "#B26A00" };
            var d = new Category { Name = "Dairy", Description = "Milk, bread & butter", Icon = "fa-cow", Color = "#2E7D32" };
            var pc = new Category { Name = "Personal Care", Description = "Soap & hygiene", Icon = "fa-pump-soap", Color = "#6A1B9A" };
            var h = new Category { Name = "Household", Description = "Cleaning essentials", Icon = "fa-spray-can-sparkles", Color = "#1565C0" };
            var st = new Category { Name = "Stationery", Description = "Pens & notebooks", Icon = "fa-pen-ruler", Color = "#C62828" };
            db.Categories.AddRange(g, b, n, d, pc, h, st);
            db.SaveChanges();

            // ---------- 5. Products ----------
            // CreatedAt is staggered so dashboard "new this month" trends are real.
            var prods = new List<Product>();
            void P(string name, string sku, Category c, Supplier s, decimal pp, decimal sp, int stock, int min, string ic, string co, int daysOld)
            {
                prods.Add(new Product
                {
                    Name = name, Sku = sku, CategoryId = c.Id, CategoryName = c.Name,
                    SupplierId = s.Id, Supplier = s.Name,
                    PurchasePrice = pp, SellingPrice = sp, Stock = stock, MinStock = min,
                    Icon = ic, Color = co, Description = name,
                    CreatedAt = DateTime.Today.AddDays(-daysOld), LastUpdated = DateTime.Now
                });
            }
            P("Amul Taaza Milk 1L", "DAI-001", d, s1, 52, 66, 120, 30, "fa-bottle-water", "#2E7D32", 210);
            P("Aashirvaad Atta 10kg", "GRO-002", g, s2, 410, 485, 45, 10, "fa-wheat-awn", "#0F5257", 190);
            P("Parle-G Biscuits 800g", "SNK-003", n, s4, 78, 95, 200, 40, "fa-cookie-bite", "#B26A00", 165);
            P("Coca-Cola 750ml", "BEV-004", b, s3, 32, 40, 150, 30, "fa-bottle-droplet", "#C62828", 150);
            P("Pepsi 750ml", "BEV-005", b, s3, 32, 40, 8, 30, "fa-glass-water", "#1565C0", 120);
            P("Tata Salt 1kg", "GRO-006", g, s2, 22, 28, 180, 40, "fa-jar", "#0F5257", 110);
            P("Surf Excel 1kg", "HOU-007", h, s3, 105, 128, 60, 15, "fa-soap", "#1565C0", 95);
            P("Colgate MaxFresh 150g", "PER-008", pc, s3, 135, 165, 5, 20, "fa-tooth", "#6A1B9A", 80);
            P("Dove Soap 125g", "PER-009", pc, s3, 38, 52, 90, 25, "fa-pump-soap", "#6A1B9A", 45);
            P("Britannia Bread 400g", "DAI-010", d, s1, 38, 50, 0, 20, "fa-bread-slice", "#7C4D0E", 30);
            P("Maggi Noodles 12-Pack", "SNK-011", n, s4, 130, 156, 110, 25, "fa-bowl-food", "#B26A00", 12);
            P("Fortune Sunflower Oil 1L", "GRO-012", g, s2, 128, 155, 70, 15, "fa-bottle-droplet", "#0F5257", 6);
            db.Products.AddRange(prods);
            db.SaveChanges();

            // ---------- 6. Opening-stock history rows ----------
            foreach (var p in prods)
                db.StockTransactions.Add(new StockTransaction
                {
                    ProductId = p.Id, TransactionType = "IN", Quantity = p.Stock,
                    Reference = "Opening stock", Date = DateTime.Today.AddDays(-30)
                });
            db.SaveChanges();

            // ---------- 7. Customers ----------
            var c1 = new Customer { Name = "Rahul Sharma", Phone = "98765 43210", Email = "rahul@gmail.com", Address = "MG Road", CreatedAt = DateTime.Today.AddDays(-220) };
            var c2 = new Customer { Name = "Priya Patel", Phone = "98250 11223", Email = "priya@gmail.com", Address = "Satellite", CreatedAt = DateTime.Today.AddDays(-200) };
            var c3 = new Customer { Name = "Amit Kumar", Phone = "98110 22334", Email = "amit@gmail.com", Address = "Maninagar", CreatedAt = DateTime.Today.AddDays(-180) };
            var c4 = new Customer { Name = "Sneha Desai", Phone = "97240 55667", Email = "sneha@gmail.com", Address = "Vastrapur", CreatedAt = DateTime.Today.AddDays(-90) };
            var c5 = new Customer { Name = "Vikram Mehta", Phone = "98980 77889", Email = "vikram@gmail.com", Address = "Bopal", CreatedAt = DateTime.Today.AddDays(-40) };
            var c6 = new Customer { Name = "Kavita Singh", Phone = "97690 33445", Email = "kavita@gmail.com", Address = "Naranpura", CreatedAt = DateTime.Today.AddDays(-15) };
            var c7 = new Customer { Name = "Mehul Joshi", Phone = "99090 12345", Email = "mehul@gmail.com", Address = "Chandkheda", CreatedAt = DateTime.Today.AddDays(-5) };
            db.Customers.AddRange(c1, c2, c3, c4, c5, c6, c7);
            db.SaveChanges();
            var custs = new[] { c1, c2, c3, c4, c5, c6, c7 };

            // ---------- 8. Supplier purchases (stock IN + purchase history) ----------
            void MkPurchase(Supplier sup, int userId, DateTime dt, params (Product p, int qty, decimal cost)[] lines)
            {
                var pur = new Purchase { SupplierId = sup.Id, SupplierName = sup.Name, UserId = userId, Date = dt };
                decimal tot = 0;
                foreach (var (p, qty, cost) in lines)
                {
                    pur.Items.Add(new PurchaseItem { ProductId = p.Id, ProductName = p.Name, Quantity = qty, UnitCost = cost });
                    tot += qty * cost;
                    p.Stock += qty;          // stock IN
                    p.PurchasePrice = cost;  // remember latest cost
                    p.LastUpdated = dt;
                    db.StockTransactions.Add(new StockTransaction { ProductId = p.Id, TransactionType = "IN", Quantity = qty, Reference = "Purchase", Date = dt });
                }
                pur.TotalAmount = tot;
                db.Purchases.Add(pur);
            }
            MkPurchase(s1, adminId, DateTime.Today.AddDays(-20), (prods[0], 100, 52), (prods[9], 60, 38));
            MkPurchase(s2, adminId, DateTime.Today.AddDays(-14), (prods[1], 25, 410), (prods[5], 80, 22), (prods[11], 40, 128));
            MkPurchase(s3, staffId, DateTime.Today.AddDays(-7), (prods[6], 40, 105), (prods[8], 60, 38));
            MkPurchase(s4, adminId, DateTime.Today.AddDays(-2), (prods[2], 100, 78), (prods[10], 50, 130));
            db.SaveChanges();

            // ---------- 9. Sales spread over the last 30 days ----------
            // Amounts are deterministic (no Random) so every demo run looks the same.
            var payMethods = new[] { "Cash", "UPI", "Card" };
            int invoice = 1;
            for (int back = 29; back >= 0; back--)
            {
                var day = DateTime.Today.AddDays(-back);
                // 2 sales on a normal day, 4 on the last 3 days (busy weekend effect).
                int salesToday = back <= 2 ? 4 : 2;
                for (int k = 0; k < salesToday; k++)
                {
                    var cust = custs[(back + k) % custs.Length];
                    var sale = new Sale
                    {
                        InvoiceNo = $"INV-{day:yyyy}-{invoice:D3}",
                        CustomerId = cust.Id, CustomerName = cust.Name,
                        UserId = (k % 2 == 0) ? adminId : staffId,
                        Date = day.AddHours(10 + k * 2),
                        PaymentMethod = payMethods[(back + k) % payMethods.Length],
                        // A couple of older bills stay "Pending" so the stat/filter is real.
                        Status = (back == 12 || back == 19) ? "Pending" : "Completed"
                    };
                    decimal sub = 0;
                    for (int j = 0; j < 2; j++) // 2 different products per bill
                    {
                        var p = prods[(back * 2 + k + j) % prods.Count];
                        int qty = 1 + ((back + k + j) % 3); // 1..3
                        sub += p.SellingPrice * qty;
                        sale.Items.Add(new SaleItem { ProductId = p.Id, ProductName = p.Name, Qty = qty, Price = p.SellingPrice });
                    }
                    decimal disc = Math.Round(sub * 0.02m, 2);          // 2% line discount
                    decimal tax = Math.Round((sub - disc) * 0.05m, 2);  // 5% GST
                    sale.SubTotal = sub; sale.Discount = disc; sale.Tax = tax;
                    sale.GrandTotal = sub - disc + tax;
                    db.Sales.Add(sale);
                    invoice++;
                }
            }
            db.SaveChanges();

            // NOTE: seeded products keep the stock levels printed above. Live sales
            // made through the POS screen DO reduce stock (see BillingController).
        }
    }
}

