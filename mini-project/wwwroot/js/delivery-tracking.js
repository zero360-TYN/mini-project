/* global google */
(function () {
    "use strict";

    var mapElement = document.getElementById("delivery-map");

    if (!mapElement) {
        return;
    }

    var statusElement = document.getElementById("tracking-status");
    var percentElement = document.getElementById("tracking-percent");
    var fillElement = document.getElementById("tracking-progress-fill");
    var etaElement = document.getElementById("tracking-eta");
    var progressBar = document.querySelector(".tracking-progress__bar");
    var stateUrl = mapElement.dataset.stateUrl;
    var currentOrderStatus = mapElement.dataset.orderStatus || "";
    var currentDeliveryStatus = mapElement.dataset.deliveryStatus || "";
    var currentDriverName = mapElement.dataset.driverName || "";
    var canAnimate = mapElement.dataset.canAnimate === "true";
    var isDelivered = mapElement.dataset.isDelivered === "true";
    var hasDestination = mapElement.dataset.hasDestination === "true";

    var restaurant = {
        lat: parseFloat(mapElement.dataset.restaurantLat),
        lng: parseFloat(mapElement.dataset.restaurantLng)
    };

    var destination = {
        lat: parseFloat(mapElement.dataset.destinationLat),
        lng: parseFloat(mapElement.dataset.destinationLng)
    };

    var ANIMATION_DURATION_MS = 15000;

    var loadTimer = window.setTimeout(function () {
        if (!window.google || !window.google.maps) {
            setStatus("The map could not load. Check your connection or Google Maps API key.");
        }
    }, 12000);

    window.gm_authFailure = function () {
        setStatus("Google Maps rejected the API key. The order details are still available.");
    };

    window.initDeliveryTracking = function () {
        window.clearTimeout(loadTimer);

        var map = new google.maps.Map(mapElement, {
            center: restaurant,
            zoom: 14,
            mapTypeControl: false,
            streetViewControl: false,
            fullscreenControl: false,
            clickableIcons: false
        });

        var restaurantPosition = new google.maps.LatLng(restaurant.lat, restaurant.lng);

        new google.maps.Marker({
            position: restaurantPosition,
            map: map,
            title: "Kitchen",
            label: {
                text: "K",
                color: "#FFFFFF",
                fontWeight: "700",
                fontSize: "12px"
            }
        });

        var riderMarker = new google.maps.Marker({
            position: restaurantPosition,
            map: map,
            title: "Rider",
            zIndex: 10,
            icon: {
                path: google.maps.SymbolPath.CIRCLE,
                scale: 10,
                fillColor: "#6D28D9",
                fillOpacity: 1,
                strokeColor: "#FFFFFF",
                strokeWeight: 3
            }
        });

        if (!hasDestination || !isFinite(destination.lat) || !isFinite(destination.lng)) {
            riderMarker.setMap(null);
            setStatus("This delivery address has no map coordinates.");
            return;
        }

        var destinationPosition = new google.maps.LatLng(destination.lat, destination.lng);

        new google.maps.Marker({
            position: destinationPosition,
            map: map,
            title: "Delivery address",
            label: {
                text: "D",
                color: "#2E1065",
                fontWeight: "700",
                fontSize: "12px"
            }
        });

        var recordedPath = readRoutePoints();

        if (!canAnimate) {
            if (isDelivered) {
                var deliveredPath = recordedPath.length >= 2
                    ? withRouteEndpoints(recordedPath, restaurantPosition, destinationPosition)
                    : buildStraightPath(restaurantPosition, destinationPosition);

                drawRoute(map, deliveredPath);
                fitMap(map, deliveredPath);
                riderMarker.setPosition(destinationPosition);
                setProgress(100);
                setStatus("Delivered. Thanks for ordering!");
                setEta("Arrived at the delivery address.");
            } else {
                riderMarker.setMap(null);
                fitMap(map, [restaurantPosition, destinationPosition]);
                setEta("The route will animate when a rider is on the way.");
            }

            return;
        }

        setStatus("Finding the fastest route to your address...");

        var directionsService = new google.maps.DirectionsService();

        directionsService.route(
            {
                origin: restaurantPosition,
                destination: destinationPosition,
                travelMode: google.maps.TravelMode.DRIVING,
                provideRouteAlternatives: false
            },
            function (result, status) {
                var path;

                if (status === "OK"
                    && result
                    && result.routes
                    && result.routes.length > 0
                    && result.routes[0].overview_path
                    && result.routes[0].overview_path.length > 1) {
                    path = result.routes[0].overview_path;
                } else {
                    path = recordedPath.length >= 2
                        ? withRouteEndpoints(recordedPath, restaurantPosition, destinationPosition)
                        : buildStraightPath(restaurantPosition, destinationPosition);
                }

                drawRoute(map, path);
                fitMap(map, path);
                animateRider(map, riderMarker, path, destinationPosition);
            }
        );
    };

    function animateRider(map, riderMarker, path, destinationPosition) {
        var points = path.slice();
        var cumulative = buildCumulativeDistances(points);
        var totalDistance = cumulative[cumulative.length - 1];
        var reduceMotion = window.matchMedia
            && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
        var duration = reduceMotion ? 2000 : ANIMATION_DURATION_MS;

        if (!totalDistance || totalDistance <= 0) {
            riderMarker.setPosition(destinationPosition);
            setProgress(100);
            setStatus("Rider has reached the delivery address.");
            setEta("Demo route complete.");
            return;
        }

        var startedAt = window.performance.now();
        var lastLabelUpdate = 0;

        function frame(now) {
            var elapsed = Math.min(now - startedAt, duration);
            var progress = duration === 0 ? 1 : elapsed / duration;
            var currentDistance = totalDistance * progress;
            var position = pointAtDistance(points, cumulative, currentDistance);

            riderMarker.setPosition(position);

            if (now - lastLabelUpdate > 250 || progress >= 1) {
                lastLabelUpdate = now;
                setProgress(Math.round(progress * 100));
                setStatus("Rider is " + Math.round(progress * 100) + "% of the way to you.");
                setEta("About " + Math.max(0, Math.ceil((duration - elapsed) / 1000)) + "s remaining (demo).");
            }

            if (progress < 1) {
                window.requestAnimationFrame(frame);
                return;
            }

            riderMarker.setPosition(destinationPosition);
            setProgress(100);
            setStatus("Rider has reached the delivery address.");
            setEta("Demo route complete.");
        }

        window.requestAnimationFrame(frame);
    }

    function readRoutePoints() {
        var pointElement = document.getElementById("delivery-route-points");

        if (!pointElement) {
            return [];
        }

        try {
            var raw = JSON.parse(pointElement.textContent);

            return raw
                .filter(function (point) {
                    return point && isFinite(point.lat) && isFinite(point.lng);
                })
                .map(function (point) {
                    return new google.maps.LatLng(point.lat, point.lng);
                });
        } catch (error) {
            return [];
        }
    }

    function buildStraightPath(start, end) {
        var path = [];
        var steps = 32;

        for (var index = 0; index <= steps; index += 1) {
            var ratio = index / steps;
            path.push(new google.maps.LatLng(
                start.lat() + (end.lat() - start.lat()) * ratio,
                start.lng() + (end.lng() - start.lng()) * ratio
            ));
        }

        return path;
    }

    function withRouteEndpoints(points, start, end) {
        var path = points.slice();

        if (path.length === 0 || distanceBetween(path[0], start) > 50) {
            path.unshift(start);
        }

        if (distanceBetween(path[path.length - 1], end) > 50) {
            path.push(end);
        }

        return path;
    }

    function buildCumulativeDistances(points) {
        var cumulative = [0];

        for (var index = 1; index < points.length; index += 1) {
            cumulative.push(cumulative[index - 1] + distanceBetween(points[index - 1], points[index]));
        }

        return cumulative;
    }

    function distanceBetween(first, second) {
        if (window.google
            && google.maps.geometry
            && google.maps.geometry.spherical) {
            return google.maps.geometry.spherical.computeDistanceBetween(first, second);
        }

        var latDistance = first.lat() - second.lat();
        var lngDistance = first.lng() - second.lng();

        return Math.sqrt(latDistance * latDistance + lngDistance * lngDistance);
    }

    function pointAtDistance(points, cumulative, distance) {
        if (distance <= 0) {
            return points[0];
        }

        var lastIndex = cumulative.length - 1;

        if (distance >= cumulative[lastIndex]) {
            return points[lastIndex];
        }

        var index = 0;

        while (index < lastIndex && cumulative[index + 1] < distance) {
            index += 1;
        }

        var segmentStart = cumulative[index];
        var segmentEnd = cumulative[Math.min(index + 1, lastIndex)];
        var ratio = segmentEnd > segmentStart
            ? (distance - segmentStart) / (segmentEnd - segmentStart)
            : 0;
        var start = points[index];
        var end = points[Math.min(index + 1, lastIndex)];

        return new google.maps.LatLng(
            start.lat() + (end.lat() - start.lat()) * ratio,
            start.lng() + (end.lng() - start.lng()) * ratio
        );
    }

    function drawRoute(map, path) {
        new google.maps.Polyline({
            path: path,
            map: map,
            strokeColor: "#FFFFFF",
            strokeOpacity: 1,
            strokeWeight: 9,
            zIndex: 1
        });

        new google.maps.Polyline({
            path: path,
            map: map,
            strokeColor: "#6D28D9",
            strokeOpacity: 0.9,
            strokeWeight: 5,
            zIndex: 2
        });
    }

    function fitMap(map, path) {
        var bounds = new google.maps.LatLngBounds();

        path.forEach(function (point) {
            bounds.extend(point);
        });

        map.fitBounds(bounds, {
            top: 56,
            right: 56,
            bottom: 56,
            left: 56
        });
    }

    function setStatus(message) {
        if (statusElement) {
            statusElement.textContent = message;
        }
    }

    function setEta(message) {
        if (etaElement) {
            etaElement.textContent = message;
        }
    }

    function setProgress(percent) {
        if (percentElement) {
            percentElement.textContent = percent + "%";
        }

        if (fillElement) {
            fillElement.style.width = percent + "%";
        }

        if (progressBar) {
            progressBar.setAttribute("aria-valuenow", String(percent));
        }
    }

    // The customer may already have the tracking page open when an admin
    // assigns a rider. Poll the lightweight state endpoint and reload only when
    // the order/delivery state actually changed.
    if (stateUrl) {
        window.setInterval(function () {
            fetch(stateUrl, {
                headers: { "X-Requested-With": "XMLHttpRequest" },
                cache: "no-store",
                credentials: "same-origin"
            })
                .then(function (response) {
                    if (!response.ok) {
                        throw new Error("State request failed");
                    }

                    return response.json();
                })
                .then(function (state) {
                    var nextOrderStatus = state.orderStatus || "";
                    var nextDeliveryStatus = state.deliveryStatus || "";
                    var nextDriverName = state.driverName || "";

                    if (nextOrderStatus !== currentOrderStatus
                        || nextDeliveryStatus !== currentDeliveryStatus
                        || nextDriverName !== currentDriverName) {
                        window.location.reload();
                    }
                })
                .catch(function () {
                    // Keep the current page; the next poll can recover.
                });
        }, 5000);
    }
})();
