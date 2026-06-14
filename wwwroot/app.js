//const BASE = 'http://localhost:5112/api';
const BASE = window.location.hostname === "localhost"
  ? "http://localhost:5112/api"
  : "/api";
const COLORS = ['#6c63ff','#ff6584','#43e97b','#f7c948','#4ecdc4','#ff9f43'];
let chart;

// ── Auth Guard ──
const token = localStorage.getItem('token');
if (!token) window.location.href = 'index.html';

function authHeaders() {
  return {
    'Content-Type': 'application/json',
    'Authorization': `Bearer ${token}`
  };
}

function logout() {
  localStorage.clear();
  window.location.href = 'index.html';
}

// ── Set user info in sidebar ──
const userEmail = localStorage.getItem('email') || '';
document.getElementById('userEmail').textContent = userEmail;
document.getElementById('userAvatar').textContent = userEmail[0]?.toUpperCase() || 'U';

// ── Form toggle ──
function toggleForm() {
  document.getElementById('formPanel').classList.toggle('open');
}

// ── Add Expense ──
async function addExpense() {
  const amount   = parseFloat(document.getElementById('amount').value);
  const category = document.getElementById('category').value.trim();
  const note     = document.getElementById('note').value.trim();
  const dateVal  = document.getElementById('date').value;

  if (!amount || !category) {
    alert('Amount and Category are required'); return;
  }

  const res = await fetch(`${BASE}/expenses`, {
    method: 'POST',
    headers: authHeaders(),
    body: JSON.stringify({
      amount, category, note,
      date: new Date(dateVal || Date.now()).toISOString()
    })
  });

  if (res.status === 401) { logout(); return; }

  // Clear fields
  document.getElementById('amount').value   = '';
  document.getElementById('category').value = '';
  document.getElementById('note').value     = '';

  // Show saved flash
  const msg = document.getElementById('formMsg');
  msg.style.display = 'inline';
  setTimeout(() => { msg.style.display = 'none'; }, 2000);

  loadExpenses();
}

// ── Load All Expenses ──
async function loadExpenses() {
  const res = await fetch(`${BASE}/expenses`, { headers: authHeaders() });
  if (res.status === 401) { logout(); return; }
  const data = await res.json();
  renderTable(data);
  loadTotal();
  loadChart();
}

// ── Render Table ──
function renderTable(data) {
  const tbody  = document.getElementById('expenseTable');
  const empty  = document.getElementById('emptyState');
  const badge  = document.getElementById('expenseCount');

  badge.textContent = `${data.length} ${data.length === 1 ? 'entry' : 'entries'}`;
  tbody.innerHTML = '';

  if (!data.length) { empty.style.display = 'flex'; return; }
  empty.style.display = 'none';

  data.forEach(e => {
    const tr = document.createElement('tr');
    tr.innerHTML = `
      <td class="amount-cell">₹${Number(e.amount).toLocaleString('en-IN')}</td>
      <td><span class="cat-badge">${e.category}</span></td>
      <td style="color:var(--muted)">${e.note || '—'}</td>
      <td style="color:var(--muted)">${new Date(e.date).toLocaleDateString('en-IN',{day:'2-digit',month:'short',year:'numeric'})}</td>
      <td><button class="btn-delete" onclick="deleteExpense(${e.id})">✕ Delete</button></td>
    `;
    tbody.appendChild(tr);
  });
}

// ── Delete ──
async function deleteExpense(id) {
  if (!confirm('Delete this expense?')) return;
  const res = await fetch(`${BASE}/expenses/${id}`, {
    method: 'DELETE', headers: authHeaders()
  });
  if (res.status === 401) { logout(); return; }
  loadExpenses();
}

// ── Total ──
async function loadTotal() {
  const res = await fetch(`${BASE}/expenses/total`, { headers: authHeaders() });
  const total = await res.json();
  document.getElementById('totalAmount').textContent =
    Number(total).toLocaleString('en-IN');
}

// ── Chart ──
async function loadChart() {
  const res = await fetch(`${BASE}/expenses/summary`, { headers: authHeaders() });
  const response = await res.json();
  const data = response.data;
  if (!data || !Array.isArray(data) || !data.length) {
    if (chart) { chart.destroy(); chart = null; }
    document.getElementById('chartLegend').innerHTML = '';
    return;
  }
  renderChart(data.map(x => x.category), data.map(x => x.total));
}

function renderChart(labels, values) {
  const ctx = document.getElementById('expenseChart').getContext('2d');
  if (chart) chart.destroy();

  chart = new Chart(ctx, {
    type: 'doughnut',
    data: {
      labels,
      datasets: [{
        data: values,
        backgroundColor: COLORS,
        borderWidth: 0,
        hoverOffset: 4
      }]
    },
    options: {
      cutout: '65%',
      plugins: {
        legend: { display: false },
        tooltip: {
          callbacks: {
            label: ctx => ` ₹${Number(ctx.parsed).toLocaleString('en-IN')}`
          }
        }
      }
    }
  });

  document.getElementById('chartLegend').innerHTML = labels.map((l, i) => `
    <div class="legend-item">
      <span class="legend-dot" style="background:${COLORS[i % COLORS.length]}"></span>
      <span>${l}</span>
      <span style="margin-left:auto;color:var(--text)">₹${Number(values[i]).toLocaleString('en-IN')}</span>
    </div>
  `).join('');
}

// ── Month Filter ──
function filterByMonth() {
  const value = document.getElementById('monthFilter').value;
  if (!value) return;
  const [year, month] = value.split('-');

  $.ajax({
    url: `${BASE}/expenses/by-month?year=${year}&month=${month}`,
    type: 'GET',
    headers: { 'Authorization': `Bearer ${token}` },
    success: function(response) {
      const data = response.data;
      renderTable(data);

      let total = 0;
      const grouped = {};
      data.forEach(e => {
        total += e.amount;
        grouped[e.category] = (grouped[e.category] || 0) + e.amount;
      });

      document.getElementById('totalAmount').textContent =
        Number(total).toLocaleString('en-IN');

      if (Object.keys(grouped).length) {
        renderChart(Object.keys(grouped), Object.values(grouped));
      }
    },
    error: err => {
      if (err.status === 401) logout();
    }
  });
}

function clearFilter() {
  document.getElementById('monthFilter').value = '';
  loadExpenses();
}

// ── Init ──
loadExpenses();