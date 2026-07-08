var SessionTimer = (function () {
    'use strict';

    var INACTIVITY_LIMIT_SECONDS = 60;
    var WARNING_BEFORE_SECONDS = 30;

    var LOGOUT_URL = '/Account/Logout';
    var EXTEND_URL = '/Account/ExtenderSesion';
    var LOGIN_URL = '/Account/Login?expired=true';

    var MODAL_ID = 'sessionExpiryModal';
    var COUNTDOWN_ID = 'sessionCountdown';
    var EXTEND_BTN_ID = 'btnExtendSession';

    var TOAST_ID = 'sessionExpiredToast';
    var TOAST_COUNTDOWN_ID = 'sessionToastCountdown';
    var TOAST_PROGRESS_ID = 'sessionToastProgressBar';

    var lastActivity = Date.now();
    var inactivityCheckInterval = null;
    var countdownInterval = null;
    var modalInstance = null;
    var isWarningActive = false;
    var isActive = false;

    var ACTIVITY_EVENTS = ['mousedown', 'mousemove', 'keydown', 'scroll', 'touchstart', 'click'];

    function updateLastActivity() {
        lastActivity = Date.now();
    }

    function getInactivitySeconds() {
        return Math.floor((Date.now() - lastActivity) / 1000);
    }

    function handleActivity() {
        if (!isActive) return;

        if (isWarningActive) return;

        updateLastActivity();
    }

    function startInactivityCheck() {
        stopInactivityCheck();

        inactivityCheckInterval = setInterval(function () {
            if (!isActive) {
                stopInactivityCheck();
                return;
            }

            var elapsed = getInactivitySeconds();
            var warningThreshold = INACTIVITY_LIMIT_SECONDS - WARNING_BEFORE_SECONDS;

            if (elapsed >= INACTIVITY_LIMIT_SECONDS) {
                stopInactivityCheck();
                performLogout();
            } else if (elapsed >= warningThreshold && !isWarningActive) {
                showWarning();
            }
        }, 500);
    }

    function stopInactivityCheck() {
        if (inactivityCheckInterval !== null) {
            clearInterval(inactivityCheckInterval);
            inactivityCheckInterval = null;
        }
    }

    function showWarning() {
        if (isWarningActive) return;

        var modalEl = document.getElementById(MODAL_ID);
        if (!modalEl) return;

        var elapsed = getInactivitySeconds();
        var remaining = INACTIVITY_LIMIT_SECONDS - elapsed;

        var countdownSeconds = Math.min(remaining, WARNING_BEFORE_SECONDS);
        updateCountdownDisplay(countdownSeconds);

        if (!modalInstance) {
            modalInstance = new bootstrap.Modal(modalEl, { backdrop: 'static', keyboard: false });
        }

        modalInstance.show();
        isWarningActive = true;

        showToast();

        modalEl.addEventListener('hidden.bs.modal', onModalHidden);

        countdownInterval = setInterval(function () {
            countdownSeconds--;
            updateCountdownDisplay(countdownSeconds);

            if (countdownSeconds <= 0) {
                clearInterval(countdownInterval);
                countdownInterval = null;
                performLogout();
            }
        }, 1000);
    }

    function updateCountdownDisplay(seconds) {
        var val = seconds >= 0 ? seconds : 0;
        var elMod = document.getElementById(COUNTDOWN_ID);
        if (elMod) elMod.textContent = val;
        var elToast = document.getElementById(TOAST_COUNTDOWN_ID);
        if (elToast) elToast.textContent = val;
    }

    function hideWarning() {
        isWarningActive = false;

        if (countdownInterval !== null) {
            clearInterval(countdownInterval);
            countdownInterval = null;
        }

        hideToast();

        if (modalInstance) {
            var modalEl = document.getElementById(MODAL_ID);
            if (modalEl) {
                modalEl.removeEventListener('hidden.bs.modal', onModalHidden);
            }
            modalInstance.hide();
        }
    }

    function showToast() {
        var toast = document.getElementById(TOAST_ID);
        if (!toast) return;

        toast.style.cssText = [
            'display:block',
            'position:fixed',
            'top:auto',
            'bottom:24px',
            'right:24px',
            'z-index:99999',
            'width:500px',
            'max-width:calc(100% - 48px)',
            'background:#DFEDFF',
            'border-width:1px 1px 6px 6px',
            'border-style:solid',
            'border-color:#0156AC',
            'border-radius:6px',
            'overflow:hidden',
            'box-shadow:0 6px 24px rgba(0,0,0,0.15)'
        ].join(';');

        var progressBar = document.getElementById(TOAST_PROGRESS_ID);
        if (progressBar) {
            progressBar.style.animation = 'none';
            progressBar.offsetHeight;
            progressBar.style.animation = '';
        }
    }

    function hideToast() {
        var toast = document.getElementById(TOAST_ID);
        if (!toast) return;
        toast.style.opacity = '0';
        toast.style.transition = 'opacity 0.3s ease';
        setTimeout(function () { toast.style.display = 'none'; }, 300);
    }

    function onModalHidden() {
        if (!isWarningActive) return;
        isWarningActive = false;
    }

    function getAntiForgeryToken() {
        var tokenEl = document.querySelector('input[name="__RequestVerificationToken"]');
        return tokenEl ? tokenEl.value : '';
    }

    function extendSession() {
        var token = getAntiForgeryToken();

        fetch(EXTEND_URL, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/x-www-form-urlencoded',
                'RequestVerificationToken': token
            },
            body: '__RequestVerificationToken=' + encodeURIComponent(token)
        })
            .then(function (res) {
                if (!res.ok) throw new Error('Session not renewed');
                return res.json();
            })
            .then(function (data) {
                if (data.exito) {
                    lastActivity = Date.now();
                    hideWarning();
                    startInactivityCheck();
                } else {
                    performLogout();
                }
            })
            .catch(function () {
                performLogout();
            });
    }

    function performLogout() {
        stopInactivityCheck();
        hideWarning();
        removeEventListeners();
        isActive = false;

        var token = getAntiForgeryToken();

        fetch(LOGOUT_URL, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/x-www-form-urlencoded',
                'RequestVerificationToken': token
            },
            body: '__RequestVerificationToken=' + encodeURIComponent(token)
        })
            .finally(function () {
                window.location.href = LOGIN_URL;
            });
    }

    function handleVisibilityChange() {
        if (!isActive) return;

        if (document.hidden) {
            stopInactivityCheck();
        } else {
            var elapsed = getInactivitySeconds();
            if (elapsed >= INACTIVITY_LIMIT_SECONDS) {
                performLogout();
            } else {
                updateLastActivity();
                if (isWarningActive) {
                    hideWarning();
                }
                startInactivityCheck();
            }
        }
    }

    function addEventListeners() {
        var i;
        for (i = 0; i < ACTIVITY_EVENTS.length; i++) {
            document.addEventListener(ACTIVITY_EVENTS[i], handleActivity, { passive: true });
        }

        document.addEventListener('visibilitychange', handleVisibilityChange);

        var btnExtend = document.getElementById(EXTEND_BTN_ID);
        if (btnExtend) {
            btnExtend.addEventListener('click', extendSession);
        }
    }

    function removeEventListeners() {
        var i;
        for (i = 0; i < ACTIVITY_EVENTS.length; i++) {
            document.removeEventListener(ACTIVITY_EVENTS[i], handleActivity);
        }

        document.removeEventListener('visibilitychange', handleVisibilityChange);

        var btnExtend = document.getElementById(EXTEND_BTN_ID);
        if (btnExtend) {
            btnExtend.removeEventListener('click', extendSession);
        }
    }

    function init() {
        if (isActive) return;

        isActive = true;
        lastActivity = Date.now();
        addEventListeners();
        startInactivityCheck();
    }

    function destroy() {
        stopInactivityCheck();
        hideWarning();
        removeEventListeners();
        isActive = false;
    }

    return {
        init: init,
        destroy: destroy,
        extendSession: extendSession
    };
})();
