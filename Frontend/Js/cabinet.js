let allCategories = [];

async function loadCategories() {
    try {
        allCategories = await apiRequest(API_CATEGORIES);
        renderCategoriesTable(allCategories);
    } catch (err) {
        showToast(`Не вдалося завантажити розділи: ${err.message}`, true);
    }
}

function renderCategoriesTable(categories) {
    const tbody = document.getElementById('categories-tbody');
    if (!categories.length) {
        tbody.innerHTML = '<tr><td colspan="4" class="center">Розділів поки немає. Натисніть «+ Створити Кава і Десерти» або додайте власний.</td></tr>';
        return;
    }

    tbody.innerHTML = categories.map(cat => `
        <tr>
            <td>${cat.id}</td>
            <td><strong>${escapeHtml(cat.name)}</strong></td>
            <td>${escapeHtml(cat.description)}</td>
            <td>
                <div class="actions-wrap">
                    <button type="button" class="btn btn-secondary btn-sm" onclick="startEditCategory(${cat.id})">Змінити</button>
                    <button type="button" class="btn btn-brown-dark btn-sm" onclick="deleteCategory(${cat.id})">Видалити</button>
                </div>
            </td>
        </tr>
    `).join('');
}

window.startEditCategory = async function (id) {
    try {
        const cat = await apiRequest(`${API_CATEGORIES}/${id}`);
        document.getElementById('category-id').value = cat.id;
        document.getElementById('category-name').value = cat.name;
        document.getElementById('category-description').value = cat.description;

        document.getElementById('save-category-btn').textContent = 'Оновити розділ';
        document.getElementById('cancel-category-edit-btn').classList.remove('hidden');
    } catch (err) {
        showToast(err.message, true);
    }
};

function resetCategoryForm() {
    document.getElementById('category-form').reset();
    document.getElementById('category-id').value = '';
    document.getElementById('save-category-btn').textContent = 'Зберегти розділ';
    document.getElementById('cancel-category-edit-btn').classList.add('hidden');
}

window.deleteCategory = async function (id) {
    try {
        await apiRequest(`${API_CATEGORIES}/${id}`, { method: 'DELETE' });
        showToast(`Розділ #${id} видалено.`);
        await loadCategories();
    } catch (err) {
        showToast(err.message, true);
    }
};

document.addEventListener('DOMContentLoaded', async () => {
    await loadCategories();

    document.getElementById('category-form').addEventListener('submit', async (e) => {
        e.preventDefault();
        const id = document.getElementById('category-id').value;
        const payload = {
            name: document.getElementById('category-name').value.trim(),
            description: document.getElementById('category-description').value.trim()
        };

        const isEdit = Boolean(id);
        const url = isEdit ? `${API_CATEGORIES}/${id}` : API_CATEGORIES;
        const method = isEdit ? 'PUT' : 'POST';

        try {
            await apiRequest(url, {
                method,
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(payload)
            });

            showToast(isEdit ? `Розділ #${id} оновлено!` : 'Новий розділ створено!');
            resetCategoryForm();
            await loadCategories();
        } catch (err) {
            showToast(err.message, true);
        }
    });

    document.getElementById('cancel-category-edit-btn').addEventListener('click', resetCategoryForm);

    document.getElementById('delete-all-categories-btn').addEventListener('click', async () => {
        if (!confirm('Видалити всі розділи меню?')) return;
        try {
            await apiRequest(API_CATEGORIES, { method: 'DELETE' });
            showToast('Усі розділи видалено.');
            await loadCategories();
        } catch (err) {
            showToast(err.message, true);
        }
    });

    document.getElementById('seed-default-categories-btn').addEventListener('click', async () => {
        const defaults = [
            { name: 'Кава', description: 'Класичні та авторські кавові напої на основі свіжообсмаженої арабіки' },
            { name: 'Десерти', description: 'Свіжа випічка, чізкейки та авторські солодощі до кави' }
        ];

        try {
            for (const cat of defaults) {
                const exists = allCategories.some(c => c.name.toLowerCase() === cat.name.toLowerCase());
                if (!exists) {
                    await apiRequest(API_CATEGORIES, {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json' },
                        body: JSON.stringify(cat)
                    });
                }
            }
            showToast('Розділи «Кава» та «Десерти» готові!');
            await loadCategories();
        } catch (err) {
            showToast(err.message, true);
        }
    });
});