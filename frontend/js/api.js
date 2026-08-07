// Central API helper — point this to your running backend.
const API_BASE_URL = "https://localhost:7070/api";

async function apiFetch(path, { method = "GET", body, auth = false } = {}) {
  const headers = { "Content-Type": "application/json" };
  if (auth) {
    const token = localStorage.getItem("token");
    if (token) headers["Authorization"] = `Bearer ${token}`;
  }

  const res = await fetch(`${API_BASE_URL}${path}`, {
    method,
    headers,
    body: body ? JSON.stringify(body) : undefined
  });

  let data = null;
  try { data = await res.json(); } catch (_) { /* no body */ }

  if (!res.ok) {
    const message = (data && data.message) || `Request failed (${res.status})`;
    throw new Error(message);
  }
  return data;
}

function showMessage(el, text, type = "error") {
  el.textContent = text;
  el.className = `msg ${type}`;
}

function getQueryParam(name) {
  return new URLSearchParams(window.location.search).get(name);
}

function requireAuth() {
  const token = localStorage.getItem("token");
  if (!token) {
    window.location.href = "login.html";
  }
}

function logout() {
  localStorage.removeItem("token");
  localStorage.removeItem("customerId");
  localStorage.removeItem("fullName");
  localStorage.removeItem("role");
  window.location.href = "login.html";
}
