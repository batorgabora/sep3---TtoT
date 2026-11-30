//ngl, pasted this bad boy from stack overflow but it js connects to leaflet

window.ttotMap = {
    maps: {},

    addTiles: function (map) {
        L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
            maxZoom: 19,
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
        }).addTo(map);
    },

    init: function (elementId, lat, lng, zoom) {
        this.dispose(elementId);

        const map = L.map(elementId).setView([lat, lng], zoom);
        this.addTiles(map);

        this.maps[elementId] = map;
    },

    initItem: function (elementId, lat, lng) {
        this.dispose(elementId);

        const map = L.map(elementId, {
            scrollWheelZoom: false
        }).setView([lat, lng], 16);
        this.addTiles(map);

        L.circleMarker([lat, lng], {
            radius: 8,
            weight: 2,
            color: '#141615',
            fillColor: '#e8dcc4',
            fillOpacity: 1
        }).addTo(map);

        this.maps[elementId] = map;
    },

    dispose: function (elementId) {
        if (this.maps[elementId]) {
            this.maps[elementId].remove();
            delete this.maps[elementId];
        }
    }
};