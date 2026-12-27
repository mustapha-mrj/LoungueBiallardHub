/**
 * Lounge & Billiard Hub - Script de Chronométrage Actif (Vanilla JS)
 * Conforme section 4.1 du Cahier des Charges :
 * "Chronomètre : calculé côté client (heure courante - HeureDebut, transmise par le serveur).
 * Un rechargement de la page ne remet donc pas le compteur à zéro."
 */

(function () {
    'use strict';

    function pad(n) {
        return n < 10 ? '0' + n : n;
    }

    function formatTime(totalSeconds) {
        if (totalSeconds < 0) totalSeconds = 0;
        var h = Math.floor(totalSeconds / 3600);
        var m = Math.floor((totalSeconds % 3600) / 60);
        var s = Math.floor(totalSeconds % 60);
        return pad(h) + ':' + pad(m) + ':' + pad(s);
    }

    function tick() {
        var now = new Date();
        var elements = document.querySelectorAll('[data-timer-start]');

        elements.forEach(function (el) {
            var startString = el.getAttribute('data-timer-start');
            if (!startString) return;

            var startDate = new Date(startString);
            if (isNaN(startDate.getTime())) return;

            var diffSeconds = Math.max(0, Math.floor((now.getTime() - startDate.getTime()) / 1000));
            var display = formatTime(diffSeconds);

            // Mettre à jour le texte du chronomètre
            var targetSelector = el.getAttribute('data-timer-target');
            var target = targetSelector ? document.querySelector(targetSelector) : el;
            if (target) {
                target.textContent = display;
            }

            // Calcul indicatif en temps réel si tarif horaire présent
            var rateStr = el.getAttribute('data-hourly-rate');
            if (rateStr) {
                var rate = parseFloat(rateStr);
                if (!isNaN(rate) && rate > 0) {
                    var minutes = Math.ceil(diffSeconds / 60); // Arrondi à la minute supérieure
                    var tempsCost = (minutes / 60) * rate;

                    var costTarget = el.getAttribute('data-cost-target');
                    if (costTarget) {
                        var costEl = document.querySelector(costTarget);
                        if (costEl) costEl.textContent = tempsCost.toFixed(2) + ' DH';
                    }

                    // Total indicatif avec conso et minimum spend
                    var consoStr = el.getAttribute('data-conso-reelle');
                    var minStr = el.getAttribute('data-depense-min');
                    var totalTarget = el.getAttribute('data-total-target');

                    if (totalTarget) {
                        var conso = parseFloat(consoStr) || 0;
                        var minSpend = parseFloat(minStr) || 0;
                        var consoRetenue = Math.max(conso, minSpend);
                        var totalNet = tempsCost + consoRetenue;

                        var totalEl = document.querySelector(totalTarget);
                        if (totalEl) totalEl.textContent = totalNet.toFixed(2) + ' DH';
                    }
                }
            }
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        tick();
        setInterval(tick, 1000);
    });

    window.LoungeTimer = {
        formatTime: formatTime,
        refresh: tick
    };
})();
