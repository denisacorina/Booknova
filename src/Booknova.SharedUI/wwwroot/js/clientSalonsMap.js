let map = null;
let markers = new Map();
let markerLayer = null;
let userMarker = null;
let leafletReady = null;
let markerClusterReady = null;
let dotNetRef = null;

function ensureLeaflet() {
  if (window.L) return Promise.resolve(window.L);
  if (leafletReady) return leafletReady;

  leafletReady = new Promise((resolve, reject) => {
    const cssId = "leaflet-css";
    if (!document.getElementById(cssId)) {
      const link = document.createElement("link");
      link.id = cssId;
      link.rel = "stylesheet";
      link.href = "https://unpkg.com/leaflet@1.9.4/dist/leaflet.css";
      document.head.appendChild(link);
    }

    const style = document.createElement("style");
    style.textContent = `
      .leaflet-popup-content-wrapper {
        background: #FFFFFF;
        border-radius: 14px;
        box-shadow: 0 8px 32px rgba(14,61,44,0.15), 0 2px 8px rgba(14,61,44,0.08);
        border: 1px solid rgba(184,153,104,0.2);
        padding: 0;
        overflow: hidden;
      }
      .leaflet-popup-content {
        margin: 0;
        padding: 14px 16px;
        min-width: 160px;
      }
      .leaflet-popup-tip-container { display: none; }
      .leaflet-popup-close-button {
        color: #6B7567 !important;
        font-size: 18px !important;
        top: 8px !important;
        right: 10px !important;
      }
      .leaflet-popup-close-button:hover { color: #0E3D2C !important; }
      .bn-map-popup-name {
        font-family: 'Plus Jakarta Sans', system-ui, sans-serif;
        font-size: 13px;
        font-weight: 800;
        color: #14201A;
        margin-bottom: 4px;
        white-space: nowrap;
      }
      .bn-map-popup-rating {
        font-size: 12px;
        color: #B89968;
        font-weight: 600;
        display: flex;
        align-items: center;
        gap: 3px;
      }
      .bn-map-popup-book {
        display: block;
        margin-top: 10px;
        padding: 7px 14px;
        background: #0E3D2C;
        color: #E8D6AC;
        border-radius: 8px;
        font-size: 12px;
        font-weight: 700;
        text-align: center;
        cursor: pointer;
        border: 1px solid rgba(232,214,172,0.28);
        text-decoration: none;
        font-family: 'Inter', system-ui, sans-serif;
        transition: background 0.15s;
      }
      .bn-map-popup-book:hover { background: #14573F; }
      .leaflet-control-zoom {
        border: none !important;
        box-shadow: 0 4px 14px rgba(14,61,44,0.12) !important;
        border-radius: 10px !important;
        overflow: hidden;
      }
      .leaflet-control-zoom a {
        background: #FFFFFF !important;
        color: #14201A !important;
        border-bottom: 1px solid #F0EADB !important;
        font-size: 16px !important;
        line-height: 26px !important;
        width: 28px !important;
        height: 28px !important;
      }
      .leaflet-control-zoom a:hover { background: #F5F0E8 !important; color: #0E3D2C !important; }
      .leaflet-control-zoom-in { border-radius: 0 !important; }
      .leaflet-control-zoom-out { border-radius: 0 !important; border-bottom: none !important; }
      .leaflet-control-attribution {
        background: rgba(255,255,255,0.75) !important;
        font-size: 10px !important;
        color: #A09886 !important;
        border-radius: 6px 0 0 0 !important;
      }
      .marker-cluster-small, .marker-cluster-medium, .marker-cluster-large {
        background: rgba(232,214,172,0.25) !important;
      }
      .marker-cluster-small div, .marker-cluster-medium div, .marker-cluster-large div {
        background: #0E3D2C !important;
        color: #E8D6AC !important;
        font-family: 'Plus Jakarta Sans', system-ui, sans-serif;
        font-weight: 800;
        font-size: 12px;
      }
    `;
    document.head.appendChild(style);

    const script = document.createElement("script");
    script.src = "https://unpkg.com/leaflet@1.9.4/dist/leaflet.js";
    script.async = true;
    script.onload = () => resolve(window.L);
    script.onerror = () => reject(new Error("Failed to load Leaflet"));
    document.head.appendChild(script);
  });

  return leafletReady;
}

