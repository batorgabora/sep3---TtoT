//ngl, pasted this bad boy from stack overflow but it js connects to leaflet

// every leaflet map on the site goes through this object. c# calls these functions with
// js.invokevoidasync("ttotmap.<name>", ...) and each map is kept by the id of its <div>
window.ttotMap = {
    // the live leaflet maps, keyed by the id of the div they sit in
    maps: {},

    // adds the openstreetmap background tiles to a map
    addTiles: function (map) {
        L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
            maxZoom: 19,
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
        }).addTo(map);
    },

    // plain map with nothing on it yet (the big map page uses this, then adds the pins)
    init: function (elementId, lat, lng, zoom) {
        this.dispose(elementId);

        const map = L.map(elementId).setView([lat, lng], zoom);
        this.addTiles(map);

        this.maps[elementId] = map;
    },

    // small map on the item page: one pin at the item, zoomed in, no scroll zoom so the page still scrolls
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

    // map for picking a spot (report and edit pages). clicking only works after enablepicker
    initPicker: function (elementId, lat, lng, zoom) {
        this.dispose(elementId);

        const map = L.map(elementId, { scrollWheelZoom: false }).setView([lat, lng], zoom);
        L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
            maxZoom: 19,
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
        }).addTo(map);

        this.maps[elementId] = map;
    },

    // turns clicking on: every click moves the pin and sends the new coordinates to c# (onmapclicked)
    enablePicker: function (elementId, dotnetRef, startLat, startLng) {
        const map = this.maps[elementId];
        if (!map) return;
        const self = this;

        // optional: start with the pin already placed (used by the edit page)
        if (startLat != null && startLng != null) {
            this.setPickerPin(elementId, startLat, startLng);
        }

        map.on('click', function (e) {
            self.setPickerPin(elementId, e.latlng.lat, e.latlng.lng);
            dotnetRef.invokeMethodAsync('OnMapClicked', e.latlng.lat, e.latlng.lng);
        });
    },

    // the one pin on each picker map, so it can be moved from c# as well as by clicking
    pickerPins: {},

    // puts the picker pin at lat/lng, or moves it if it's already there.
    // with a zoom it also moves the view there (used when the report page gets the user's location)
    setPickerPin: function (elementId, lat, lng, zoom) {
        const map = this.maps[elementId];
        if (!map) return;

        const ll = [lat, lng];
        const pin = this.pickerPins[elementId];

        if (pin) {
            pin.setLatLng(ll);
        } else {
            this.pickerPins[elementId] = L.circleMarker(ll, {
                radius: 8,
                weight: 2,
                color: '#141615',
                fillColor: '#e8dcc4',
                fillOpacity: 1
            }).addTo(map);
        }

        if (zoom != null) map.setView(ll, zoom);
    },

    // red teardrop icon for gone items. nothing uses it right now (gone pins are red circles), kept just in case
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

    // big map: one pin per item (beige = available, red = gone), name/category/location on hover,
    // click opens the item page through c# (onpinclicked). zooms out so every pin fits
    addMarkers: function (elementId, items, dotnetRef) {
        const map = this.maps[elementId];
        if (!map) return;
        const points = [];

        items.forEach(function (it) {
            // the hover box, built with text nodes so item names can't inject html
            const info = document.createElement('div');
            const title = document.createElement('strong');
            title.textContent = it.name;
            info.appendChild(title);
            if (it.category) info.appendChild(document.createTextNode(' · ' + it.category));
            if (it.gone) {
                const tag = document.createElement('span');
                tag.className = 'map-popup-gone';
                tag.textContent = 'gone';
                info.appendChild(document.createTextNode(' '));
                info.appendChild(tag);
            }
            if (it.location) {
                info.appendChild(document.createElement('br'));
                info.appendChild(document.createTextNode(it.location));
            }

            const pin = L.circleMarker([it.lat, it.lng], {
                radius: 8,
                weight: 2,
                color: it.gone ? '#7a2424' : '#141615',
                fillColor: it.gone ? '#c94a4a' : '#e8dcc4',
                fillOpacity: 1
            }).addTo(map);

            pin.bindTooltip(info, { direction: 'top', offset: [0, -8], opacity: 1 });

            // pin grows a bit on hover
            pin.on('mouseover', function () { pin.setRadius(10); });
            pin.on('mouseout', function () { pin.setRadius(8); });

            if (dotnetRef && it.id != null) {
                pin.on('click', function () {
                    dotnetRef.invokeMethodAsync('OnPinClicked', it.id);
                });
            }

            points.push([it.lat, it.lng]);
        });

        if (points.length > 0) map.fitBounds(points, { padding: [30, 30], maxZoom: 15 });
    },

    // the "you are here" pigeon on the big map, one per map
    userMarkers: {},

    // the pigeon picture, made once and reused. the file is bigger than it's shown so it stays sharp
    pigeonIcon: null,
    getPigeonIcon: function () {
        if (!this.pigeonIcon) {
            this.pigeonIcon = L.icon({
                iconUrl: 'resources/pigeon.png',
                iconSize: [60, 38],      // how big it shows on the map
                iconAnchor: [21, 37],    // the spot that sits on your location: its feet
                tooltipAnchor: [9, -36]  // the "you" label goes above its head
            });
        }
        return this.pigeonIcon;
    },

    // puts (or moves) the pigeon. with a zoom it also centres the map on it, without one the view stays put
    showUser: function (elementId, lat, lng, zoom) {
        const map = this.maps[elementId];
        if (!map) return;

        const ll = [lat, lng];
        const existing = this.userMarkers[elementId];

        if (existing) {
            existing.setLatLng(ll);
        } else {
            const pigeon = L.marker(ll, { icon: this.getPigeonIcon(), keyboard: false }).addTo(map);
            pigeon.bindTooltip('you', { direction: 'top', opacity: 1 });
            this.userMarkers[elementId] = pigeon;
        }

        if (zoom != null) map.setView(ll, zoom);
    },

    // the pin and radius circle on the items page filter map
    filterLayers: {},

    // map in the items page filters: clicking sends the spot to c#, which then calls setfilterpin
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

    // draws (or moves) the filter pin with a circle showing the radius; fit = zoom so the whole circle shows
    setFilterPin: function (elementId, lat, lng, radiusKm, fit) {
        const map = this.maps[elementId];
        const layers = this.filterLayers[elementId];
        if (!map || !layers) return;

        const ll = [lat, lng];
        const radius = radiusKm * 1000; // leaflet wants metres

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

    // asks the browser where the user is. resolves to { lat, lng }, or null if they say no,
    // there's no gps, or it takes longer than 10 seconds. a position up to a minute old is fine.
    // browsers only allow this on https or localhost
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

    // removes a map and everything we stored for it. pages call this when they close,
    // and every init function calls it first so the same div never gets two maps
    dispose: function (elementId) {
        if (this.maps[elementId]) {
            this.maps[elementId].remove();
            delete this.maps[elementId];
        }
        delete this.filterLayers[elementId];
        delete this.userMarkers[elementId];
        delete this.pickerPins[elementId];
    }
};