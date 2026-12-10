(function () {
    'use strict';

    var region = document.getElementById('admin-orders-region');
    if (!region) {
        return;
    }

    var refreshUrl = region.getAttribute('data-refresh-url');
    var busy = false;

    region.addEventListener('submit', function (event) {
        var form = event.target;
        if (!(form instanceof HTMLFormElement) || !form.hasAttribute('data-ajax-form')) {
            return;
        }

        event.preventDefault();
        if (busy) {
            return;
        }

        busy = true;
        clearLocalErrors();

        // Read the form before disabling its controls: disabled fields are not
        // included in FormData.
        var data = new FormData(form);
        var button = form.querySelector('button[type="submit"]');
        var originalLabel = button ? button.textContent : null;
        var submitted = false;
        var resultMessage = null;

        if (button) {
            button.disabled = true;
            button.textContent = 'Saving...';
        }

        form.setAttribute('aria-busy', 'true');

        submit(form.action, data)
            .then(function (payload) {
                submitted = Boolean(payload && payload.success);
                resultMessage = payload && payload.message ? payload.message : null;
                return refresh();
            })
            .catch(function () {
                showLocalError(
                    submitted
                        ? 'The update was saved, but the order list could not be refreshed. Reload the page to see the latest state.'
                        : resultMessage
                            || 'We could not update this order. Check your connection and try again.');
            })
            .finally(function () {
                busy = false;

                if (button && button.isConnected) {
                    button.disabled = false;
                    button.textContent = originalLabel;
                }

                if (form.isConnected) {
                    form.removeAttribute('aria-busy');
                }
            });
    });

    function submit(action, data) {
        return fetch(action, {
            method: 'POST',
            body: data,
            credentials: 'same-origin',
            headers: {
                'X-Requested-With': 'XMLHttpRequest',
                'Accept': 'application/json'
            }
        }).then(function (response) {
            if (response.redirected || response.status === 401 || response.status === 403) {
                window.location.reload();
                throw new Error('Not authorized.');
            }

            return response.json()
                .catch(function () {
                    throw new Error('The server returned an unexpected response.');
                })
                .then(function (payload) {
                    if (!response.ok) {
                        throw new Error(payload && payload.message ? payload.message : 'The update failed.');
                    }

                    return payload;
                });
        });
    }

    function refresh() {
        var page = region.getAttribute('data-page') || '1';
        var url = new URL(refreshUrl, window.location.origin);
        url.searchParams.set('page', page);

        return fetch(url.toString(), {
            credentials: 'same-origin',
            cache: 'no-store',
            headers: {
                'X-Requested-With': 'XMLHttpRequest',
                'Accept': 'text/html'
            }
        }).then(function (response) {
            if (response.redirected || response.status === 401 || response.status === 403) {
                window.location.reload();
                throw new Error('Not authorized.');
            }

            if (!response.ok) {
                throw new Error('The order list could not be refreshed.');
            }

            return response.text();
        }).then(function (html) {
            var documentFragment = new DOMParser().parseFromString(html, 'text/html');
            var content = documentFragment.querySelector('.admin-orders-region__content');
            if (!content) {
                throw new Error('The order list could not be refreshed.');
            }

            region.innerHTML = content.innerHTML;
            region.setAttribute('data-page', content.getAttribute('data-page') || page);

            updateCount(content.getAttribute('data-total-count'));
        });
    }

    function updateCount(totalCount) {
        var count = document.getElementById('admin-orders-count');
        var total = Number(totalCount);

        if (!count || !Number.isFinite(total)) {
            return;
        }

        count.textContent = total + (total === 1 ? ' active order' : ' active orders');
    }

    function clearLocalErrors() {
        region.querySelectorAll('.admin-orders__local-error').forEach(function (alert) {
            alert.remove();
        });
    }

    function showLocalError(message) {
        var alert = document.createElement('div');
        alert.className = 'order-alert order-alert--error admin-orders__local-error';
        alert.setAttribute('role', 'alert');
        alert.textContent = message;

        region.insertBefore(alert, region.firstChild);
        alert.scrollIntoView({ block: 'nearest' });
    }
}());
