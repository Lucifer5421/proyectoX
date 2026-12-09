/* ============================================================================
 * SubastaWOW · Subastas WoW
 * QUÉ HACE: Web de la casa de subastas contra la API FastAPI.
 * DETALLE: login, registro, búsqueda, publicación, pujas, compra, correo y oro.
 * ========================================================================== */

const $ = (selector) => document.querySelector(selector);
const $$ = (selector) => Array.from(document.querySelectorAll(selector));

const state = {
  token: localStorage.getItem("token"),
  profile: null,
  items: {},
  characters: {},
  wallet: null,
  auctions: [],
  inventory: [],
  mail: [],
  myAuctions: [],
  myBids: [],
};

const els = {
  authView: $("#authView"),
  appView: $("#appView"),
  userBox: $("#userBox"),
  userName: $("#userName"),
  userGold: $("#userGold"),
  logoutBtn: $("#logoutBtn"),
  authError: $("#authError"),
  loginForm: $("#loginForm"),
  registerForm: $("#registerForm"),
  statGold: $("#statGold"),
  statLocked: $("#statLocked"),
  statTotal: $("#statTotal"),
  statMail: $("#statMail"),
  searchInput: $("#searchInput"),
  sortSelect: $("#sortSelect"),
  searchBtn: $("#searchBtn"),
  marketList: $("#marketList"),
  publishForm: $("#publishForm"),
  publishItem: $("#publishItem"),
  publishQuantity: $("#publishQuantity"),
  publishDuration: $("#publishDuration"),
  publishStart: $("#publishStart"),
  publishBuy: $("#publishBuy"),
  myAuctionsList: $("#myAuctionsList"),
  myBidsList: $("#myBidsList"),
  inventoryList: $("#inventoryList"),
  mailList: $("#mailList"),
  toast: $("#toast"),
};

/* ---------------------------------------------------------------------------
 * Utilidades
 * ------------------------------------------------------------------------- */
