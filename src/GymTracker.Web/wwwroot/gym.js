// Cose che devono rispondere subito anche con una connessione lenta: girano nel browser,
// senza aspettare il server (con Blazor Server ogni click è un giro sul websocket).

// ---- Timer -------------------------------------------------------------------------------
// Blazor rende l'elemento vuoto e non ne tocca mai il contenuto: il testo lo scrive solo questo script.
// Così il server non manda un aggiornamento al secondo, e il timer resta giusto anche durante una riconnessione.

function format(ms) {
    const total = Math.max(0, Math.floor(ms / 1000));
    const h = Math.floor(total / 3600), m = Math.floor((total % 3600) / 60), s = total % 60;
    const ss = String(s).padStart(2, "0");
    return h > 0 ? `${h}:${String(m).padStart(2, "0")}:${ss}` : `${m}:${ss}`;
}

const live = new Set();
let ticker = null;

function tickAll() {
    for (const el of live) el.update();
}

class TimerElement extends HTMLElement {
    static observedAttributes = ["since", "seconds"];
    connectedCallback() {
        live.add(this);
        ticker ??= setInterval(tickAll, 500);
        this.update();
    }
    disconnectedCallback() {
        live.delete(this);
        if (live.size === 0) { clearInterval(ticker); ticker = null; }
    }
    attributeChangedCallback() { if (this.isConnected) this.update(); }
    get since() { return Number(this.getAttribute("since")); }
    setText(text) { if (this.textContent !== text) this.textContent = text; }
}

// Tempo trascorso da "since" (millisecondi Unix).
customElements.define("gt-elapsed", class extends TimerElement {
    update() { this.setText(format(Date.now() - this.since)); }
});

// Recupero: conto alla rovescia di "seconds" a partire da "since". Finito, mostra il tempo in più
// e mette l'attributo "done" (la pagina cambia colore ed etichetta via CSS); dopo 5 minuti in più, "stale".
customElements.define("gt-rest", class extends TimerElement {
    update() {
        const left = this.since + Number(this.getAttribute("seconds")) * 1000 - Date.now();
        this.toggleAttribute("done", left <= 0);
        this.toggleAttribute("stale", left < -5 * 60 * 1000);
        this.setText(left > 0 ? format(left + 999) : "+" + format(-left));
    }
});

document.addEventListener("visibilitychange", () => { if (!document.hidden) tickAll(); });

// ---- Stepper peso / ripetizioni -----------------------------------------------------------
// I bottoni +/- cambiano il valore subito, nel browser. Il server lo riceve con un normale evento
// "change" (quello che ascolta @bind), una volta sola: dopo una pausa nei tocchi, oppure appena si
// tocca altro (es. "Registra serie": l'evento parte prima del click, quindi il server ha già il valore).

const pending = new Set();
let flushTimer = null;

function flush() {
    clearTimeout(flushTimer);
    for (const input of pending) input.dispatchEvent(new Event("change", { bubbles: true }));
    pending.clear();
}

document.addEventListener("click", e => {
    const btn = e.target.closest("button[data-step]");
    if (!btn) return;
    const input = document.getElementById(btn.dataset.target);
    if (!input) return;
    const step = Number(btn.dataset.step), min = Number(btn.dataset.min ?? 0);
    const current = parseFloat(input.value.replace(",", ".")) || 0;
    input.value = String(Math.max(min, Math.round((current + step) * 100) / 100));
    pending.add(input);
    clearTimeout(flushTimer);
    flushTimer = setTimeout(flush, 700);
});

document.addEventListener("pointerdown", e => {
    if (pending.size && !e.target.closest("button[data-step]")) flush();
}, true);
document.addEventListener("visibilitychange", () => { if (document.hidden) flush(); });
