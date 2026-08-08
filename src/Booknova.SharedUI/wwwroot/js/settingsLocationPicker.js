let pickerMap = null;
let pickerMarker = null;
let pickerDotNet = null;
let leafletReady = null;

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

    const script = document.createElement("script");
    script.src = "https://unpkg.com/leaflet@1.9.4/dist/leaflet.js";
    script.async = true;
    script.onload = () => resolve(window.L);
    script.onerror = () => reject(new Error("Failed to load Leaflet"));
    document.head.appendChild(script);
  });

  return leafletReady;
}

function notify(latlng) {
  if (!pickerDotNet) return;
  pickerDotNet.invokeMethodAsync("UpdateCoordinatesFromMap", Number(latlng.lat), Number(latlng.lng));
}

export async function renderLocationPicker(dotNetRef, latitude, longitude, editable) {
  const L = await ensureLeaflet();
  const host = document.getElementById("settings-location-map");
  if (!host) return;

  pickerDotNet = dotNetRef;
  const hasCoords = Number.isFinite(Number(latitude)) && Number.isFinite(Number(longitude));
  const initial = hasCoords ? [Number(latitude), Number(longitude)] : [47.0105, 28.8638];

  if (!pickerMap) {
    pickerMap = L.map(host, { zoomControl: true, attributionControl: true }).setView(initial, hasCoords ? 14 : 11);
    L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
      maxZoom: 19,
      attribution: "&copy; OpenStreetMap contributors"
    }).addTo(pickerMap);

    pickerMarker = L.marker(initial, { draggable: !!editable }).addTo(pickerMap);
    pickerMarker.on("dragend", () => notify(pickerMarker.getLatLng()));

    pickerMap.on("click", (event) => {
      if (!editable || !pickerMarker) return;
      pickerMarker.setLatLng(event.latlng);
      notify(event.latlng);
    });
  } else {
    pickerMap.setView(initial, hasCoords ? 14 : pickerMap.getZoom());
    if (!pickerMarker) pickerMarker = L.marker(initial, { draggable: !!editable }).addTo(pickerMap);
    pickerMarker.setLatLng(initial);
    pickerMarker.dragging[editable ? "enable" : "disable"]();
  }

  if (pickerMarker?.dragging) {
    pickerMarker.dragging[editable ? "enable" : "disable"]();
  }

  // Fix empty tile rendering when container was hidden during initial render.
  setTimeout(() => {
    if (pickerMap) pickerMap.invalidateSize();
  }, 50);
}

export function disposeLocationPicker() {
  if (!pickerMap) return;
  pickerMap.remove();
  pickerMap = null;
  pickerMarker = null;
  pickerDotNet = null;
}
