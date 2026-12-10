const API_CATEGORIES = '/api/Categories';
const API_MENU_ITEMS = '/api/MenuItems';

function showToast(message, isError = false) {
    const toast = document.getElementById('toast');
    if (!toast) return;
    toast.textContent = message;
    toast.classList.toggle('error', isError);
    toast.classList.remove('hidden');

    clearTimeout(window._toastTimer);
    window._toastTimer = setTimeout(() => {
        toast.classList.add('hidden');
    }, 4500);
}

async function handleApiError(response) {
    try {
        const text = await response.text();
        if (!text) return `Помилка HTTP ${response.status}`;
        const json = JSON.parse(text);
        if (json.errors) {
            return Object.values(json.errors).flat().join(' | ');
        }
        return json.title || text;
    } catch {
        return `Помилка запиту (${response.status})`;
    }
}

async function apiRequest(url, options = {}) {
    const response = await fetch(url, options);
    if (!response.ok) {
        throw new Error(await handleApiError(response));
    }
    const text = await response.text();
    return text ? JSON.parse(text) : null;
}

function escapeHtml(str) {
    return String(str ?? '')
        .replaceAll('&', '&amp;')
        .replaceAll('<', '&lt;')
        .replaceAll('>', '&gt;')
        .replaceAll('"', '&quot;');
}

function initModals() {
    document.querySelectorAll('[data-close-modal]').forEach(btn => {
        btn.addEventListener('click', () => {
            document.getElementById(btn.dataset.closeModal)?.classList.add('hidden');
        });
    });
}