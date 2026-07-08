const SessionTimer = (function () {
    'use strict';

    const INACTIVITY_LIMIT_SECONDS = 15 * 60;
    const WARNING_BEFORE_SECONDS = 60;

    let inactivityTimeout = null;
    let countdownInterval = null;
    let countdownSeconds = 0;
    let modalInstance = null;
    let isActive = true;

    const ACTIVITY_EVENTS = ['mousedown', 'mousemove', 'keydown', 'scroll', 'touchstart', 'click'];

    function handleActivity() {
        if (!isActive) return;
        resetInactivityTimer();
    }

    function resetInactivityTimer() {
        clearTimeout(inactivityTimeout);
        hideWarning();

        if (!isActive) return;

        const warningDelayMs = (INACTIVITY_LIMIT_SECONDS - WARNING_BEFORE_SECONDS) * 1000;
        inactivityTimeout = setTimeout(showWarning, warningDelayMs);
    }

    function showWarning() {
        countdownSeconds = WARNING_BEFORE_SECONDS;
        updateCountdownDisplay();

        const modalEl = document.getElementById('sessionExpiryModal');
        if (!modalEl) return;

        modalInstance = new bootstrap.Modal(modalEl, { backdrop: 'static', keyboard: false });
        modalInstance.show();

        countdownInterval = setInterval(function () {
            countdownSeconds--;
            updateCountdownDisplay();

            if (countdownSeconds <= 0) {
                performLogout();
            }
        }, 1000);
    }

    function updateCountdownDisplay() {
        const el = document.getElementById('sessionCountdown');
        if (el) {
            el.textContent = countdownSeconds;
        }
    }

    function hideWarning() {
        if (countdownInterval !== null) {
            clearInterval(countdownInterval);
            countdownInterval = null;
        }

        if (modalInstance) {
            modalInstance.hide();
            modalInstance = null;
        }
    }

    function getAntiForgeryToken() {
        const tokenEl = document.querySelector('input[name="__RequestVerificationToken"]');
        return tokenEl ? tokenEl.value : '';
    }

    function extendSession() {
        const token = getAntiForgeryToken();

        fetch('/Account/ExtenderSesion', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/x-www-form-urlencoded',
                'RequestVerificationToken': token
            },
            body: '__RequestVerificationToken=' + encodeURIComponent(token)
        })
            .then(function (res) {
                if (!res.ok) throw new Error('Sesión no renovada');
                return res.json();
            })
            .then(function (data) {
                if (data.exito) {
                    hideWarning();
                    resetInactivityTimer();
                } else {
                    performLogout();
                }
            })
            .catch(function () {
                performLogout();
            });
    }

    function performLogout() {
        hideWarning();
        clearTimeout(inactivityTimeout);
        isActive = false;

        removeEventListeners();

        const token = getAntiForgeryToken();

        fetch('/Account/Logout', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/x-www-form-urlencoded',
                'RequestVerificationToken': token
            },
            body: '__RequestVerificationToken=' + encodeURIComponent(token)
        })
            .finally(function () {
                window.location.href = '/Account/Login';
            });
    }

    function addEventListeners() {
        ACTIVITY_EVENTS.forEach(function (evt) {
            document.addEventListener(evt, handleActivity, { passive: true });
        });

        const btnExtend = document.getElementById('btnExtendSession');
        if (btnExtend) {
            btnExtend.addEventListener('click', extendSession);
        }
    }

    function removeEventListeners() {
        ACTIVITY_EVENTS.forEach(function (evt) {
            document.removeEventListener(evt, handleActivity);
        });

        const btnExtend = document.getElementById('btnExtendSession');
        if (btnExtend) {
            btnExtend.removeEventListener('click', extendSession);
        }
    }

    function init() {
        addEventListeners();
        resetInactivityTimer();
    }

    function destroy() {
        hideWarning();
        clearTimeout(inactivityTimeout);
        isActive = false;
        removeEventListeners();
    }

    return {
        init: init,
        destroy: destroy,
        reset: resetInactivityTimer
    };
})();
