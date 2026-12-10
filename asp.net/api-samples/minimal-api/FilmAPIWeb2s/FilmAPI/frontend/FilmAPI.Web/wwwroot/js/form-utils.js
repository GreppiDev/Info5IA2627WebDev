// Funzioni di utilità condivise dalle pagine di aggiunta, modifica e cancellazione

function esc(value) {
    return String(value).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
}

// Estrae un messaggio leggibile da una risposta HTTP di errore (anche dagli errori di validazione)
async function messaggioErrore(response, fallback) {
    try {
        if (response.headers.get('Content-Type')?.includes('json')) {
            const data = await response.json();
            if (data.errors) {
                return Object.values(data.errors).flat().join('\n');
            }
            if (data.message || data.title) {
                return data.message || data.title;
            }
        }
    } catch {
        // si usa il messaggio di default
    }
    return `${fallback} (HTTP ${response.status})`;
}

// Riempie una <select> con le opzioni {value, text}
function riempiSelect(select, items, selectedValue) {
    select.innerHTML = items.map(i => `<option value="${esc(i.value)}">${esc(i.text)}</option>`).join('');
    if (selectedValue !== undefined) {
        select.value = String(selectedValue);
    }
}
