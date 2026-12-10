document.addEventListener('DOMContentLoaded', async () => {
    initModals();

    // Завантажуємо меню у випадаючий список для швидкої оплати
    try {
        const items = await apiRequest(API_MENU_ITEMS);
        const select = document.getElementById('payment-item-select');
        if (select) {
            select.innerHTML = items.length
                ? items.map(i => `<option value="${i.id}">${escapeHtml(i.name)} — ${escapeHtml(i.displayPrice)}</option>`).join('')
                : '<option value="">Меню порожнє</option>';
        }
    } catch (err) {
        showToast(`Помилка завантаження меню: ${err.message}`, true);
    }

    // Оплата
    document.getElementById('open-payment-btn')?.addEventListener('click', () => {
        document.getElementById('payment-modal')?.classList.remove('hidden');
    });

    document.getElementById('confirm-payment-btn')?.addEventListener('click', () => {
        const select = document.getElementById('payment-item-select');
        const selectedText = select?.options[select.selectedIndex]?.text || 'замовлення';
        document.getElementById('payment-modal')?.classList.add('hidden');
        showToast(`Оплату за «${selectedText}» успішно прийнято! Дякуємо, що обираєте VeronaCoffee.`);
    });

    // Відгук
    document.getElementById('open-review-btn')?.addEventListener('click', () => {
        document.getElementById('review-modal')?.classList.remove('hidden');
    });

    document.getElementById('submit-review-btn')?.addEventListener('click', () => {
        const author = document.getElementById('review-author').value.trim() || 'Гість';
        const text = document.getElementById('review-text').value.trim();
        if (!text) return showToast('Напишіть текст відгуку перед відправкою.', true);

        const saved = JSON.parse(localStorage.getItem('verona_reviews') || '[]');
        saved.push({ author, text });
        localStorage.setItem('verona_reviews', JSON.stringify(saved));

        document.getElementById('review-author').value = '';
        document.getElementById('review-text').value = '';
        document.getElementById('review-modal')?.classList.add('hidden');
        showToast('Дякуємо за ваш відгук!');
    });
});