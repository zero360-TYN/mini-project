/* global google */
(function () {
    "use strict";

    var DEFAULT_CENTER = { lat: 3.1390, lng: 101.6869 };

    var mapElement = document.getElementById("address-map");
    var latitudeInput = document.getElementById("address-latitude");
    var longitudeInput = document.getElementById("address-longitude");
    var searchInput = document.getElementById("address-map-search");
    var statusElement = document.getElementById("address-map-status");
    var useLocationButton = document.querySelector("[data-use-location]");
    var form = document.getElementById("address-form");

    var fields = {
        addressLine: document.getElementById("AddressLine"),
        city: document.getElementById("City"),
        postcode: document.getElementById("Postcode"),
        state: document.getElementById("State")
    };

    if (!mapElement) {
        return;
    }

    var loadTimer = window.setTimeout(function () {
        if (!window.google || !window.google.maps) {
            setStatus("The map could not load. Check your connection or type the address manually.");
        }
    }, 12000);

    window.gm_authFailure = function () {
        setStatus("Google Maps rejected the API key. The address can still be typed and saved.");
    };

    window.initAddressMap = function () {
        window.clearTimeout(loadTimer);

        var initialLat = parseFloat(mapElement.dataset.lat);
        var initialLng = parseFloat(mapElement.dataset.lng);

        if (!isFinite(initialLat) || !isFinite(initialLng)) {
            initialLat = DEFAULT_CENTER.lat;
            initialLng = DEFAULT_CENTER.lng;
        }

        var map = new google.maps.Map(mapElement, {
            center: { lat: initialLat, lng: initialLng },
            zoom: 16,
            mapTypeControl: false,
            streetViewControl: false,
            fullscreenControl: false,
            clickableIcons: false
        });

        var marker = new google.maps.Marker({
            position: { lat: initialLat, lng: initialLng },
            map: map,
            draggable: true,
            title: "Delivery location"
        });

        var geocoder = new google.maps.Geocoder();

        writeCoordinates(initialLat, initialLng);
        setStatus("Tap the map or drag the pin to set the exact delivery point.");

        map.addListener("click", function (event) {
            moveMarker(event.latLng);
            reverseGeocode(event.latLng);
        });

        marker.addListener("dragend", function () {
            var position = marker.getPosition();
            if (position) {
                writeCoordinates(position.lat(), position.lng());
                reverseGeocode(position);
            }
        });

        if (searchInput && google.maps.places) {
            try {
                var autocomplete = new google.maps.places.Autocomplete(searchInput, {
                    componentRestrictions: { country: "my" },
                    fields: ["formatted_address", "geometry", "address_components", "name"],
                    types: ["address"]
                });

                autocomplete.bindTo("bounds", map);

                autocomplete.addListener("place_changed", function () {
                    var place = autocomplete.getPlace();

                    if (!place || !place.geometry || !place.geometry.location) {
                        setStatus("Choose a suggestion from the search list, or tap the map.");
                        return;
                    }
                    moveMarker(place.geometry.location);

                    if (place.geometry.viewport) {
                        map.fitBounds(place.geometry.viewport);
                    } else {
                        map.setZoom(17);
                    }

                    fillAddressFields(place.address_components || [], place.formatted_address || "");
                    setStatus("Location selected: " + (place.formatted_address || place.name || "map pin"));
                });

                // Enter belongs to the suggestion list, not to the address form.
                searchInput.addEventListener("keydown", function (event) {
                    if (event.key === "Enter") {
                        event.preventDefault();
                    }
                });
            } catch (error) {
                setStatus("Address search is unavailable here. Tap the map or type the address details.");
            }
        }

        if (useLocationButton) {
            useLocationButton.addEventListener("click", function () {
                if (!navigator.geolocation) {
                    setStatus("Your browser cannot share a location. Search or tap the map instead.");
                    return;
                }

                useLocationButton.disabled = true;
                setStatus("Getting your current location...");

                navigator.geolocation.getCurrentPosition(
                    function (position) {
                        useLocationButton.disabled = false;

                        var latLng = {
                            lat: position.coords.latitude,
                            lng: position.coords.longitude
                        };
                        moveMarker(latLng);
                        map.setZoom(17);
                        reverseGeocode(latLng);
                    },
                    function () {
                        useLocationButton.disabled = false;
                        setStatus("Location permission was denied. Search or tap the map instead.");
                    },
                    { enableHighAccuracy: true, timeout: 10000, maximumAge: 0 }
                );
            });
        }

        if (form) {
            form.addEventListener("submit", function () {
                var position = marker.getPosition();

                if (position) {
                    writeCoordinates(position.lat(), position.lng());
                }
            });
        }
        function moveMarker(latLng) {
            marker.setPosition(latLng);
            map.panTo(latLng);
            writeCoordinates(latLng.lat(), latLng.lng());
        }

        function writeCoordinates(lat, lng) {
            if (latitudeInput) {
                latitudeInput.value = Number(lat).toFixed(6);
            }

            if (longitudeInput) {
                longitudeInput.value = Number(lng).toFixed(6);
            }
        }

        function reverseGeocode(latLng) {
            setStatus("Looking up this address...");

            geocoder.geocode({ location: latLng }, function (results, status) {
                if (status === "OK" && results && results.length > 0) {
                    fillAddressFields(results[0].address_components || [], results[0].formatted_address || "");
                    setStatus("Address filled from the map. Check the details, then save.");
                } else if (status === "ZERO_RESULTS") {
                    setStatus("No street address found here. You can type the address details.");
                } else {
                    setStatus("Could not look up this point. Check the address fields and type anything missing.");
                }
            });
        }
    };

    function fillAddressFields(components, formattedAddress) {
        var streetNumber = componentValue(components, "street_number");
        var route = componentValue(components, "route");
        var premise = componentValue(components, "premise");
        var postalCode = componentValue(components, "postal_code");
        var city = componentValue(components, "locality")
            || componentValue(components, "sublocality_level_1")
            || componentValue(components, "administrative_area_level_2");
        var state = componentValue(components, "administrative_area_level_1");

        var line = [streetNumber, route].filter(Boolean).join(" ");

        if (!line) {
            line = premise || "";
        }

        if (line && fields.addressLine) {
            fields.addressLine.value = line;
        }

        if (postalCode && fields.postcode) {
            fields.postcode.value = postalCode;
        }

        if (city && fields.city) {
            fields.city.value = city;
        }

        if (state && fields.state) {
            fields.state.value = state;
        }

        if (!line && !city && formattedAddress) {
            // Keep something useful even when Google only returns a formatted
            // address; the customer can split it across the fields.
            if (fields.addressLine && !fields.addressLine.value) {
                fields.addressLine.value = formattedAddress;
            }
        }
    }

    function componentValue(components, type) {
        for (var i = 0; i < components.length; i += 1) {
            if ((components[i].types || []).indexOf(type) !== -1) {
                return components[i].long_name || components[i].short_name || "";
            }
        }

        return "";
    }

    function setStatus(message) {
        if (statusElement) {
            statusElement.textContent = message;
        }
    }
})();
