const App = {
    /**
     * Valida un campo individual según su tipo.
     * @param {HTMLInputElement} input
     * @returns {boolean}
     */
    validarCampo: function (input) {
        const tipo = input.dataset.validate;
        let valido = true;
        let mensaje = '';

        if (tipo === 'email') {
            valido = /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(input.value.trim());
            mensaje = valido ? '' : 'El correo electrónico no tiene un formato válido.';
        } else if (tipo === 'password') {
            const value = input.value;
            valido = value.length >= 8 &&
                     /[A-Z]/.test(value) &&
                     /[0-9]/.test(value);
            mensaje = valido
                ? ''
                : 'La contraseña debe tener al menos 8 caracteres, una mayúscula y un número.';
        }

        input.classList.toggle('is-invalid', !valido && input.value.length > 0);
        input.classList.toggle('is-valid', valido && input.value.length > 0);

        const feedback = document.getElementById(input.id + '-feedback');
        if (feedback) {
            feedback.textContent = mensaje;
        }

        return valido || input.value.length === 0;
    },

    /**
     * Valida todos los campos del formulario.
     * @param {HTMLFormElement} form
     * @returns {boolean}
     */
    validarFormulario: function (form) {
        let formularioValido = true;
        const campos = form.querySelectorAll('[data-validate]');

        campos.forEach(function (input) {
            if (!App.validarCampo(input)) {
                formularioValido = false;
            }
        });

        return formularioValido;
    },

    /**
     * Muestra el spinner en el botón de submit y lo deshabilita.
     * @param {HTMLButtonElement} btn
     */
    mostrarSpinner: function (btn) {
        const texto = document.getElementById('btn-text');
        const spinner = document.getElementById('btn-spinner');
        if (texto) texto.textContent = 'Ingresando...';
        if (spinner) spinner.classList.remove('d-none');
        btn.disabled = true;
    },

    /**
     * Restaura el estado normal del botón de submit.
     * @param {HTMLButtonElement} btn
     */
    ocultarSpinner: function (btn) {
        const texto = document.getElementById('btn-text');
        const spinner = document.getElementById('btn-spinner');
        if (texto) texto.textContent = 'Ingresar';
        if (spinner) spinner.classList.add('d-none');
        btn.disabled = false;
    },

    /**
     * Muestra el resumen de errores de validación del servidor.
     * @param {string[]} errores
     */
    mostrarErrores: function (errores) {
        const summary = document.getElementById('validation-summary');
        if (!summary) return;

        summary.classList.remove('d-none');
        summary.innerHTML = '<ul class="mb-0">' +
            errores.map(function (e) { return '<li>' + e + '</li>'; }).join('') +
            '</ul>';
    }
};

document.addEventListener('DOMContentLoaded', function () {
    // --- Toggle visibilidad de contraseña ---
    const togglePassword = document.getElementById('toggle-password');
    const passwordInput = document.getElementById('login-password');
    const toggleIcon = document.getElementById('toggle-password-icon');

    if (togglePassword && passwordInput) {
        togglePassword.addEventListener('click', function () {
            const isPassword = passwordInput.type === 'password';
            passwordInput.type = isPassword ? 'text' : 'password';
            if (toggleIcon) {
                toggleIcon.src = isPassword ? '/img/icono-ojo-off.svg' : '/img/icono-ojo.svg';
                toggleIcon.alt = isPassword ? 'Ocultar contraseña' : 'Mostrar contraseña';
            }
        });
    }

    // --- Validación dinámica en tiempo real ---
    const form = document.getElementById('login-form');
    if (form) {
        form.querySelectorAll('[data-validate]').forEach(function (input) {
            input.addEventListener('blur', function () {
                App.validarCampo(this);
            });

            input.addEventListener('input', function () {
                App.validarCampo(this);
            });
        });

        form.addEventListener('submit', function (e) {
            if (!App.validarFormulario(this)) {
                e.preventDefault();
                return;
            }

            const btn = document.getElementById('btn-submit');
            if (btn) {
                App.mostrarSpinner(btn);

                // Si hay errores del servidor, restaurar botón
                setTimeout(function () {
                    if (document.querySelector('.alert-danger:not(.d-none)')) {
                        App.ocultarSpinner(btn);
                    }
                }, 2000);
            }
        });
    }

    // --- Manejar errores del servidor en el summary ---
    const summary = document.getElementById('validation-summary');
    if (summary && summary.querySelector('li')) {
        summary.classList.remove('d-none');
    }
});
