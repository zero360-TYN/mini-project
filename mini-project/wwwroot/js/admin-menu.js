(function () {
    'use strict';

    // Show the chosen file before the form is submitted, while the current
    // stored image stays visible until then.
    var imageInput = document.querySelector('[data-image-input]');
    var imagePreview = document.getElementById('menu-image-preview');

    if (imageInput && imagePreview) {
        imageInput.addEventListener('change', function () {
            var file = imageInput.files && imageInput.files[0];
            if (!file || !file.type || file.type.indexOf('image/') !== 0) {
                return;
            }

            var objectUrl = URL.createObjectURL(file);
            imagePreview.src = objectUrl;
            imagePreview.addEventListener('load', function () {
                URL.revokeObjectURL(objectUrl);
            }, { once: true });
        });
    }

    // Destructive menu actions ask for confirmation. SweetAlert2 is loaded by
    // the layout; fall back to the native confirm when it is unavailable.
    document.querySelectorAll('form[data-confirm]').forEach(function (form) {
        form.addEventListener('submit', function (event) {
            if (form.dataset.confirmed === 'true') {
                return;
            }

            event.preventDefault();

            var message = form.dataset.confirm || 'Are you sure?';
            var confirmLabel = form.dataset.confirmButton || 'Delete';

            function proceed() {
                form.dataset.confirmed = 'true';
                form.submit();
            }

            if (window.Swal) {
                window.Swal.fire({
                    title: 'Please confirm',
                    text: message,
                    icon: 'warning',
                    showCancelButton: true,
                    confirmButtonText: confirmLabel,
                    cancelButtonText: 'Keep dish',
                    confirmButtonColor: '#5B21B6',
                    cancelButtonColor: '#EDE9FE',
                    reverseButtons: true
                }).then(function (result) {
                    if (result.isConfirmed) {
                        proceed();
                    }
                });

                return;
            }

            if (window.confirm(message)) {
                proceed();
            }
        });
    });
}());
