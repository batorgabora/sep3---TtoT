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

    goneIcon: null,
    getGoneIcon: function () {
        if (!this.goneIcon) {
            this.goneIcon = L.divIcon({
                className: 'ttot-pin-gone',
                html: '<svg width="25" height="41" viewBox="0 0 25 41" xmlns="http://www.w3.org/2000/svg">'
                    + '<path d="M12.5 0C5.6 0 0 5.6 0 12.5c0 9.4 12.5 28.5 12.5 28.5S25 21.9 25 12.5C25 5.6 19.4 0 12.5 0z" '
                    + 'fill="#c94a4a" stroke="#7a2424" stroke-width="1"/>'
                    + '<circle cx="12.5" cy="12.5" r="4.5" fill="#fbeaea"/></svg>',
                iconSize: [25, 41],
                iconAnchor: [12, 41],
                popupAnchor: [1, -34]
            });
        }
        return this.goneIcon;
    },

    addMarkers: function (elementId, items) {
    addMarkers: function (elementId, items, dotnetRef) {
        const map = this.maps[elementId];
        if (!map) return;
        const points = [];

        items.forEach(function (it) {
            const info = document.createElement('div');
            const title = document.createElement('strong');
            title.textContent = it.name;
            popup.appendChild(title);
            if (it.category) popup.appendChild(document.createTextNode(' · ' + it.category));
            if (it.gone) {
                const tag = document.createElement('span');
                tag.className = 'map-popup-gone';
                tag.textContent = 'gone';
                popup.appendChild(document.createTextNode(' '));
                popup.appendChild(tag);
            }
            info.appendChild(title);
            if (it.category) info.appendChild(document.createTextNode(' · ' + it.category));
            if (it.location) {
                info.appendChild(document.createElement('br'));
                info.appendChild(document.createTextNode(it.location));
            }

            const pin = L.circleMarker([it.lat, it.lng], {
                radius: 8,
                weight: 2,
                color: '#141615',
                fillColor: '#e8dcc4',
                fillOpacity: 1
            }).addTo(map);

            // small info box on hover
            pin.bindTooltip(info, { direction: 'top', offset: [0, -8], opacity: 1 });

            // a bit bigger while hovered
            pin.on('mouseover', function () { pin.setRadius(10); });
            pin.on('mouseout', function () { pin.setRadius(8); });

            // click opens the item's details page
            if (dotnetRef) {
                pin.on('click', function () {
                    dotnetRef.invokeMethodAsync('OnPinClicked', it.id);
                });
            }
            if (it.id != null) {
                const link = document.createElement('a');
                link.className = 'map-popup-btn';
                link.href = 'items/' + encodeURIComponent(it.id);
                link.textContent = 'view item';
                popup.appendChild(document.createElement('br'));
                popup.appendChild(link);
            }

            const markerOptions = it.gone ? { icon: window.ttotMap.getGoneIcon() } : {};
            const marker = L.marker([it.lat, it.lng], markerOptions).addTo(map).bindPopup(popup);
            marker.on('mouseover', function () { marker.openPopup(); });
            points.push([it.lat, it.lng]);
        });

        if (points.length > 0) map.fitBounds(points, { padding: [30, 30], maxZoom: 15 });
    },

    filterLayers: {},

    initFilterPicker: function (elementId, dotnetRef, lat, lng, radiusKm, hasPin) {
        this.dispose(elementId);
        if (!document.getElementById(elementId)) return;

        const map = L.map(elementId, { scrollWheelZoom: false }).setView([lat, lng], 12);
        this.addTiles(map);
        this.maps[elementId] = map;
        this.filterLayers[elementId] = { marker: null, circle: null };

        if (hasPin) this.setFilterPin(elementId, lat, lng, radiusKm, true);

        map.on('click', function (e) {
            dotnetRef.invokeMethodAsync('OnMapClicked', e.latlng.lat, e.latlng.lng);
        });
    },

    setFilterPin: function (elementId, lat, lng, radiusKm, fit) {
        const map = this.maps[elementId];
        const layers = this.filterLayers[elementId];
        if (!map || !layers) return;

        const ll = [lat, lng];
        const radius = radiusKm * 1000;

        if (layers.circle) {
            layers.circle.setLatLng(ll);
            layers.circle.setRadius(radius);
        } else {
            layers.circle = L.circle(ll, {
                radius: radius,
                weight: 1,
                color: '#e8dcc4',
                fillColor: '#e8dcc4',
                fillOpacity: 0.08,
                interactive: false
            }).addTo(map);
        }

        if (layers.marker) layers.marker.setLatLng(ll);
        else layers.marker = L.circleMarker(ll, {
            radius: 8,
            weight: 2,
            color: '#141615',
            fillColor: '#e8dcc4',
            fillOpacity: 1,
            interactive: false
        }).addTo(map);

        if (fit) map.fitBounds(layers.circle.getBounds(), { padding: [20, 20] });
    },

    getUserLocation: function () {
        return new Promise(function (resolve) {
            if (!navigator.geolocation) { resolve(null); return; }
            navigator.geolocation.getCurrentPosition(
                function (p) { resolve({ lat: p.coords.latitude, lng: p.coords.longitude }); },
                function () { resolve(null); },
                { timeout: 10000, maximumAge: 60000 }
            );
        });
    },

    dispose: function (elementId) {
        if (this.maps[elementId]) {
            this.maps[elementId].remove();
            delete this.maps[elementId];
        }
        delete this.filterLayers[elementId];
    }
};