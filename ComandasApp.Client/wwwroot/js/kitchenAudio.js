window.kitchenAudio = (function () {
    const STORAGE_KEY = "comandas_kitchen_muted";
    let audioCtx = null;

    function getContext() {
        const AudioContextClass = window.AudioContext || window.webkitAudioContext;
        if (!AudioContextClass) return null;
        if (!audioCtx) {
            audioCtx = new AudioContextClass();
        }
        if (audioCtx.state === "suspended") {
            audioCtx.resume().catch(() => {});
        }
        return audioCtx;
    }

    function playTone(freq, startOffset, duration, volume) {
        const ctx = getContext();
        if (!ctx) return;

        const now = ctx.currentTime + startOffset;
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();

        osc.type = "sine";
        osc.frequency.setValueAtTime(freq, now);

        gain.gain.setValueAtTime(0.001, now);
        gain.gain.exponentialRampToValueAtTime(volume, now + 0.02);
        gain.gain.exponentialRampToValueAtTime(0.001, now + duration);

        osc.connect(gain);
        gain.connect(ctx.destination);

        osc.start(now);
        osc.stop(now + duration + 0.02);
    }

    function isMuted() {
        try {
            return localStorage.getItem(STORAGE_KEY) === "true";
        } catch {
            return false;
        }
    }

    function setMuted(muted) {
        try {
            localStorage.setItem(STORAGE_KEY, muted ? "true" : "false");
        } catch {
            // Ignorar si el navegador bloquea storage
        }
    }

    function playNewOrder() {
        if (isMuted()) return false;
        try {
            playTone(880, 0, 0.22, 0.22);      // A5
            playTone(1174.66, 0.14, 0.35, 0.24); // D6
            return true;
        } catch {
            return false;
        }
    }

    function playOrderUpdated() {
        if (isMuted()) return false;
        try {
            playTone(783.99, 0, 0.16, 0.18);   // G5
            playTone(987.77, 0.12, 0.24, 0.20); // B5
            return true;
        } catch {
            return false;
        }
    }

    return {
        isMuted,
        setMuted,
        playNewOrder,
        playOrderUpdated
    };
})();