async function geocode(query) {
  const key = `bn_geo_${query}`;
  const cached = localStorage.getItem(key);
  if (cached) {
    try { return JSON.parse(cached); } catch {}
  }

  const url = `https://nominatim.openstreetmap.org/search?format=json&limit=1&q=${encodeURIComponent(query)}`;
  const res = await fetch(url, { headers: { "Accept-Language": "en" } });
  if (!res.ok) return null;
  const data = await res.json();
  if (!Array.isArray(data) || data.length === 0) return null;

  const result = { lat: Number(data[0].lat), lng: Number(data[0].lon) };
  localStorage.setItem(key, JSON.stringify(result));
  return result;
}

function ensureMarkerCluster() {
  if (window.L && window.L.markerClusterGroup) return Promise.resolve();
  if (markerClusterReady) return markerClusterReady;

  markerClusterReady = new Promise((resolve, reject) => {
    const cssId = "leaflet-markercluster-css";
    if (!document.getElementById(cssId)) {
      const link = document.createElement("link");
      link.id = cssId;
      link.rel = "stylesheet";
      link.href = "https://unpkg.com/leaflet.markercluster@1.5.3/dist/MarkerCluster.css";
      document.head.appendChild(link);
      const link2 = document.createElement("link");
      link2.rel = "stylesheet";
      link2.href = "https://unpkg.com/leaflet.markercluster@1.5.3/dist/MarkerCluster.Default.css";
      document.head.appendChild(link2);
    }

    const script = document.createElement("script");
    script.src = "https://unpkg.com/leaflet.markercluster@1.5.3/dist/leaflet.markercluster.js";
    script.async = true;
    script.onload = () => resolve();
    script.onerror = () => reject(new Error("Failed to load MarkerCluster"));
    document.head.appendChild(script);
  });

  return markerClusterReady;
}

function markerHtml(price, isActive) {
  const bg = isActive
    ? "linear-gradient(135deg,#072418 0%,#0E3D2C 50%,#14573F 100%)"
    : "#FFFFFF";
  const fg = isActive ? "#E8D6AC" : "#14201A";
  const shadow = isActive
    ? "0 6px 20px rgba(14,61,44,0.4), 0 2px 6px rgba(14,61,44,0.2)"
    : "0 4px 14px rgba(20,32,26,0.14), 0 1px 4px rgba(20,32,26,0.08)";
  const border = isActive
    ? "1px solid rgba(232,214,172,0.35)"
    : "1px solid rgba(229,222,204,0.9)";
  const scale = isActive ? "scale(1.08)" : "scale(1)";
  return `
    <div style="
      display:inline-flex; align-items:center; gap:4px;
      padding:5px 11px; border-radius:999px;
      background:${bg}; color:${fg};
      font-size:12px; font-weight:800;
      font-family:'Plus Jakarta Sans',system-ui,sans-serif;
      border:${border}; box-shadow:${shadow};
      transform:${scale}; transition:all 0.18s;
      white-space:nowrap; letter-spacing:0.2px;
    ">
      ${isActive ? `<span style="font-size:10px;opacity:0.75;">✦</span>` : ""}
      ${price}
    </div>`;
}

function iconFor(price, isActive) {
  return L.divIcon({
    className: "",
    html: markerHtml(price, isActive),
    iconAnchor: [28, 16]
  });
}

function popupHtml(name, rating, id) {
  return `
    <div class="bn-map-popup-name">${name}</div>
    <div class="bn-map-popup-rating">
      <svg width="11" height="11" viewBox="0 0 24 24" fill="#B89968" stroke="none"><polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/></svg>
      ${rating}
    </div>
    <button class="bn-map-popup-book" onclick="window.__bnMapSelect && window.__bnMapSelect('${id}')">Book now</button>`;
}

