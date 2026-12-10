(function () {
    'use strict';

    var form = document.getElementById('checkout-form');
    if (!form) {
        return;
    }

    var cashButton = document.getElementById('place-order-button');
    var cardButton = document.getElementById('pay-card-button');
    var cashNote = document.getElementById('cash-payment-note');
    var cardNote = document.getElementById('card-payment-note');
    var cardMethod = form.dataset.cardMethod;
    var methods = form.querySelectorAll('input[name="PaymentMethod"]');

    if (!cashButton || !cardButton || !methods.length) {
        return;
    }

    function sync() {
        var selected = form.querySelector('input[name="PaymentMethod"]:checked');
        var isCard = Boolean(selected) && selected.value === cardMethod;

        cashButton.hidden = isCard;
        cardButton.hidden = !isCard;

        if (cashNote) {
            cashNote.hidden = isCard;
        }

        if (cardNote) {
            cardNote.hidden = !isCard;
        }
    }

    for (var i = 0; i < methods.length; i++) {
        methods[i].addEventListener('change', sync);
    }

    sync();
})();
