(function () {
  var calm = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  // 1. Confirm dialog: any <form data-confirm="..."> asks first and says what will happen.
  var modal = document.getElementById('modal'), text = document.getElementById('modal-text'), pending = null;
  function closeModal() { modal.hidden = true; pending = null; }
  document.addEventListener('submit', function (e) {
    var f = e.target, msg = f.getAttribute('data-confirm');
    if (msg && !f.dataset.confirmed) { e.preventDefault(); text.textContent = msg; pending = f; modal.hidden = false; }
  }, true);
  document.getElementById('modal-yes').addEventListener('click', function () {
    if (pending) { pending.dataset.confirmed = '1'; var f = pending; closeModal(); f.submit(); }
  });
  document.getElementById('modal-no').addEventListener('click', closeModal);

  // 2. Flash messages fade out.
  setTimeout(function () {
    document.querySelectorAll('.flash').forEach(function (f) { f.style.opacity = '0'; setTimeout(function () { f.remove(); }, 600); });
  }, 9000);

  // 3. Page load: cards, tiles and stickers fade up one after another.
  document.querySelectorAll('.card,.tile,.stat,.feature,.fcard').forEach(function (el, i) {
    el.style.setProperty('--i', Math.min(i, 14)); el.classList.add('reveal');
    // once it has faded in, drop the class so hover lifts and sticker wiggles work normally
    el.addEventListener('animationend', function done(ev) {
      if (ev.animationName === 'fadeUp') { el.classList.remove('reveal'); el.removeEventListener('animationend', done); }
    });
  });

  // 4. Numbers on stat stickers count up.
  if (!calm) document.querySelectorAll('.stat b').forEach(function (b) {
    var t = b.textContent.trim();
    var m = /^(\D{0,2})([\d,]*\.?\d+)( EGP| min| \/ \d+)?$/.exec(t);
    if (!m) return;
    var target = parseFloat(m[2].replace(/,/g, '')), dec = (m[2].split('.')[1] || '').length, start = null;
    function fmt(v) { return v.toLocaleString('en-US', { minimumFractionDigits: dec, maximumFractionDigits: dec }); }
    function step(ts) {
      if (start === null) start = ts;
      var p = Math.min(1, (ts - start) / 900), e = 1 - Math.pow(1 - p, 3);
      b.textContent = m[1] + fmt(target * e) + (m[3] || '');
      if (p < 1) requestAnimationFrame(step); else b.textContent = t;
    }
    b.textContent = m[1] + fmt(0) + (m[3] || ''); requestAnimationFrame(step);
  });

  // 5. Add to cart: a "+1" bubble flies to the cart link, which bounces, and the count ticks up.
  document.addEventListener('submit', function (e) {
    var f = e.target;
    if (calm || f.dataset.flown || !/\/Cart\/Add/i.test(f.getAttribute('action') || '')) return;
    var btn = f.querySelector('button[type=submit]'), cart = document.querySelector('.top nav a[href*="/Cart"]');
    if (!btn || !cart) return;
    e.preventDefault();
    var a = btn.getBoundingClientRect(), b = cart.getBoundingClientRect();
    var qty = parseInt((f.querySelector('[name=quantity]') || {}).value, 10) || 1;
    var dot = document.createElement('div'); dot.className = 'flydot'; dot.textContent = '+' + qty;
    dot.style.left = a.left + 'px'; dot.style.top = a.top + 'px'; document.body.appendChild(dot);
    requestAnimationFrame(function () { dot.style.transform = 'translate(' + (b.left - a.left) + 'px,' + (b.top - a.top) + 'px) scale(.5)'; dot.style.opacity = '.85'; });
    setTimeout(function () {
      cart.classList.add('bounce');
      var badge = cart.querySelector('.nav-badge');
      if (!badge) { badge = document.createElement('span'); badge.className = 'nav-badge'; badge.textContent = '0'; cart.appendChild(badge); }
      var n = parseInt(badge.textContent, 10) || 0, goal = n + qty;
      (function tick() {
        if (n >= goal) return;
        n++; badge.textContent = n;
        badge.classList.remove('tick'); void badge.offsetWidth; badge.classList.add('tick');
        setTimeout(tick, Math.max(40, 300 / qty));
      })();
    }, 550);
    setTimeout(function () { f.dataset.flown = '1'; f.submit(); }, 950);
  });

  // 6. Order placed: a rider on a motorbike crosses the screen (the server sets #rideflag only after a successful checkout).
  var rf = document.getElementById('rideflag'), tpl = document.getElementById('bike-tpl');
  if (rf && tpl) {
    var o = document.createElement('div'); o.className = 'ride';
    o.innerHTML = '<div class="ride-road"></div><div class="ride-bike"></div><div class="ride-msg">Order placed!<small>Your rider is on the way</small></div>';
    o.querySelector('.ride-bike').appendChild(tpl.content.cloneNode(true));
    document.body.appendChild(o);
    var rm = function () { if (o.parentNode) o.remove(); };
    o.addEventListener('click', rm); setTimeout(rm, calm ? 1800 : 3200);
  }

  // 7. Delivered / feedback saved: confetti.
  if (document.getElementById('confettiflag') && !calm) {
    var colors = ['#ffc72c', '#e63b2e', '#141414', '#fff6e6', '#3f9142'];
    for (var i = 0; i < 70; i++) {
      var c = document.createElement('div'); c.className = 'confetti';
      c.style.left = Math.random() * 100 + 'vw'; c.style.background = colors[i % colors.length];
      c.style.animationDuration = (1.6 + Math.random() * 1.6) + 's'; c.style.animationDelay = (Math.random() * .6) + 's';
      document.body.appendChild(c);
      (function (el) { setTimeout(function () { el.remove(); }, 4200); })(c);
    }
  }

  // 12. Light / dark mode: the button switches, the choice is remembered on this device.
  var themeBtn = document.getElementById('themebtn'), root = document.documentElement;
  function showTheme() {
    if (!themeBtn) return;
    var dark = root.getAttribute('data-theme') === 'dark';
    themeBtn.querySelector('.ti').textContent = dark ? '☀️' : '🌙';
    themeBtn.querySelector('.tl').textContent = dark ? 'Light' : 'Dark';
    var label = dark ? 'Switch to light mode' : 'Switch to dark mode';
    themeBtn.setAttribute('aria-label', label); themeBtn.title = label;
    themeBtn.setAttribute('aria-pressed', dark ? 'true' : 'false');
  }
  if (!root.getAttribute('data-theme')) root.setAttribute('data-theme', 'light');
  showTheme();
  if (themeBtn) themeBtn.addEventListener('click', function () {
    var next = root.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
    root.setAttribute('data-theme', next);
    try { localStorage.setItem('theme', next); } catch (e) { }
    showTheme();
  });
  // No saved choice yet: follow the device when it switches between light and dark.
  if (window.matchMedia) {
    var mq = window.matchMedia('(prefers-color-scheme: dark)');
    var follow = function (e) {
      var saved = null; try { saved = localStorage.getItem('theme'); } catch (x) { }
      if (saved !== 'light' && saved !== 'dark') { root.setAttribute('data-theme', e.matches ? 'dark' : 'light'); showTheme(); }
    };
    if (mq.addEventListener) mq.addEventListener('change', follow); else if (mq.addListener) mq.addListener(follow);
  }

  // 11. Back button: goes to the previous page of this site, or home when there is none.
  var bk = document.getElementById('backbtn');
  if (bk) bk.addEventListener('click', function () {
    if (history.length > 1 && document.referrer && document.referrer.indexOf(location.host) >= 0) history.back();
    else location.href = bk.getAttribute('data-home') || '/';
  });

  // 9. Back-to-top arrow appears after scrolling down.
  var top = document.getElementById('totop');
  if (top) {
    window.addEventListener('scroll', function () { top.hidden = window.scrollY < 400; }, { passive: true });
    top.addEventListener('click', function () { window.scrollTo({ top: 0, behavior: calm ? 'auto' : 'smooth' }); });
  }

  // 10. Jump bar: sits under the header, and highlights the section you are reading.
  var hdr = document.querySelector('.top');
  if (hdr) document.documentElement.style.setProperty('--hh', (hdr.offsetHeight - 2) + 'px');
  var jl = document.querySelectorAll('.jump a[href^="#"]');
  if (jl.length && 'IntersectionObserver' in window) {
    var map = {};
    jl.forEach(function (a) { var t = document.getElementById(a.getAttribute('href').slice(1)); if (t) map[t.id] = a; });
    var io = new IntersectionObserver(function (es) {
      es.forEach(function (en) { if (en.isIntersecting) { jl.forEach(function (x) { x.classList.remove('on'); }); map[en.target.id].classList.add('on'); } });
    }, { rootMargin: '-25% 0px -65% 0px' });
    Object.keys(map).forEach(function (id) { io.observe(document.getElementById(id)); });
  }

  // 13. Messages: a close button (the message still fades by itself after 9 seconds).
  document.querySelectorAll('.flash .fx').forEach(function (b) {
    b.addEventListener('click', function () { var f = b.parentNode; f.style.opacity = '0'; setTimeout(function () { f.remove(); }, 300); });
  });

  // 14. Buttons show that they are working, and a form cannot be sent twice.
  document.addEventListener('submit', function (e) {
    var f = e.target;
    if (e.defaultPrevented) return;                       // a confirmation or the cart animation takes over
    if (f.dataset.sent) { e.preventDefault(); return; }   // second click while the first is still loading
    f.dataset.sent = '1';
    var b = e.submitter || f.querySelector('button[type=submit],button:not([type])');
    if (b && b.classList.contains('btn')) b.classList.add('busy');
  });
  window.addEventListener('pageshow', function () {       // coming back with the Back button
    document.querySelectorAll('form[data-sent]').forEach(function (f) { delete f.dataset.sent; });
    document.querySelectorAll('.busy').forEach(function (b) { b.classList.remove('busy'); });
  });

  // 15. Quick jump (Ctrl + K or /): every page of the header and the home tiles, plus a few actions.
  var pal = document.getElementById('palette'), palQ = document.getElementById('pal-q'), palList = document.getElementById('pal-list');
  if (pal && palQ && palList) {
    var icons = { 'Home': '🏠', 'Search': '🔎', 'Browse': '🧭', 'Favorites': '♥', 'Cart': '🛒', 'My orders': '📦', 'Addresses': '📍',
      'Cards': '💳', 'Approvals': '📝', 'Businesses': '🏬', 'Admins': '👥', 'Vouchers': '🎟️', 'Blacklist': '🚫', 'Zones': '🗺️',
      'Compare': '📊', 'Revenue': '💰', 'Riders': '🏍️', 'Market': '🛒', 'My business': '🏪', 'My products': '📦', 'Performance': '📈',
      'My deliveries': '📦', 'My performance': '💵', 'Customer': '🛍️', 'Partner': '🏪', 'Rider': '🏍️', 'Admin': '🛡️' };
    function clean(t) { return (t || '').replace(/\s+\d+$/, '').replace(/\s+/g, ' ').trim(); }
    function items() {
      var list = [], seen = {};
      function add(label, sub, ico, run) { var k = label + '|' + sub; if (!label || seen[k]) return; seen[k] = 1; list.push({ label: label, sub: sub, ico: ico, run: run }); }
      document.querySelectorAll('.top nav a').forEach(function (a) {
        var c = a.cloneNode(true); c.querySelectorAll('.nav-badge').forEach(function (x) { x.remove(); });
        var l = clean(c.textContent); if (/^Track/.test(l)) { add(l, 'Your order on its way', '🛵', function () { location.href = a.href; }); return; }
        var loggedOut = !!document.querySelector('.nav-label');
        add(loggedOut ? 'Log in as ' + l : l, loggedOut ? 'Log in' : 'Page', icons[l] || '↗', function () { location.href = a.href; });
      });
      document.querySelectorAll('main a.tile').forEach(function (a) {
        var b = a.querySelector('b'), sp = a.querySelector('span'), ic = a.querySelector('.ico');
        if (b) add(clean(b.textContent), sp ? clean(sp.textContent) : 'Shortcut', ic && !ic.querySelector('svg') ? ic.textContent.trim() : '↗', function () { location.href = a.href; });
      });
      var su = document.querySelector('.acct a.btn'); if (su) add('Sign up', 'Create a customer account', '✨', function () { location.href = su.href; });
      var tb = document.getElementById('themebtn');
      if (tb) add(document.documentElement.getAttribute('data-theme') === 'dark' ? 'Switch to light mode' : 'Switch to dark mode', 'Appearance', '🌗', function () { tb.click(); });
      var lo = document.querySelector('form.logout'); if (lo) add('Log out', 'End this session', '🚪', function () { lo.submit(); });
      add('Back to top', 'Scroll up', '⬆', function () { window.scrollTo({ top: 0, behavior: calm ? 'auto' : 'smooth' }); });
      return list;
    }
    var all = [], shown = [], sel = 0;
    function render() {
      var q = palQ.value.toLowerCase().trim();
      shown = all.filter(function (it) { return !q || (it.label + ' ' + it.sub).toLowerCase().indexOf(q) >= 0; });
      sel = Math.min(sel, Math.max(0, shown.length - 1));
      palList.innerHTML = '';
      if (!shown.length) { var e0 = document.createElement('li'); e0.className = 'pal-empty'; e0.textContent = 'Nothing matches “' + palQ.value + '”'; palList.appendChild(e0); return; }
      shown.forEach(function (it, i) {
        var li = document.createElement('li'); li.setAttribute('role', 'option'); if (i === sel) li.className = 'on';
        var ic = document.createElement('span'); ic.className = 'pi'; ic.textContent = it.ico;
        var tx = document.createElement('span'); tx.textContent = it.label;
        var sm = document.createElement('small'); sm.textContent = it.sub;
        li.appendChild(ic); li.appendChild(tx); li.appendChild(sm);
        li.addEventListener('mouseenter', function () { sel = i; mark(); });
        li.addEventListener('click', function () { palGo(i); });
        palList.appendChild(li);
      });
    }
    function mark() { Array.prototype.forEach.call(palList.children, function (li, i) { li.classList.toggle('on', i === sel); if (i === sel) li.scrollIntoView({ block: 'nearest' }); }); }
    function palOpen() { all = items(); sel = 0; palQ.value = ''; render(); pal.hidden = false; palQ.focus(); }
    function palClose() { pal.hidden = true; }
    function palGo(i) { var it = shown[i]; if (!it) return; palClose(); it.run(); }
    var kb = document.getElementById('kbtn'); if (kb) kb.addEventListener('click', palOpen);
    pal.addEventListener('click', function (e) { if (e.target === pal) palClose(); });
    palQ.addEventListener('input', function () { sel = 0; render(); });
    document.addEventListener('keydown', function (e) {
      var typing = /INPUT|TEXTAREA|SELECT/.test((document.activeElement || {}).tagName || '');
      if ((e.ctrlKey || e.metaKey) && (e.key === 'k' || e.key === 'K')) { e.preventDefault(); pal.hidden ? palOpen() : palClose(); return; }
      if (e.key === '/' && !typing && pal.hidden && document.getElementById('modal').hidden) { e.preventDefault(); palOpen(); return; }
      if (pal.hidden) return;
      if (e.key === 'Escape') { palClose(); }
      else if (e.key === 'ArrowDown') { e.preventDefault(); sel = Math.min(sel + 1, shown.length - 1); mark(); }
      else if (e.key === 'ArrowUp') { e.preventDefault(); sel = Math.max(sel - 1, 0); mark(); }
      else if (e.key === 'Enter') { e.preventDefault(); palGo(sel); }
    });
  }

  // 8. Tables: click a header to sort; tables with 6+ rows get a filter box.
  function cellVal(tr, i) { var c = tr.children[i]; return c ? c.textContent.trim() : ''; }
  function num(s) { var n = parseFloat(s.replace(/[^0-9.\-]/g, '')); return isNaN(n) || !/\d/.test(s) ? null : n; }
  document.querySelectorAll('.tablewrap table').forEach(function (t) {
    var body = t.tBodies[0]; if (!body) return;
    var rows = Array.prototype.slice.call(body.rows), ths = t.tHead ? t.tHead.rows[0].cells : [];
    Array.prototype.forEach.call(ths, function (th, i) {
      if (!th.textContent.trim()) return;
      th.classList.add('sortable'); th.title = 'Click to sort';
      var asc = true;
      th.addEventListener('click', function () {
        var list = Array.prototype.slice.call(body.rows);
        list.sort(function (a, b) {
          var x = cellVal(a, i), y = cellVal(b, i), nx = num(x), ny = num(y);
          var r = (nx !== null && ny !== null) ? nx - ny : x.localeCompare(y);
          return asc ? r : -r;
        });
        asc = !asc; list.forEach(function (r) { body.appendChild(r); });
      });
    });
    var card = t.closest('.card');
    if (rows.length >= 6 && !(card && card.querySelector('.search-box'))) {
      var box = document.createElement('input');
      box.type = 'search'; box.placeholder = 'Filter this table…'; box.className = 'search-box';
      t.parentNode.parentNode.insertBefore(box, t.parentNode);
      box.addEventListener('input', function () {
        var q = box.value.toLowerCase();
        Array.prototype.forEach.call(body.rows, function (r) { r.style.display = r.textContent.toLowerCase().indexOf(q) >= 0 ? '' : 'none'; });
      });
    }
  });
})();
