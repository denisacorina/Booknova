window.booknovaMap = {
    _map: null,
    _markers: {},
    _userMarker: null,
    _locateControl: null,

    init(center, zoom) {
        if (this._map) {
            this._map.remove();
            this._markers = {};
            this._userMarker = null;
            this._locateControl = null;
        }
        if (typeof L === 'undefined') return;

        const container = document.getElementById('salon-map');
        if (!container) return false;
        if (container._leaflet_id) return true;

        const style = document.getElementById('bn-map-style');
        if (!style) {
            const s = document.createElement('style');
            s.id = 'bn-map-style';
            s.textContent = `
                .leaflet-popup-content-wrapper {
                    background: #FFFFFF;
                    border-radius: 14px;
                    box-shadow: 0 8px 32px rgba(14,61,44,0.15), 0 2px 8px rgba(14,61,44,0.08);
                    border: 1px solid rgba(184,153,104,0.2);
                    padding: 0; overflow: hidden;
                }
                .leaflet-popup-content { margin: 0; padding: 12px 14px; }
                .leaflet-popup-tip-container { display: none; }
                .leaflet-popup-close-button { color: #6B7567 !important; font-size: 18px !important; top: 6px !important; right: 8px !important; }
                .leaflet-popup-close-button:hover { color: #0E3D2C !important; }
                .leaflet-control-zoom {
                    border: none !important;
                    box-shadow: 0 4px 14px rgba(14,61,44,0.12) !important;
                    border-radius: 12px !important;
                    overflow: hidden;
                }
                .leaflet-control-zoom a {
                    background: rgba(255,255,255,0.96) !important;
                    color: #14201A !important;
                    border-bottom: 1px solid #F0EADB !important;
                    width: 34px !important;
                    height: 34px !important;
                    line-height: 32px !important;
                    font-size: 22px !important;
                    font-weight: 500 !important;
                }
                .leaflet-control-zoom a:hover { background: #F5F0E8 !important; color: #0E3D2C !important; }
                .leaflet-control-attribution {
                    background: rgba(255,255,255,0.75) !important;
                    font-size: 10px !important;
                    color: #A09886 !important;
                    border-radius: 6px 0 0 0 !important;
                }
                .leaflet-right .leaflet-control-zoom {
                    margin-right: 14px !important;
                    margin-top: calc(50vh - 145px) !important;
                }
                .bn-locate-control {
                    width: 34px;
                    height: 34px;
                    border-radius: 50%;
                    border: 1px solid #e4dbc8;
                    background: rgba(255,255,255,0.95);
                    box-shadow: 0 4px 14px rgba(14,61,44,0.12);
                    display:flex;
                    align-items:center;
                    justify-content:center;
                    color:#385545;
                    cursor:pointer;
                    font-size:16px;
                    font-weight:700;
                    margin-right: 14px;
                    margin-top: 8px;
                }
                .bn-locate-control:hover { background: #f5f0e8; color: #0E3D2C; }
                @keyframes bnPulse { 0%{transform:scale(1);opacity:0.6} 100%{transform:scale(2.6);opacity:0} }
            `;
            document.head.appendChild(s);
        }

        this._map = L.map(container, { zoomControl: false }).setView(center, zoom);
        L.tileLayer('https://{s}.basemaps.cartocdn.com/rastertiles/voyager/{z}/{x}/{y}{r}.png', {
            maxZoom: 20,
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors &copy; <a href="https://carto.com/">CARTO</a>'
        }).addTo(this._map);

        L.control.zoom({ position: 'topright' }).addTo(this._map);

        const LocateControl = L.Control.extend({
            onAdd: () => {
                const container = L.DomUtil.create('button', 'bn-locate-control');
                container.type = 'button';
                container.innerHTML = '&#9678;';
                container.title = 'Center on my location';
                L.DomEvent.disableClickPropagation(container);
                L.DomEvent.on(container, 'click', (e) => {
                    L.DomEvent.preventDefault(e);
                    this.getUserLocation().then((loc) => {
                        if (loc && this._map) this._map.panTo([loc.lat, loc.lng], { animate: true, duration: 0.5 });
                    });
                });
                return container;
            }
        });
        this._locateControl = new LocateControl({ position: 'topright' });
        this._map.addControl(this._locateControl);
    },

    _markerHtml(price, active) {
        const pinColor = active ? '#0e4a36' : '#b89968';
        const ring = active ? '0 0 0 7px rgba(14,74,54,0.12)' : '0 0 0 0 rgba(0,0,0,0)';
        const bubble = active
            ? `<div style="position:absolute;left:50%;transform:translate(-50%,-34px);padding:3px 10px;border-radius:999px;background:#122219;color:#f2e5c6;font-size:11px;font-weight:700;white-space:nowrap;box-shadow:0 4px 10px rgba(8,32,22,0.28);font-family:'Plus Jakarta Sans',system-ui,sans-serif;">${price}</div>`
            : '';
        return `<div style="position:relative;transform:translate(-50%,-100%);">${bubble}<div style="position:relative;width:30px;height:30px;"><div style="position:absolute;inset:0;border-radius:50%;background:${pinColor};box-shadow:0 5px 14px rgba(12,38,29,0.28),${ring};border:2px solid rgba(255,244,220,0.68);"></div><div style="position:absolute;left:50%;top:50%;transform:translate(-50%,-50%);width:8px;height:8px;border-radius:50%;background:#f4e9cb;"></div><div style="position:absolute;left:50%;bottom:-8px;transform:translateX(-50%);width:0;height:0;border-left:6px solid transparent;border-right:6px solid transparent;border-top:10px solid ${pinColor};filter:drop-shadow(0 2px 2px rgba(10,30,24,0.22));"></div></div></div>`;
    },

    addMarker(id, lat, lng, label, price, dotnetHelper) {
        if (!this._map || typeof L === 'undefined') return;
        const icon = L.divIcon({
            className: '',
            html: this._markerHtml(price, false),
            iconSize: [30, 40],
            iconAnchor: [15, 38]
        });
        const m = L.marker([lat, lng], { icon }).addTo(this._map);
        m.bindPopup(`<div style="font-family:'Plus Jakarta Sans',system-ui;font-size:13px;font-weight:800;color:#14201A;">${label}</div><div style="font-size:12px;color:#B89968;margin-top:2px;">${price}</div>`, { closeButton: true });
        m.on('click', () => dotnetHelper.invokeMethodAsync('OnMarkerClick', id));
        this._markers[id] = { marker: m, price };
    },

    highlightMarker(id) {
        const entry = this._markers[id];
        if (!entry) return;
        entry.marker.setIcon(L.divIcon({
            className: '',
            html: this._markerHtml(entry.price, true),
            iconSize: [30, 40],
            iconAnchor: [15, 38]
        }));
    },

    resetMarker(id) {
        const entry = this._markers[id];
        if (!entry) return;
        entry.marker.setIcon(L.divIcon({
            className: '',
            html: this._markerHtml(entry.price, false),
            iconSize: [30, 40],
            iconAnchor: [15, 38]
        }));
    },

    clearMarkers() {
        Object.values(this._markers).forEach(e => e.marker ? e.marker.remove() : e.remove());
        this._markers = {};
    },

    fitBounds() {
        const ms = Object.values(this._markers).map(e => e.marker || e);
        if (ms.length === 0) return;
        this._map.fitBounds(L.featureGroup(ms).getBounds().pad(0.2));
    },

    getBoundsArray() {
        if (!this._map) return null;
        const b = this._map.getBounds();
        return [b.getSouthWest().lat, b.getSouthWest().lng, b.getNorthEast().lat, b.getNorthEast().lng];
    },

    showUserLocation(lat, lng) {
        if (!this._map || typeof L === 'undefined') return;
        const html = `<div style="position:relative;width:20px;height:20px;"><div style="position:absolute;inset:0;border-radius:50%;background:rgba(14,61,44,0.15);animation:bnPulse 2s ease-out infinite;"></div><div style="position:absolute;inset:4px;border-radius:50%;background:#0E3D2C;border:2px solid #E8D6AC;box-shadow:0 2px 8px rgba(14,61,44,0.4);"></div></div>`;
        const icon = L.divIcon({ className: '', html, iconAnchor: [10, 10] });
        if (this._userMarker) {
            this._userMarker.setLatLng([lat, lng]);
        } else {
            this._userMarker = L.marker([lat, lng], { icon, zIndexOffset: 1000 }).addTo(this._map);
            this._userMarker.bindPopup('<div style="font-family:\'Plus Jakarta Sans\',system-ui;font-size:12px;font-weight:700;color:#14201A;">You are here</div>', { closeButton: false });
        }
    },

    getUserLocation() {
        return new Promise((resolve) => {
            if (!navigator.geolocation) { resolve(null); return; }
            navigator.geolocation.getCurrentPosition(
                pos => {
                    const loc = { lat: pos.coords.latitude, lng: pos.coords.longitude };
                    this.showUserLocation(loc.lat, loc.lng);
                    resolve(loc);
                },
                () => resolve(null),
                { timeout: 5000, maximumAge: 60000 }
            );
        });
    },

    invalidateSize() {
        if (this._map) this._map.invalidateSize();
    },

    refreshView() {
        if (!this._map) return;
        this._map.invalidateSize();
        setTimeout(() => {
            if (!this._map) return;
            const ms = Object.values(this._markers).map(e => e.marker || e);
            if (ms.length > 0) {
                this._map.fitBounds(L.featureGroup(ms).getBounds().pad(0.2), { maxZoom: 14 });
            }
        }, 90);
    }
};
