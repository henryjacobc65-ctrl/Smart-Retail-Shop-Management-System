(function(){
  var b=document.getElementById('btnSidebar');
  if(b) b.addEventListener('click',function(){document.body.classList.toggle('side-open');});
  var o=document.getElementById('sidebarOverlay');
  if(o) o.addEventListener('click',function(){document.body.classList.remove('side-open');});
  setTimeout(function(){document.querySelectorAll('.alert.auto-dim').forEach(function(a){a.style.transition='opacity .4s';a.style.opacity='0';setTimeout(function(){a.remove();},400);});},3500);
  window.toast=function(msg,type){
    type=type||'success';
    var colors={success:'#0F5257',warning:'#E8A33D',error:'#B42318'};
    var icons={success:'fa-circle-check',warning:'fa-triangle-exclamation',error:'fa-circle-xmark'};
    var box=document.getElementById('toastStack'); if(!box) return;
    var el=document.createElement('div'); el.className='sr-toast';
    el.style.borderLeftColor=colors[type]||colors.success;
    el.innerHTML='<i class="fa-solid '+(icons[type]||icons.success)+'" style="color:'+(colors[type]||colors.success)+';margin-top:2px"></i><div style="font-size:13.5px;font-weight:600">'+msg+'</div>';
    box.appendChild(el);
    setTimeout(function(){el.style.opacity='0';setTimeout(function(){el.remove();},300);},3200);
  };
  document.querySelectorAll('[data-confirm]').forEach(function(f){
    f.addEventListener('submit',function(e){ if(!confirm(f.getAttribute('data-confirm')||'Are you sure?')) e.preventDefault(); });
  });
  document.querySelectorAll('[data-pw-toggle]').forEach(function(btn){
    btn.addEventListener('click',function(){
      var i=document.getElementById(btn.getAttribute('data-pw-toggle'));
      if(!i) return; i.type=(i.type==='password'?'text':'password');
      var ic=btn.querySelector('i'); if(ic) ic.classList.toggle('fa-eye-slash');
    });
  });
})();