function fmt(value) {
  const number = Number(value || 0);
  return number.toLocaleString("es-ES", {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

function escapeHtml(value) {
  return String(value ?? "")
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;")
    .replaceAll("'", "&#039;");
}

function parseDate(value) {
  if (!value) return null;
  const text = String(value);
  const hasZone = /Z$|[+-]\d{2}:\d{2}$/.test(text);
  const date = new Date(hasZone ? text : `${text}Z`);
  return Number.isNaN(date.getTime()) ? null : date;
}

function formatDate(value) {
  const date = parseDate(value);
  if (!date) return "";
  return date.toLocaleString("es-ES", {
    dateStyle: "short",
    timeStyle: "short",
  });
}

function timeLeft(seconds) {
  if (seconds === null || seconds === undefined) return "sin fecha";
  if (seconds <= 0) return "vencida";
  const hours = Math.floor(seconds / 3600);
  const minutes = Math.floor((seconds % 3600) / 60);
  if (hours > 0) return `${hours} h ${minutes} min`;
  return `${minutes} min`;
}

function rarityLabel(rarity) {
  return String(rarity || "comun").replaceAll("_", " ");
}

function toast(message, isError = false) {
  els.toast.textContent = message;
  els.toast.classList.toggle("error", Boolean(isError));
  els.toast.classList.remove("hidden");
  window.clearTimeout(toast._timer);
  toast._timer = window.setTimeout(() => {
    els.toast.classList.add("hidden");
  }, 4200);
}

/* ---------------------------------------------------------------------------
 * API
 * ------------------------------------------------------------------------- */
async function api(path, options = {}) {
  const headers = { ...(options.headers || {}) };
  if (state.token) headers.Authorization = `Bearer ${state.token}`;

  let body = options.body;
  if (body && typeof body !== "string") {
    headers["Content-Type"] = "application/json";
    body = JSON.stringify(body);
  }

  const response = await fetch(path, { ...options, headers, body });
  const text = await response.text();
  let data = null;
  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = text;
    }
  }

  if (!response.ok) {
    if (response.status === 401 && state.token) {
      logout();
    }
    const detail = data && data.detail ? data.detail : `Error ${response.status}`;
    throw new Error(
      typeof detail === "string" ? detail : JSON.stringify(detail)
    );
  }
  return data;
}

/* ---------------------------------------------------------------------------
 * Navegación y cabecera
 * ------------------------------------------------------------------------- */
function showAuth() {
  els.authView.classList.remove("hidden");
  els.appView.classList.add("hidden");
  els.userBox.classList.add("hidden");
}

function showApp() {
  els.authView.classList.add("hidden");
  els.appView.classList.remove("hidden");
  els.userBox.classList.remove("hidden");
}

function updateHeader() {
  if (!state.profile) return;
  const personaje = state.profile.personaje;
  els.userName.textContent = `${personaje.nombre} · ${personaje.clase}`;
  const gold = state.wallet ? state.wallet.oro : personaje.oro;
  els.userGold.textContent = `${fmt(gold)} oro`;
}

function updateStats() {
  const gold = state.wallet
    ? state.wallet.oro
    : state.profile
      ? state.profile.personaje.oro
      : 0;
  const locked = state.wallet ? state.wallet.oro_retenido : 0;
  const total = state.wallet ? state.wallet.oro_total : gold;
  const pendientes = state.mail.filter(
    (correo) => correo.estado === "pendiente" || correo.estado === "leido"
  ).length;

  els.statGold.textContent = fmt(gold);
  els.statLocked.textContent = fmt(locked);
  els.statTotal.textContent = fmt(total);
  els.statMail.textContent = String(pendientes);
}

function setAuthTab(tab) {
  $$("[data-auth-tab]").forEach((button) => {
    button.classList.toggle("active", button.dataset.authTab === tab);
  });
  els.loginForm.classList.toggle("hidden", tab !== "login");
  els.registerForm.classList.toggle("hidden", tab !== "register");
  els.authError.textContent = "";
}

function switchTab(tab) {
  $$(".tab").forEach((button) => {
    button.classList.toggle("active", button.dataset.tab === tab);
  });
  $$(".panel").forEach((panel) => {
    panel.classList.toggle("hidden", panel.id !== `tab-${tab}`);
  });
}

function logout() {
  state.token = null;
  state.profile = null;
  state.wallet = null;
  state.auctions = [];
  state.inventory = [];
  state.mail = [];
  state.myAuctions = [];
  state.myBids = [];
  localStorage.removeItem("token");
  showAuth();
}

/* ---------------------------------------------------------------------------
 * Render
 * ------------------------------------------------------------------------- */
function renderMarket() {
  if (!state.auctions.length) {
    els.marketList.innerHTML =
      '<p class="empty">No hay subastas activas con esos filtros.</p>';
    return;
  }

  const me = state.profile ? state.profile.personaje.id_personaje : null;

  els.marketList.innerHTML = state.auctions
    .map((subasta) => {
      const item = state.items[subasta.id_item] || {
        nombre: `Ítem ${subasta.id_item}`,
        rareza: "comun",
      };
      const vendedor = state.characters[subasta.id_vendedor];
      const nombreVendedor = vendedor
        ? vendedor.nombre
        : `Personaje ${subasta.id_vendedor}`;
      const esMia = me === subasta.id_vendedor;
      const minimo = (Number(subasta.puja_actual) + 0.01).toFixed(2);
      const compra = subasta.precio_compra_directa;

      const acciones = esMia
        ? '<p class="tag">Tu publicación</p>'
        : `
          <div class="auction-actions">
            <input class="bid-input" id="bid-${subasta.id_subasta}" type="number"
              min="${minimo}" step="0.01" value="${minimo}"
              aria-label="Monto de la puja">
            <button class="btn btn-primary btn-small" type="button"
              data-action="bid" data-id="${subasta.id_subasta}">Pujar</button>
            ${
              compra
                ? `<button class="btn btn-small" type="button"
                    data-action="buy" data-id="${subasta.id_subasta}"
                    data-price="${compra}">Comprar ya</button>`
                : ""
            }
          </div>`;

      return `
        <article class="auction-card">
          <div class="auction-head">
            <h3>${escapeHtml(item.nombre)}</h3>
            <span class="badge ${escapeHtml(item.rareza)}">${escapeHtml(
              rarityLabel(item.rareza)
            )}</span>
          </div>
          <p class="buy-price">Vendedor: ${escapeHtml(nombreVendedor)}</p>
          <div class="price">
            <span>Puja actual</span>
            <strong>${fmt(subasta.puja_actual)}</strong>
          </div>
          <div class="meta">
            <span>Cierra en ${timeLeft(subasta.tiempo_restante)}</span>
            <span>Nivel ${escapeHtml(state.items[subasta.id_item]?.nivel_requerido ?? "—")}</span>
          </div>
          ${
            compra
              ? `<p class="buy-price">Compra directa: <b>${fmt(compra)}</b></p>`
              : ""
          }
          ${acciones}
        </article>`;
    })
    .join("");
}

function renderInventory() {
  if (!state.inventory.length) {
    els.inventoryList.innerHTML =
      '<p class="empty">Tu inventario está vacío. Compra o cobra un correo para recibir ítems.</p>';
    return;
  }

  els.inventoryList.innerHTML = state.inventory
    .map(
      (item) => `
      <article class="data-card">
        <div class="auction-head">
          <h3>${escapeHtml(item.nombre)}</h3>
          <span class="badge ${escapeHtml(item.rareza)}">${escapeHtml(
            rarityLabel(item.rareza)
          )}</span>
        </div>
        <div class="meta">
          <span>Cantidad: <b>${item.cantidad}</b></span>
          <span>Nivel requerido: ${item.nivel_requerido}</span>
        </div>
        <p class="buy-price">Precio base del vendedor: ${fmt(item.precio_base)}</p>
        <button class="btn btn-small" type="button"
          data-action="publish" data-item="${item.id_item}">Publicar este ítem</button>
      </article>`
    )
    .join("");
}

function syncPublishQuantity() {
  const id = Number(els.publishItem.value);
  const item = state.inventory.find((row) => row.id_item === id);
  if (item) {
    els.publishQuantity.max = String(item.cantidad);
    if (Number(els.publishQuantity.value) > item.cantidad) {
      els.publishQuantity.value = String(item.cantidad);
    }
  }
}

function renderPublishSelect() {
  const submit = els.publishForm.querySelector('button[type="submit"]');
  if (!state.inventory.length) {
    els.publishItem.innerHTML =
      '<option value="">No tienes ítems para publicar</option>';
    els.publishItem.disabled = true;
    submit.disabled = true;
    return;
  }
  els.publishItem.disabled = false;
  submit.disabled = false;
  els.publishItem.innerHTML = state.inventory
    .map(
      (item) =>
        `<option value="${item.id_item}">${escapeHtml(item.nombre)} (x${item.cantidad})</option>`
    )
    .join("");
  syncPublishQuantity();
}

function renderMyAuctions() {
  if (!state.myAuctions.length) {
    els.myAuctionsList.innerHTML =
      '<p class="empty">Todavía no publicaste ninguna subasta.</p>';
    return;
  }

  els.myAuctionsList.innerHTML = state.myAuctions
    .map(
      (subasta) => `
      <article class="auction-card">
        <div class="auction-head">
          <h3>${escapeHtml(subasta.item_nombre)}</h3>
          <span class="badge ${escapeHtml(subasta.estado)}">${escapeHtml(
            subasta.estado
          )}</span>
        </div>
        <div class="price">
          <span>Puja actual</span>
          <strong>${fmt(subasta.puja_actual)}</strong>
        </div>
        <div class="meta">
          <span>Cantidad: ${subasta.cantidad}</span>
          <span>${
            subasta.estado === "activa"
              ? `Cierra en ${timeLeft(subasta.tiempo_restante)}`
              : `Inicio: ${formatDate(subasta.fecha_inicio)}`
          }</span>
        </div>
        ${
          subasta.precio_compra_directa
            ? `<p class="buy-price">Compra directa: <b>${fmt(
                subasta.precio_compra_directa
              )}</b></p>`
            : ""
        }
        ${
          subasta.estado === "activa"
            ? `<button class="btn btn-danger btn-small" type="button"
                data-action="cancel" data-id="${subasta.id_subasta}">Cancelar subasta</button>`
            : ""
        }
      </article>`
    )
    .join("");
}

function renderMyBids() {
  if (!state.myBids.length) {
    els.myBidsList.innerHTML =
      '<p class="empty">Todavía no hiciste ninguna puja.</p>';
    return;
  }

  els.myBidsList.innerHTML = state.myBids
    .map(
      (puja) => `
      <article class="data-card">
        <div class="auction-head">
          <h3>${escapeHtml(puja.item_nombre)}</h3>
          <span class="badge ${escapeHtml(puja.estado)}">${escapeHtml(
            puja.estado
          )}</span>
        </div>
        <div class="price">
          <span>Tu puja</span>
          <strong>${fmt(puja.monto)}</strong>
        </div>
        <div class="meta">
          <span>Subasta: ${escapeHtml(puja.subasta_estado)}</span>
          <span>Cierra en ${timeLeft(
            Math.max(
              0,
              Math.floor(
                ((parseDate(puja.subasta_fecha_fin)?.getTime() || 0) - Date.now()) / 1000
              )
            )
          )}</span>
        </div>
        <p class="buy-price">Puja actual de la subasta: <b>${fmt(
          puja.subasta_puja_actual
        )}</b></p>
      </article>`
    )
    .join("");
}

function renderMail() {
  if (!state.mail.length) {
    els.mailList.innerHTML =
      '<p class="empty">No tienes correos. Las compras y devoluciones llegan aquí.</p>';
    return;
  }

  els.mailList.innerHTML = state.mail
    .map((correo) => {
      const reclamable =
        correo.estado === "pendiente" || correo.estado === "leido";
      const contenido = correo.id_item
        ? `${escapeHtml(correo.item_nombre || `Ítem ${correo.id_item}`)} × ${correo.cantidad}`
        : `${fmt(correo.oro)} oro`;

      return `
        <article class="data-card">
          <div class="auction-head">
            <h3>${escapeHtml(correo.asunto)}</h3>
            <span class="badge ${escapeHtml(correo.estado)}">${escapeHtml(
              correo.estado
            )}</span>
          </div>
          <div class="price">
            <span>Contenido</span>
            <strong>${contenido}</strong>
          </div>
          <div class="meta">
            <span>Recibido: ${formatDate(correo.fecha)}</span>
          </div>
          ${
            reclamable
              ? `<button class="btn btn-primary btn-small" type="button"
                  data-action="claim" data-id="${correo.id_correo}">Cobrar correo</button>`
              : ""
          }
        </article>`;
    })
    .join("");
}

function renderAll() {
  updateHeader();
  updateStats();
  renderMarket();
  renderInventory();
  renderPublishSelect();
  renderMyAuctions();
  renderMyBids();
  renderMail();
}

/* ---------------------------------------------------------------------------
 * Carga de datos
 * ------------------------------------------------------------------------- */
async function loadProfile() {
  state.profile = await api("/users/me");
  updateHeader();
}

async function loadCatalog() {
  const [items, characters] = await Promise.all([
    api("/inventory/items"),
    api("/auth/characters"),
  ]);
  state.items = Object.fromEntries(items.map((item) => [item.id_item, item]));
  state.characters = Object.fromEntries(
    characters.map((personaje) => [personaje.id_personaje, personaje])
  );
}

async function loadWallet() {
  state.wallet = await api("/users/me/wallet");
}

async function loadMarket() {
  const params = new URLSearchParams();
  const query = els.searchInput.value.trim();
  if (query) params.set("q", query);
  if (els.sortSelect.value) params.set("sort", els.sortSelect.value);
  state.auctions = await api(`/auctions/?${params.toString()}`);
}

async function loadInventory() {
  state.inventory = await api("/users/me/inventory");
}

async function loadMail() {
  state.mail = await api("/users/me/mail");
}

async function loadMyAuctions() {
  state.myAuctions = await api("/users/me/auctions");
}

async function loadMyBids() {
  state.myBids = await api("/users/me/bids");
}

async function loadAll() {
  await Promise.all([
    loadWallet(),
    loadMarket(),
    loadInventory(),
    loadMail(),
    loadMyAuctions(),
    loadMyBids(),
  ]);
  renderAll();
}

async function afterLogin() {
  showApp();
  await loadProfile();
  await loadCatalog();
  await loadAll();
}

/* ---------------------------------------------------------------------------
 * Acciones
 * ------------------------------------------------------------------------- */
async function handleLogin(event) {
  event.preventDefault();
  els.authError.textContent = "";
  try {
    const data = await api("/auth/sessions", {
      method: "POST",
      body: {
        email: $("#loginEmail").value.trim(),
        password: $("#loginPassword").value,
      },
    });
    state.token = data.access_token;
    localStorage.setItem("token", state.token);
    await afterLogin();
    toast(`Bienvenido, ${state.profile.personaje.nombre}.`);
  } catch (error) {
    els.authError.textContent = error.message;
  }
}

async function handleRegister(event) {
  event.preventDefault();
  els.authError.textContent = "";
  try {
    const data = await api("/auth/register", {
      method: "POST",
      body: {
        nombre: $("#registerName").value.trim(),
        email: $("#registerEmail").value.trim(),
        password: $("#registerPassword").value,
        personaje: $("#registerCharacter").value.trim(),
        nivel: Number($("#registerLevel").value),
        clase: $("#registerClass").value.trim() || "Aventurero",
      },
    });
    state.token = data.access_token;
    localStorage.setItem("token", state.token);
    await afterLogin();
    toast("Cuenta creada. Recibiste 1000 de oro.");
  } catch (error) {
    els.authError.textContent = error.message;
  }
}

async function handlePublish(event) {
  event.preventDefault();
  if (!state.inventory.length) {
    toast("No tienes ítems para publicar.", true);
    return;
  }

  const idItem = Number(els.publishItem.value);
  const cantidad = Number(els.publishQuantity.value);
  const salida = Number(els.publishStart.value);
  const compra = els.publishBuy.value ? Number(els.publishBuy.value) : null;
  const duracion = Number(els.publishDuration.value);

  if (!idItem || cantidad < 1) {
    toast("Elige un ítem y una cantidad válida.", true);
    return;
  }
  if (!salida || salida <= 0) {
    toast("El precio de salida debe ser mayor que 0.", true);
    return;
  }
  if (compra !== null && compra <= 0) {
    toast("La compra directa debe ser mayor que 0.", true);
    return;
  }

  const body = {
    id_item: idItem,
    cantidad,
    precio_salida: salida,
    duracion_horas: duracion,
  };
  if (compra !== null) body.precio_compra_directa = compra;

  const submit = els.publishForm.querySelector('button[type="submit"]');
  submit.disabled = true;
  try {
    await api("/auctions/", { method: "POST", body });
    toast("Subasta publicada. El depósito del 5 % fue cobrado.");
    els.publishForm.reset();
    els.publishDuration.value = "24";
    await loadAll();
    switchTab("myAuctions");
  } catch (error) {
    toast(error.message, true);
  } finally {
    submit.disabled = false;
  }
}

async function handleMarketAction(event) {
  const button = event.target.closest("button[data-action]");
  if (!button) return;
  const id = Number(button.dataset.id);
  button.disabled = true;

  try {
    if (button.dataset.action === "bid") {
      const input = document.getElementById(`bid-${id}`);
      const monto = Number(input.value);
      if (!monto || monto <= 0) {
        throw new Error("Escribe un monto de puja válido.");
      }
      await api(`/auctions/${id}/bids`, {
        method: "POST",
        body: { monto },
      });
      toast("Puja realizada. El oro quedó retenido.");
    } else if (button.dataset.action === "buy") {
      const precio = Number(button.dataset.price);
      if (!window.confirm(`¿Comprar ya por ${fmt(precio)} oro?`)) {
        return;
      }
      await api(`/auctions/${id}/buy`, { method: "POST", body: {} });
      toast("Compra realizada. El ítem llegó a tu correo.");
      await loadAll();
      switchTab("mail");
      return;
    }
    await loadAll();
  } catch (error) {
    toast(error.message, true);
  } finally {
    button.disabled = false;
  }
}

async function handleMyAuctionsAction(event) {
  const button = event.target.closest('button[data-action="cancel"]');
  if (!button) return;
  const id = Number(button.dataset.id);
  if (!window.confirm("¿Cancelar esta subasta? Se reembolsan las pujas.")) {
    return;
  }
  button.disabled = true;
  try {
    await api(`/auctions/${id}/cancel`, { method: "POST", body: {} });
    toast("Subasta cancelada. El ítem volvió a tu inventario.");
    await loadAll();
  } catch (error) {
    toast(error.message, true);
  } finally {
    button.disabled = false;
  }
}

async function handleMailAction(event) {
  const button = event.target.closest('button[data-action="claim"]');
  if (!button) return;
  const id = Number(button.dataset.id);
  button.disabled = true;
  try {
    await api(`/users/me/mail/${id}/claim`, { method: "POST" });
    toast("Correo cobrado. Revisa tu inventario y tu oro.");
    await loadAll();
  } catch (error) {
    toast(error.message, true);
  } finally {
    button.disabled = false;
  }
}

function handleInventoryAction(event) {
  const button = event.target.closest('button[data-action="publish"]');
  if (!button) return;
  const idItem = Number(button.dataset.item);
  switchTab("publish");
  els.publishItem.value = String(idItem);
  syncPublishQuantity();
  const item = state.inventory.find((row) => row.id_item === idItem);
  if (item) {
    els.publishStart.value = Number(item.precio_base || 0).toFixed(2);
    els.publishStart.focus();
  }
}

/* ---------------------------------------------------------------------------
 * Eventos e inicio
 * ------------------------------------------------------------------------- */
function wireEvents() {
  $$("[data-auth-tab]").forEach((button) => {
    button.addEventListener("click", () =>
      setAuthTab(button.dataset.authTab)
    );
  });

  els.loginForm.addEventListener("submit", handleLogin);
  els.registerForm.addEventListener("submit", handleRegister);
  els.logoutBtn.addEventListener("click", logout);

  $$(".tab").forEach((button) => {
    button.addEventListener("click", () => switchTab(button.dataset.tab));
  });

  const buscar = async () => {
    try {
      await loadMarket();
      renderMarket();
    } catch (error) {
      toast(error.message, true);
    }
  };
  els.searchBtn.addEventListener("click", buscar);
  els.sortSelect.addEventListener("change", buscar);
  els.searchInput.addEventListener("keydown", (event) => {
    if (event.key === "Enter") {
      event.preventDefault();
      buscar();
    }
  });

  els.publishForm.addEventListener("submit", handlePublish);
  els.publishItem.addEventListener("change", syncPublishQuantity);
  els.marketList.addEventListener("click", handleMarketAction);
  els.myAuctionsList.addEventListener("click", handleMyAuctionsAction);
  els.mailList.addEventListener("click", handleMailAction);
  els.inventoryList.addEventListener("click", handleInventoryAction);
}

function init() {
  wireEvents();
  if (!state.token) {
    showAuth();
    return;
  }
  afterLogin().catch((error) => {
    toast(error.message, true);
  });
}

init();
