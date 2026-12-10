/* global window, document */
(function () {
    "use strict";

    var dialog = document.getElementById("account-dialog");
    var trigger = document.querySelector("[data-account-open]");

    if (!dialog || !trigger) {
        return;
    }

    trigger.addEventListener("click", function () {
        if (typeof dialog.showModal === "function") {
            dialog.showModal();
        } else {
            dialog.setAttribute("open", "");
        }
    });

    // Clicking the dimmed backdrop (the dialog box itself, outside its
    // content) dismisses the modal. Escape is handled natively.
    dialog.addEventListener("click", function (event) {
        if (event.target === dialog) {
            dialog.close();
        }
    });
})();
