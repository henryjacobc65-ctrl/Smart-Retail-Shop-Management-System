// Reports charts — reads the real numbers the Razor page serialised into #reportData.
(function(){
  if(typeof Chart === 'undefined') return;
  Chart.defaults.font.family = 'Inter';
  Chart.defaults.color = '#5b6572';

  const raw = document.getElementById('reportData');
  if(!raw) return;
  const data = JSON.parse(raw.textContent);
  const money = v => 'Rs' + Number(v).toLocaleString('en-IN', { maximumFractionDigits: 0 });
  const palette = ['#0F5257', '#E8A33D', '#1565C0', '#2E7D32', '#6A1B9A', '#B26A00'];

  // ---------- Daily sales line chart ----------
  const r = document.getElementById('revChart');
  if(r){
    new Chart(r, {
      type: 'line',
      data: {
        labels: data.daily.map(d => d.label),
        datasets: [{
          label: 'Daily Sales',
          data: data.daily.map(d => d.value),
          borderColor: '#0F5257',
          backgroundColor: 'rgba(15,82,87,.12)',
          fill: true, tension: .4, pointBackgroundColor: '#E8A33D'
        }]
      },
      options: {
        plugins: {
          legend: { display: false },
          tooltip: { callbacks: { label: c => money(c.parsed.y) } }
        },
        scales: { y: { beginAtZero: true, ticks: { callback: v => 'Rs' + (v / 1000) + 'k' } } }
      }
    });
  }

  // ---------- Category share donut ----------
  const c = document.getElementById('repCatChart');
  if(c){
    if(!data.cats.length){
      c.parentElement.innerHTML = '<div class="empty"><i class="fa-solid fa-chart-pie"></i><strong>No Sales Data</strong><br>Complete a sale to see this chart.</div>';
    } else {
      new Chart(c, {
        type: 'doughnut',
        data: {
          labels: data.cats.map(d => d.label),
          datasets: [{
            data: data.cats.map(d => d.value),
            backgroundColor: palette,
            borderColor: '#fff', borderWidth: 3
          }]
        },
        options: {
          cutout: '65%',
          plugins: {
            legend: { position: 'bottom', labels: { boxWidth: 12 } },
            tooltip: { callbacks: { label: t => t.label + ': ' + money(t.parsed) } }
          }
        }
      });
    }
  }
})();
