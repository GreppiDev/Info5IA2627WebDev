let apiConfigPromise;

async function apiFetch(path, options) {
    if (!apiConfigPromise) {
        apiConfigPromise = fetch('/api-config').then(response => {
            if (!response.ok) {
                throw new Error(`Configurazione API non disponibile (HTTP ${response.status})`);
            }
            return response.json();
        }).catch(error => {
            apiConfigPromise = undefined;
            throw error;
        });
    }
    const config = await apiConfigPromise;
    return fetch(new URL(path, config.baseUrl), options);
}
