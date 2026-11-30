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

    initPicker: function (elementId, lat, lng, zoom) {
        this.dispose(elementId);

        const map = L.map(elementId, { scrollWheelZoom: false }).setView([lat, lng], zoom);
        L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
            maxZoom: 19,
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
        }).addTo(map);

        this.maps[elementId] = map;
    },

    enablePicker: function (elementId, dotnetRef, startLat, startLng) {
        const map = this.maps[elementId];
        if (!map) return;
        let marker = null;

        // optional: start with the pin already placed (used by the edit page)
        if (startLat != null && startLng != null) {
            marker = L.circleMarker([startLat, startLng], {
                radius: 8,
                weight: 2,
                color: '#141615',
                fillColor: '#e8dcc4',
                fillOpacity: 1
            }).addTo(map);
        }

        map.on('click', function (e) {
            if (marker) marker.setLatLng(e.latlng);
            else marker = L.circleMarker(e.latlng, {
                radius: 8,
                weight: 2,
                color: '#141615',
                fillColor: '#e8dcc4',
                fillOpacity: 1
            }).addTo(map);

            dotnetRef.invokeMethodAsync('OnMapClicked', e.latlng.lat, e.latlng.lng);
        });
    },

    addMarkers: function (elementId, items) {
        const map = this.maps[elementId];
        if (!map) return;
        const points = [];

        items.forEach(function (it) {
            const popup = document.createElement('div');
            const title = document.createElement('strong');
            title.textContent = it.name;
            popup.appendChild(title);
            if (it.category) popup.appendChild(document.createTextNode(' · ' + it.category));
            if (it.location) {
                popup.appendChild(document.createElement('br'));
                popup.appendChild(document.createTextNode(it.location));
            }

            L.marker([it.lat, it.lng]).addTo(map).bindPopup(popup);
            points.push([it.lat, it.lng]);
        });

        if (points.length > 0) map.fitBounds(points, { padding: [30, 30], maxZoom: 15 });
    },

    dispose: function (elementId) {
        if (this.maps[elementId]) {
            this.maps[elementId].remove();
            delete this.maps[elementId];
        }
    }
};