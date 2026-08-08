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

window.booknova.downloadTextFile = (fileName, contentType, content) => {
    try {
        const blob = new Blob([content], { type: contentType || "text/plain;charset=utf-8" });
        const url = URL.createObjectURL(blob);
        const a = document.createElement("a");
        a.href = url;
        a.download = fileName || "download.txt";
        document.body.appendChild(a);
        a.click();
        a.remove();
        URL.revokeObjectURL(url);
    } catch { }
};
