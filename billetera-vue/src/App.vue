<script setup>
import { ref, onMounted } from 'vue';
import axios from 'axios';

// ATENCIÓN: Verificá que siga siendo tu puerto (5100, 5101, etc.)
const API_URL = 'http://localhost:5101/api/Transactions';

const transactions = ref([]);
const portfolio = ref({ detalle: [], total: 0 });
const errorMessage = ref('');
const successMessage = ref('');

const formData = ref({
  action: 'purchase',
  cryptoCode: 'btc',
  cryptoAmount: 0
});

// Traer historial
const fetchTransactions = async () => {
  try {
    const response = await axios.get(API_URL);
    transactions.value = response.data;
  } catch (error) {
    console.error("Error historial:", error);
  }
};

// Traer el resumen de la billetera
const fetchPortfolio = async () => {
  try {
    const response = await axios.get(`${API_URL}/portfolio`);
    portfolio.value = response.data;
  } catch (error) {
    console.error("Error portfolio:", error);
  }
};

// Refrescar toda la info junta
const refreshData = async () => {
  await fetchTransactions();
  await fetchPortfolio();
};

const submitTransaction = async () => {
  errorMessage.value = '';
  successMessage.value = '';
  if (formData.value.cryptoAmount <= 0) {
    errorMessage.value = 'La cantidad debe ser mayor a 0.';
    return;
  }
  try {
    await axios.post(API_URL, formData.value);
    successMessage.value = '¡Operación registrada con éxito!';
    formData.value.cryptoAmount = 0; 
    await refreshData(); 
  } catch (error) {
    errorMessage.value = error.response?.data || 'Error al conectar con el servidor.';
  }
};

const viewTransaction = async (id) => {
  try {
    const res = await axios.get(`${API_URL}/${id}`);
    const t = res.data;
    alert(`Detalles:\n\nID: ${t.id}\nOperación: ${t.action}\nCripto: ${t.cryptoCode.toUpperCase()}\nCantidad: ${t.cryptoAmount}\nARS: $${t.money}\nFecha: ${new Date(t.dateTime).toLocaleString()}`);
  } catch (error) {
    alert('Error al obtener detalles.');
  }
};

const editTransaction = async (id, currentMoney) => {
  const newMoney = prompt("Ingresá el nuevo monto en ARS:", currentMoney);
  if (newMoney !== null && newMoney.trim() !== '' && !isNaN(newMoney)) {
    try {
      await axios.patch(`${API_URL}/${id}`, { money: parseFloat(newMoney) });
      alert('Monto actualizado.');
      await refreshData();
    } catch (error) {
      alert('Error al editar.');
    }
  }
};

const deleteTransaction = async (id) => {
  if (confirm("¿Seguro que querés borrar esta transacción?")) {
    try {
      await axios.delete(`${API_URL}/${id}`);
      await refreshData();
    } catch (error) {
      alert('Error al borrar.');
    }
  }
};

onMounted(() => {
  refreshData();
});
</script>

