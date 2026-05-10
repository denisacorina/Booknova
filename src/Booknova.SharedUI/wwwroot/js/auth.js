window.booknova = window.booknova || {};

window.booknova.setToken = (key, value) => {
    try { localStorage.setItem(key, value); } catch { }
};

window.booknova.getToken = (key) => {
    try { return localStorage.getItem(key); } catch { return null; }
};

window.booknova.removeToken = (key) => {
    try { localStorage.removeItem(key); } catch { }
};

window.booknova.getLocationHash = () => {
    try { return window.location.hash || ""; } catch { return ""; }
};
