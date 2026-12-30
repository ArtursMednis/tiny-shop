const form = document.querySelector('#form');
const message = document.querySelector('#message');
const tbody = document.querySelector('#orders');

async function call(path, options) {
  const response = await fetch(`/api${path}`, options);
  if (!response.ok) throw new Error(`The API answered ${response.status} ${response.statusText}`);
  return response.json();
}

async function refresh() {
  const orders = await call('/orders');
  tbody.replaceChildren(...orders.map(o => {
    const row = document.createElement('tr');
    for (const value of [o.product, o.quantity, o.status, new Date(o.createdAt).toLocaleString()]) {
      row.insertCell().textContent = value;
    }
    return row;
  }));
}

async function run(action) {
  message.textContent = '';
  try { await action(); } catch (error) { message.textContent = error.message; }
}

form.addEventListener('submit', event => {
  event.preventDefault();
  const data = new FormData(form);
  run(async () => {
    await call('/orders', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ product: data.get('product'), quantity: Number(data.get('quantity')) })
    });
    form.reset();
    await refresh();
  });
});

run(refresh);