<template>
  <div class="container">
    <h1>Billetera de Criptomonedas</h1>

    <div class="card summary-section">
      <h2>Estado Actual de tu Cartera</h2>
      <h1 class="total-money">$ {{ portfolio.total.toLocaleString('es-AR', { minimumFractionDigits: 2 }) }} ARS</h1>
      
      <table v-if="portfolio.detalle.length > 0">
        <thead>
          <tr>
            <th>Criptomoneda</th>
            <th>Cantidad Disponible</th>
            <th>Valor Actual (ARS)</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="item in portfolio.detalle" :key="item.criptomoneda">
            <td><strong>{{ item.criptomoneda }}</strong></td>
            <td>{{ item.cantidad }}</td>
            <td>$ {{ item.dinero.toLocaleString('es-AR', { minimumFractionDigits: 2 }) }}</td>
          </tr>
        </tbody>
      </table>
      <p v-else style="text-align: center; margin-top: 15px;">Tu cartera está vacía. ¡Hacé tu primera compra!</p>
    </div>

    <div class="card form-section">
      <h2>Registrar Operación</h2>
      <div class="form-group">
        <label>Tipo de Operación:</label>
        <select v-model="formData.action">
          <option value="purchase">Comprar</option>
          <option value="sale">Vender</option>
        </select>
      </div>
      <div class="form-group">
        <label>Criptomoneda:</label>
        <select v-model="formData.cryptoCode">
          <option value="btc">Bitcoin (BTC)</option>
          <option value="eth">Ethereum (ETH)</option>
          <option value="usdc">USDC</option>
        </select>
      </div>
      <div class="form-group">
        <label>Cantidad:</label>
        <input type="number" step="0.000001" v-model="formData.cryptoAmount" />
      </div>
      <button @click="submitTransaction" class="btn">Confirmar Operación</button>
      <p v-if="errorMessage" class="error">{{ errorMessage }}</p>
      <p v-if="successMessage" class="success">{{ successMessage }}</p>
    </div>

    <div class="card">
      <h2>Historial de Movimientos</h2>
      <div class="table-responsive">
        <table>
          <thead>
            <tr>
              <th>Fecha</th>
              <th>Operación</th>
              <th>Cripto</th>
              <th>Cantidad</th>
              <th>Total (ARS)</th>
              <th>Acciones</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="t in transactions" :key="t.id">
              <td>{{ new Date(t.dateTime).toLocaleString() }}</td>
              <td><span :class="t.action === 'purchase' ? 'badge-buy' : 'badge-sell'">{{ t.action === 'purchase' ? 'Compra' : 'Venta' }}</span></td>
              <td style="text-transform: uppercase;">{{ t.cryptoCode }}</td>
              <td>{{ t.cryptoAmount }}</td>
              <td>$ {{ t.money.toLocaleString('es-AR', { minimumFractionDigits: 2 }) }}</td>
              <td>
                <button class="btn-action view" @click="viewTransaction(t.id)">Ver</button>
                <button class="btn-action edit" @click="editTransaction(t.id, t.money)">Editar</button>
                <button class="btn-action delete" @click="deleteTransaction(t.id)">Borrar</button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
      <p v-if="transactions.length === 0">No hay movimientos registrados.</p>
    </div>
  </div>
</template>

<style scoped>
.container { max-width: 900px; margin: 0 auto; font-family: sans-serif; padding: 20px; }
h1 { text-align: center; color: #333; }
.card { border: 1px solid #ddd; padding: 20px; border-radius: 8px; margin-bottom: 20px; background: #f9f9f9; }
.summary-section { background: #e9ecef; border-left: 5px solid #007bff; }
.total-money { color: #28a745; font-size: 32px; margin: 10px 0 20px 0; text-align: center;}
.form-group { margin-bottom: 15px; }
label { display: block; font-weight: bold; margin-bottom: 5px; color: black; }
select, input { width: 100%; padding: 8px; box-sizing: border-box; }
.btn { background: #007bff; color: white; padding: 10px 15px; border: none; border-radius: 4px; cursor: pointer; width: 100%; font-size: 16px; font-weight: bold; }
.btn:hover { background: #0056b3; }
.table-responsive { overflow-x: auto; }
table { width: 100%; border-collapse: collapse; margin-top: 10px; text-align: left; }
th, td { border-bottom: 1px solid #ddd; padding: 10px; color: black; font-size: 14px;}
th { background-color: #eee; }
.badge-buy { background: #28a745; color: white; padding: 4px 8px; border-radius: 12px; font-size: 12px; font-weight: bold;}
.badge-sell { background: #dc3545; color: white; padding: 4px 8px; border-radius: 12px; font-size: 12px; font-weight: bold;}
.error { color: #dc3545; font-weight: bold; margin-top: 10px; }
.success { color: #28a745; font-weight: bold; margin-top: 10px; }
.btn-action { margin-right: 5px; padding: 5px 8px; border: none; border-radius: 4px; cursor: pointer; font-size: 12px; font-weight: bold; color: white; }
.btn-action.view { background-color: #17a2b8; }
.btn-action.view:hover { background-color: #117a8b; }
.btn-action.edit { background-color: #ffc107; color: black; }
.btn-action.edit:hover { background-color: #d39e00; }
.btn-action.delete { background-color: #dc3545; }
.btn-action.delete:hover { background-color: #bd2130; }
</style>