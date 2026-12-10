function renderStoredReviews() {
    const list = document.getElementById('reviews-list');
    if (!list) return;
    const saved = JSON.parse(localStorage.getItem('verona_reviews') || '[]');
    saved.forEach(r => {
        const li = document.createElement('li');
        li.innerHTML = `<strong>${escapeHtml(r.author)}:</strong> ${escapeHtml(r.text)}`;
        list.prepend(li);
    });
}

document.addEventListener('DOMContentLoaded', () => {
    initModals();
    renderStoredReviews();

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

        const list = document.getElementById('reviews-list');
        const li = document.createElement('li');
        li.innerHTML = `<strong>${escapeHtml(author)}:</strong> ${escapeHtml(text)}`;
        list.prepend(li);

        document.getElementById('review-author').value = '';
        document.getElementById('review-text').value = '';
        document.getElementById('review-modal')?.classList.add('hidden');
        showToast('Дякуємо за ваш відгук!');
    });
});