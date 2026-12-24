// Dashboard charts — real data pulled from /api (SQL Server), not dummy arrays.
(function(){
  if(typeof Chart === 'undefined') return;
  Chart.defaults.font.family = 'Inter';
  Chart.defaults.color = '#5b6572';

  const money = v => 'Rs' + Number(v).toLocaleString('en-IN', { maximumFractionDigits: 0 });

  // ---------- Sales overview: this week vs last week ----------
  const w = document.getElementById('salesChart');
  if(w){
    fetch('/api/weekly-sales')
      .then(r => r.json())
      .then(d => {
        new Chart(w, {
          type: 'bar',
          data: {
            labels: d.labels,
            datasets: [
              { label: 'This week', data: d.current, backgroundColor: '#0F5257', borderRadius: 7, barThickness: 22 },
              { label: 'Last week', data: d.previous, backgroundColor: '#E8A33D', borderRadius: 7, barThickness: 22 }
            ]
          },
          options: {
            plugins: {
              legend: { position: 'bottom', labels: { boxWidth: 12 } },
              tooltip: { callbacks: { label: c => c.dataset.label + ': ' + money(c.parsed.y) } }
            },
            scales: { y: { beginAtZero: true, ticks: { callback: v => 'Rs' + (v / 1000) + 'k' } } }
          }
        });
      })
      .catch(() => {
        // Graceful empty state instead of a blank white box.
        w.parentElement.innerHTML = '<div class="empty"><i class="fa-solid fa-chart-column"></i><strong>Chart unavailable</strong><br>Could not load sales data.</div>';
      });
  }

  // ---------- Sales by category donut ----------
  const d = document.getElementById('catChart');
  if(d){
    fetch('/api/category-sales')
      .then(r => r.json())
      .then(rows => {
        if(!rows.length){
          d.parentElement.innerHTML = '<div class="empty"><i class="fa-solid fa-chart-pie"></i><strong>No sales yet</strong><br>Complete a sale to see this chart.</div>';
          return;
        }
        new Chart(d, {
          type: 'doughnut',
          data: {
            labels: rows.map(r => r.name || 'Other'),
            datasets: [{
              data: rows.map(r => r.revenue),
              backgroundColor: ['#0F5257', '#E8A33D', '#B26A00', '#2E7D32', '#6A1B9A', '#1565C0'],
              borderWidth: 3, borderColor: '#fff'
            }]
          },
          options: {
            cutout: '66%',
            plugins: {
              legend: { position: 'bottom', labels: { boxWidth: 12, padding: 14 } },
              tooltip: { callbacks: { label: c => c.label + ': ' + money(c.parsed) } }
            }
          }
        });
      })
      .catch(() => {
        d.parentElement.innerHTML = '<div class="empty"><i class="fa-solid fa-chart-pie"></i><strong>Chart unavailable</strong><br>Could not load category data.</div>';
      });
  }
})();
