(function () {
    'use strict';

    // --- Tab switching ---
    var tabs = document.querySelectorAll('.profile__tab');
    var panels = document.querySelectorAll('.profile__tab-panel');

    tabs.forEach(function (tab) {
        tab.addEventListener('click', function () {
            tabs.forEach(function (t) { t.classList.remove('profile__tab--active'); });
            panels.forEach(function (p) { p.classList.remove('profile__tab-panel--active'); });

            this.classList.add('profile__tab--active');

            var targetId = this.getAttribute('data-tab');
            var targetPanel = document.getElementById(targetId);
            if (targetPanel) {
                targetPanel.classList.add('profile__tab-panel--active');
            }
        });
    });

    // --- Inline editing ---
    var VALIDATORS = {
        texto: {
            regex: /^.+$/,
            message: 'Este campo no puede estar vacio.'
        },
        email: {
            regex: /^[^\s@]+@[^\s@]+\.[^\s@]+$/,
            message: 'Ingrese un correo electronico valido.'
        },
        telefono: {
            regex: /^\+?\d[\d\s]{6,14}\d$/,
            message: 'Ingrese un numero de telefono valido.'
        },
        dni: {
            regex: /^\d{7,8}$/,
            message: 'Ingrese un DNI valido (7-8 digitos).'
        },
        fecha: {
            regex: /^\d{2}\s*\/\s*\d{2}\s*\/\s*\d{4}$/,
            message: 'Ingrese una fecha valida (DD / MM / AAAA).'
        }
    };

    function enableEditing(input) {
        input.removeAttribute('readonly');
        input.classList.add('profile-form__input--editing');
        input.focus();
        input.select();
        clearFeedback(input);
    }

    function disableEditing(input) {
        var value = input.value.trim();

        if (value !== '') {
            validateField(input);
        }

        if (input.classList.contains('profile-form__input--invalid')) {
            input.removeAttribute('readonly');
        } else {
            input.setAttribute('readonly', '');
            input.classList.remove('profile-form__input--editing');
        }
    }

    function validateField(input) {
        var type = input.getAttribute('data-validate');
        var validator = VALIDATORS[type];
        var feedback = getFeedbackEl(input);
        var value = input.value.trim();

        input.classList.remove('profile-form__input--valid', 'profile-form__input--invalid');

        if (!value && type !== 'texto') {
            return;
        }

        if (validator && value) {
            if (validator.regex.test(value)) {
                input.classList.add('profile-form__input--valid');
                if (feedback) {
                    feedback.textContent = '';
                    feedback.classList.remove('profile-form__feedback--visible');
                }
            } else {
                input.classList.add('profile-form__input--invalid');
                if (feedback) {
                    feedback.textContent = validator.message;
                    feedback.classList.add('profile-form__feedback--visible');
                }
            }
        }
    }

    function clearFeedback(input) {
        input.classList.remove('profile-form__input--valid', 'profile-form__input--invalid');
        var feedback = getFeedbackEl(input);
        if (feedback) {
            feedback.textContent = '';
            feedback.classList.remove('profile-form__feedback--visible');
        }
    }

    function getFeedbackEl(input) {
        var group = input.closest('.profile-form__group');
        return group ? group.querySelector('.profile-form__feedback') : null;
    }

    var editableInputs = document.querySelectorAll('.profile-form__input--editable');

    editableInputs.forEach(function (input) {
        var field = input.closest('.profile-form__field--editable');
        var btn = field ? field.querySelector('.profile-form__edit-btn') : null;

        if (btn) {
            btn.addEventListener('click', function (e) {
                e.preventDefault();
                if (input.hasAttribute('readonly')) {
                    enableEditing(input);
                } else {
                    disableEditing(input);
                }
            });
        }

        input.addEventListener('dblclick', function () {
            if (input.hasAttribute('readonly')) {
                enableEditing(input);
            }
        });

        input.addEventListener('blur', function () {
            if (!input.hasAttribute('readonly')) {
                disableEditing(input);
            }
        });

        input.addEventListener('keydown', function (e) {
            if (e.key === 'Enter' && !input.hasAttribute('readonly')) {
                e.preventDefault();
                disableEditing(input);
            }
        });

        input.addEventListener('input', function () {
            if (!input.hasAttribute('readonly')) {
                clearFeedback(input);
            }
        });
    });
})();
