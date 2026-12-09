/* global Swal */
(function () {
    "use strict";

    var picker = document.querySelector(".location-picker");
    if (!picker) {
        return;
    }

    var trigger = picker.querySelector("[data-address-picker-trigger]");
    var valueElement = picker.querySelector("[data-delivery-location-value]");
    var dataElement = picker.querySelector("[data-delivery-address-data]");
    var tokenInput = picker.querySelector('input[name="__RequestVerificationToken"]');

    var addresses = parseAddresses(dataElement);
    var selectedId = Number(picker.dataset.selectedId || 0);
    var isAuthenticated = picker.dataset.authenticated === "true";
    var urls = {
        add: picker.dataset.addUrl || "/Address/Edit",
        manage: picker.dataset.manageUrl || "/Address",
        select: picker.dataset.selectUrl || "/Address/Select",
        editTemplate: picker.dataset.editUrlTemplate || "/Address/Edit/__id__",
        login: picker.dataset.loginUrl || "/Account/Login"
    };

    if (!trigger) {
        return;
    }

    trigger.addEventListener("click", function () {
        if (!window.Swal) {
            window.location.href = isAuthenticated ? urls.manage : urls.login;
            return;
        }

        if (!isAuthenticated) {
            promptSignIn();
            return;
        }

        if (addresses.length === 0) {
            promptAddFirstAddress();
            return;
        }

        openPicker();
    });

    function promptSignIn() {
        Swal.fire({
            title: "Choose where we deliver",
            text: "Sign in to save and switch between your delivery addresses.",
            icon: "info",
            showCancelButton: true,
            confirmButtonText: "Sign in",
            cancelButtonText: "Not now",
            confirmButtonColor: readColor("--purple-600", "#5B21B6"),
            cancelButtonColor: readColor("--text-muted", "#8B85A0"),
            heightAuto: false
        }).then(function (result) {
            if (result.isConfirmed) {
                window.location.href = urls.login + "?returnUrl=" + encodeURIComponent(currentUrl());
            }
        });
    }

    function promptAddFirstAddress() {
        Swal.fire({
            title: "No saved addresses yet",
            text: "Add a delivery address and it will appear here for one-tap selection.",
            icon: "info",
            showCancelButton: true,
            confirmButtonText: "Add new address",
            cancelButtonText: "Not now",
            confirmButtonColor: readColor("--purple-600", "#5B21B6"),
            cancelButtonColor: readColor("--text-muted", "#8B85A0"),
            heightAuto: false
        }).then(function (result) {
            if (result.isConfirmed) {
                window.location.href = urls.add;
            }
        });
    }

    function openPicker() {
        var html = '<div class="address-picker__intro">Choose the address that should receive this order.</div>'
            + '<div class="address-picker__list" role="list">'
            + addresses.map(addressItemHtml).join("")
            + "</div>";

        Swal.fire({
            title: "Deliver to",
            html: html,
            width: 560,
            showConfirmButton: true,
            confirmButtonText: "Add new address",
            showCancelButton: true,
            cancelButtonText: "Manage address book",
            confirmButtonColor: readColor("--purple-600", "#5B21B6"),
            cancelButtonColor: readColor("--text-muted", "#8B85A0"),
            focusConfirm: false,
            heightAuto: false,
            customClass: { popup: "address-picker" },
            didOpen: function (popup) {
                popup.querySelectorAll("[data-choose-address]").forEach(function (button) {
                    button.addEventListener("click", function () {
                        selectAddress(Number(button.dataset.chooseAddress), button);
                    });
                });

                popup.querySelectorAll("[data-edit-address]").forEach(function (button) {
                    button.addEventListener("click", function () {
                        window.location.href = urls.editTemplate.replace(
                            "__id__",
                            encodeURIComponent(button.dataset.editAddress)
                        );
                    });
                });
            }
        }).then(function (result) {
            if (result.isConfirmed) {
                window.location.href = urls.add;
            } else if (result.dismiss === Swal.DismissReason.cancel) {
                window.location.href = urls.manage;
            }
        });
    }

    function addressItemHtml(address) {
        var active = address.id === selectedId;
        var tags = "";

        if (address.isDefault) {
            tags += '<span class="address-picker__tag">Default</span>';
        }

        if (active) {
            tags += '<span class="address-picker__tag address-picker__tag--current">Current</span>';
        }

        return '<div class="address-picker__item' + (active ? " address-picker__item--active" : "") + '" role="listitem">'
            + '<button type="button" class="address-picker__choose" data-choose-address="' + address.id + '">'
            + '<span class="address-picker__name">' + escapeHtml(address.recipientName) + tags + "</span>"
            + '<span class="address-picker__line">' + escapeHtml(address.addressLine) + "</span>"
            + '<span class="address-picker__meta">' + escapeHtml(address.postcode) + " " + escapeHtml(address.city) + ", " + escapeHtml(address.state) + "</span>"
            + '<span class="address-picker__phone">' + escapeHtml(address.phone) + "</span>"
            + "</button>"
            + '<button type="button" class="address-picker__edit" data-edit-address="' + address.id + '" aria-label="Edit address for ' + escapeHtml(address.recipientName) + '">Edit</button>'
            + "</div>";
    }

    function selectAddress(addressId, button) {
        if (!addressId) {
            return;
        }

        if (tokenInput) {
            button.disabled = true;
        }

        var body = new URLSearchParams();
        body.set("id", String(addressId));

        if (tokenInput) {
            body.set("__RequestVerificationToken", tokenInput.value);
        }

        fetch(urls.select, {
            method: "POST",
            credentials: "same-origin",
            headers: {
                "Content-Type": "application/x-www-form-urlencoded;charset=UTF-8",
                "Accept": "application/json",
                "X-Requested-With": "XMLHttpRequest"
            },
            body: body.toString()
        })
            .then(function (response) {
                if (!response.ok) {
                    throw new Error("The address could not be selected.");
                }

                return response.json();
            })
            .then(function (result) {
                if (!result || !result.ok) {
                    throw new Error((result && result.message) || "The address could not be selected.");
                }

                selectedId = Number(result.addressId);
                updatePill(result.displayValue);

                var checkoutRadio = document.querySelector(
                    '#checkout-form input[name="AddressId"][value="' + selectedId + '"]'
                );

                if (checkoutRadio) {
                    checkoutRadio.checked = true;
                }

                Swal.close();
                showToast("Delivering to " + result.displayValue);
            })
            .catch(function (error) {
                button.disabled = false;

                Swal.fire({
                    title: "Could not change address",
                    text: error && error.message ? error.message : "Please try again.",
                    icon: "error",
                    confirmButtonText: "OK",
                    confirmButtonColor: readColor("--purple-600", "#5B21B6"),
                    heightAuto: false
                });
            });
    }

    function updatePill(displayValue) {
        if (!displayValue) {
            return;
        }

        if (valueElement) {
            valueElement.textContent = displayValue;
        }

        trigger.setAttribute("aria-label", "Change delivery location, currently " + displayValue);
        picker.dataset.selectedId = String(selectedId);
    }

    function showToast(message) {
        Swal.fire({
            toast: true,
            position: "bottom-end",
            icon: "success",
            title: message,
            showConfirmButton: false,
            timer: 2600,
            timerProgressBar: true
        });
    }

    function parseAddresses(element) {
        if (!element) {
            return [];
        }

        try {
            var parsed = JSON.parse(element.textContent || "[]");
            return Array.isArray(parsed) ? parsed.map(normalizeAddress) : [];
        } catch (error) {
            return [];
        }
    }

    function normalizeAddress(address) {
        return {
            id: Number(address.addressId || address.AddressId || 0),
            recipientName: address.recipientName || address.RecipientName || "",
            phone: address.phone || address.Phone || "",
            addressLine: address.addressLine || address.AddressLine || "",
            city: address.city || address.City || "",
            postcode: address.postcode || address.Postcode || "",
            state: address.state || address.State || "",
            isDefault: Boolean(address.isDefault || address.IsDefault)
        };
    }

    function readColor(variable, fallback) {
        var value = getComputedStyle(document.documentElement).getPropertyValue(variable).trim();
        return value || fallback;
    }

    function currentUrl() {
        return window.location.pathname + window.location.search;
    }

    function escapeHtml(value) {
        return String(value == null ? "" : value)
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }

    // ===== generic confirmation for destructive forms =====
    document.querySelectorAll("form[data-confirm]").forEach(function (form) {
        form.addEventListener("submit", function (event) {
            if (form.dataset.confirmed === "true") {
                return;
            }

            if (!window.Swal) {
                return;
            }

            event.preventDefault();

            Swal.fire({
                title: form.dataset.confirm || "Are you sure?",
                text: "This cannot be undone.",
                icon: "warning",
                showCancelButton: true,
                confirmButtonText: form.dataset.confirmButton || "Delete",
                cancelButtonText: "Cancel",
                confirmButtonColor: readColor("--purple-700", "#5B21B6"),
                cancelButtonColor: readColor("--text-muted", "#8B85A0"),
                heightAuto: false
            }).then(function (result) {
                if (result.isConfirmed) {
                    form.dataset.confirmed = "true";
                    form.submit();
                }
            });
        });
    });
})();
