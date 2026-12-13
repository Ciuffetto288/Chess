(function () {
    let audioContext;

    function getAudioContext() {
        const AudioCtor = window.AudioContext || window.webkitAudioContext;
        if (!AudioCtor) {
            return null;
        }

        if (!audioContext) {
            audioContext = new AudioCtor();
        }

        if (audioContext.state === "suspended") {
            audioContext.resume();
        }

        return audioContext;
    }

    function tone(context, frequency, duration, delay, type, volume) {
        const start = context.currentTime + delay;
        const oscillator = context.createOscillator();
        const gain = context.createGain();
        oscillator.type = type || "sine";
        oscillator.frequency.setValueAtTime(frequency, start);
        gain.gain.setValueAtTime(0.0001, start);
        gain.gain.exponentialRampToValueAtTime(volume || 0.035, start + 0.012);
        gain.gain.exponentialRampToValueAtTime(0.0001, start + duration);
        oscillator.connect(gain);
        gain.connect(context.destination);
        oscillator.start(start);
        oscillator.stop(start + duration + 0.03);
    }

    var themeKey = "chess-theme";

    function currentTheme() {
        return document.documentElement.dataset.theme === "light" ? "light" : "dark";
    }

    window.chessApp = {
        getTheme: function () {
            return currentTheme();
        },
        setTheme: function (theme) {
            var next = theme === "light" ? "light" : "dark";
            document.documentElement.dataset.theme = next;
            try {
                localStorage.setItem(themeKey, next);
            } catch (e) {
                // localStorage non disponibile: il tema resta valido per la sessione.
            }
            return next;
        },
        playSound: function (kind) {
            const context = getAudioContext();
            if (!context) {
                return;
            }

            switch (kind) {
                case "capture":
                    tone(context, 190, 0.09, 0, "triangle", 0.055);
                    tone(context, 120, 0.13, 0.045, "sine", 0.06);
                    break;
                case "castle":
                    tone(context, 300, 0.07, 0, "triangle", 0.04);
                    tone(context, 420, 0.09, 0.07, "triangle", 0.04);
                    break;
                case "check":
                    tone(context, 620, 0.09, 0, "sine", 0.045);
                    tone(context, 830, 0.13, 0.08, "sine", 0.045);
                    break;
                case "end":
                    tone(context, 392, 0.28, 0, "sine", 0.035);
                    tone(context, 494, 0.28, 0.02, "sine", 0.03);
                    tone(context, 587, 0.36, 0.04, "sine", 0.03);
                    break;
                default:
                    tone(context, 420, 0.07, 0, "sine", 0.035);
                    tone(context, 260, 0.055, 0.025, "sine", 0.02);
                    break;
            }
        }
    };
})();