export async function syncMap(points, activeId) {
  const L = await ensureLeaflet();
  await ensureMarkerCluster();
  const host = document.getElementById("client-salons-map");
  if (!host) return;

  if (!map) {
    map = L.map(host, { zoomControl: true, attributionControl: true }).setView([47.0105, 28.8638], 11);

    L.tileLayer("https://{s}.basemaps.cartocdn.com/light_all/{z}/{x}/{y}{r}.png", {
      maxZoom: 20,
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors &copy; <a href="https://carto.com/">CARTO</a>'
    }).addTo(map);

    markerLayer = L.markerClusterGroup({
      showCoverageOnHover: false,
      maxClusterRadius: 50,
      spiderfyOnMaxZoom: true,
      animate: true,
      animateAddingMarkers: true,
    });
    map.addLayer(markerLayer);

    window.__bnMapSelect = (id) => {
      if (dotNetRef) dotNetRef.invokeMethodAsync("OnMapSalonSelected", id);
    };
  }

  const seen = new Set();
  const bounds = [];

  for (const p of points) {
    seen.add(p.id);
    let marker = markers.get(p.id);
    let latlng = marker ? marker.getLatLng() : null;

    if (!latlng) {
      if (Number.isFinite(Number(p.latitude)) && Number.isFinite(Number(p.longitude))) {
        latlng = L.latLng(Number(p.latitude), Number(p.longitude));
      } else {
        const geo = await geocode(p.query);
        if (!geo) continue;
        latlng = L.latLng(geo.lat, geo.lng);
      }
      marker = L.marker(latlng, { icon: iconFor(p.price, p.id === activeId) });
      marker.bindPopup(popupHtml(p.name, p.rating, p.id), {
        closeButton: true,
        maxWidth: 200,
        className: "bn-map-popup"
      });
      marker.on("click", () => {
        if (dotNetRef) dotNetRef.invokeMethodAsync("OnMapSalonSelected", p.id);
      });
      markers.set(p.id, marker);
      markerLayer.addLayer(marker);
    } else {
      marker.setIcon(iconFor(p.price, p.id === activeId));
    }

    bounds.push([latlng.lat, latlng.lng]);
  }

  for (const [id, marker] of markers.entries()) {
    if (!seen.has(id)) {
      if (markerLayer) markerLayer.removeLayer(marker);
      else map.removeLayer(marker);
      markers.delete(id);
    }
  }

  if (bounds.length > 0) {
    map.fitBounds(bounds, { padding: [40, 40], maxZoom: 14 });
  }
  setTimeout(() => {
    if (map) map.invalidateSize();
  }, 80);
}

export function focusSalon(id) {
  if (!map || !markers.has(id)) return;
  const marker = markers.get(id);
  map.panTo(marker.getLatLng(), { animate: true, duration: 0.5 });
  marker.openPopup();
}

export function initMapInterop(ref) {
  dotNetRef = ref;
}

export function showUserLocation(lat, lng) {
  if (!map) return;
  const pulseHtml = `
    <div style="position:relative;width:20px;height:20px;">
      <div style="position:absolute;inset:0;border-radius:50%;background:rgba(14,61,44,0.15);animation:bnPulse 2s ease-out infinite;"></div>
      <div style="position:absolute;inset:4px;border-radius:50%;background:#0E3D2C;border:2px solid #E8D6AC;box-shadow:0 2px 8px rgba(14,61,44,0.4);"></div>
    </div>
    <style>@keyframes bnPulse{0%{transform:scale(1);opacity:0.6}100%{transform:scale(2.6);opacity:0}}</style>`;
  const icon = L.divIcon({ className: "", html: pulseHtml, iconAnchor: [10, 10] });
  if (userMarker) {
    userMarker.setLatLng([lat, lng]);
  } else {
    userMarker = L.marker([lat, lng], { icon, zIndexOffset: 1000 }).addTo(map);
    userMarker.bindPopup('<div style="font-family:\'Plus Jakarta Sans\',system-ui;font-size:12px;font-weight:700;color:#14201A;">You are here</div>', { closeButton: false });
  }
}

export function disposeMap() {
  if (!map) return;
  map.remove();
  map = null;
  markerLayer = null;
  userMarker = null;
  dotNetRef = null;
  markers.clear();
  delete window.__bnMapSelect;
}
