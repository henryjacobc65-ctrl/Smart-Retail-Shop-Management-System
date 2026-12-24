// POS cart logic — no framework, easy to explain.
// The cart lives in a plain object so the same code can POST it to the server.
(function(){
  const cart = {}; // id -> { id, name, price, stock, qty }
  const fmt = n => 'Rs' + Number(n).toLocaleString('en-IN', { maximumFractionDigits: 0 });
  const $ = id => document.getElementById(id);

  // Adds up the cart the same way the backend does (2 decimal places).
  function totals(){
    let sub = 0, count = 0;
    Object.values(cart).forEach(i => { sub += i.price * i.qty; count += i.qty; });
    const discPct = Math.min(50, Math.max(0, parseFloat($('discPct')?.value || 0)));
    const disc = Math.round(sub * discPct) / 100;
    const tax = Math.round((sub - disc) * 0.05 * 100) / 100; // 5% GST
    const grand = sub - disc + tax;
    if($('cartSub')) $('cartSub').textContent = fmt(sub);
    if($('cartDisc')) $('cartDisc').textContent = '-' + fmt(disc);
    if($('cartTax')) $('cartTax').textContent = fmt(tax);
    if($('cartGrand')) $('cartGrand').textContent = fmt(grand);
    if($('cartCount')) $('cartCount').textContent = count;
    return { sub, disc, tax, grand, count, discPct };
  }

  function render(){
    const box = $('cartItems'); if(!box) return;
    const ids = Object.keys(cart);
    if(ids.length === 0){
      box.innerHTML = '<div class="empty"><i class="fa-solid fa-cart-shopping"></i><strong>No items in cart</strong><br>Click a product to add it.</div>';
    } else {
      box.innerHTML = ids.map(id => { const i = cart[id]; return `
        <div class="cart-row">
          <div style="flex:1;min-width:0"><div style="font-weight:700;font-size:13.2px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis">${i.name}</div>
          <div style="font-size:12px;color:#8A94A6">${fmt(i.price)} each · ${i.stock} in stock</div></div>
          <button class="qty-btn" data-dec="${id}">-</button>
          <strong style="min-width:22px;text-align:center">${i.qty}</strong>
          <button class="qty-btn" data-inc="${id}">+</button>
          <strong style="min-width:64px;text-align:right">${fmt(i.price * i.qty)}</strong>
          <button class="btn btn-sm btn-link text-danger p-0" data-del="${id}"><i class="fa-solid fa-trash-can"></i></button>
        </div>`; }).join('');
    }
    totals();
  }

  // Returns false when the requested quantity is more than we have in stock.
  function addToCart(btn, qty){
    const id = btn.getAttribute('data-add');
    const stock = parseInt(btn.dataset.stock) || 0;
    if(stock <= 0){ toast('Out of stock — restock before selling.', 'warning'); return; }
    const current = cart[id] ? cart[id].qty : 0;
    if(current + qty > stock){ toast('Only ' + stock + ' units available in stock.', 'warning'); return; }
    if(cart[id]) cart[id].qty += qty;
    else cart[id] = { id, name: btn.dataset.name, price: parseFloat(btn.dataset.price), stock, qty };
    render();
  }

  document.addEventListener('click', e => {
    const add = e.target.closest('[data-add]');
    if(add){ addToCart(add, 1); return; }

    const inc = e.target.closest('[data-inc]');
    if(inc){ const i = cart[inc.dataset.inc];
      if(i.qty + 1 > i.stock){ toast('Only ' + i.stock + ' units available in stock.', 'warning'); return; }
      i.qty++; render(); return; }

    const dec = e.target.closest('[data-dec]');
    if(dec){ const id = dec.dataset.dec; cart[id].qty--; if(cart[id].qty <= 0) delete cart[id]; render(); return; }

    const del = e.target.closest('[data-del]');
    if(del){ delete cart[del.dataset.del]; render(); return; }

    const pay = e.target.closest('[data-pay]');
    if(pay){ document.querySelectorAll('[data-pay]').forEach(p => p.classList.remove('active'));
      pay.classList.add('active'); $('payMethod').value = pay.dataset.pay; return; }

    const cat = e.target.closest('[data-cat]');
    if(cat){ document.querySelectorAll('[data-cat]').forEach(c => c.classList.remove('active'));
      cat.classList.add('active');
      const f = cat.dataset.cat;
      document.querySelectorAll('#posGrid [data-pcat]').forEach(card => {
        card.style.display = (f === 'All' || card.dataset.pcat === f) ? '' : 'none'; });
      return; }
  });
  document.getElementById('posSearch')?.addEventListener('input', e => {
    const q = e.target.value.toLowerCase();
    document.querySelectorAll('#posGrid [data-pcat]').forEach(card => {
      card.style.display = card.dataset.pname.toLowerCase().includes(q) ? '' : 'none'; });
  });

  document.getElementById('discPct')?.addEventListener('input', totals);
  document.getElementById('btnClear')?.addEventListener('click', () => { Object.keys(cart).forEach(k => delete cart[k]); render(); });

  // Sends the cart to the server. The server recalculates every amount from the
  // database prices, so a tampered with browser cannot change the bill.
  document.getElementById('btnCheckout')?.addEventListener('click', async () => {
    const ids = Object.keys(cart);
    if(ids.length === 0){ toast('Cart is empty.', 'warning'); return; }

    const btn = document.getElementById('btnCheckout');
    btn.disabled = true;
    btn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Saving...';

    const t = totals();
    const custSel = document.getElementById('custId');
    const payload = {
      customerId: custSel && custSel.value ? parseInt(custSel.value) : null,
      paymentMethod: document.getElementById('payMethod')?.value || 'Cash',
      discountPct: t.discPct,
      items: ids.map(id => ({ productId: parseInt(cart[id].id, 10), qty: cart[id].qty }))
    };

    try{
      const res = await fetch('/Billing/CompleteSale', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
      });
      const data = await res.json();
      if(data.success){
        document.getElementById('invNo').textContent = data.invoice;
        document.getElementById('invAmt').textContent = Number(data.total).toLocaleString('en-IN');
        new bootstrap.Modal(document.getElementById('successModal')).show();
        document.getElementById('discPct').value = 0;
        if(custSel) custSel.value = '';
        Object.keys(cart).forEach(k => delete cart[k]);
        render();
      } else {
        toast(data.message || 'Unable to complete sale.', 'error');
      }
    } catch {
      toast('Unable to complete sale. Check your connection.', 'error');
    } finally {
      btn.disabled = false;
      btn.innerHTML = '<i class="fa-solid fa-circle-check me-2"></i>Complete Sale';
    }
  });

  render();
})();
