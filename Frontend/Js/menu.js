let allCategories = [];

async function loadCategoriesForSelects() {
    try {
        allCategories = await apiRequest(API_CATEGORIES);
        const itemSelect = document.getElementById('item-category-id');
        const filterSelect = document.getElementById('filter-category-select');

        itemSelect.innerHTML = '<option value="">Оберіть розділ...</option>' +
            allCategories.map(c => `<option value="${c.id}">${escapeHtml(c.name)}</option>`).join('');

        filterSelect.innerHTML = '<option value="all">Усі розділи (GET /api/MenuItems)</option>' +
            allCategories.map(c => `<option value="${c.id}">${escapeHtml(c.name)}</option>`).join('');
    } catch (err) {
        showToast(`Не вдалося завантажити розділи: ${err.message}`, true);
    }
}

async function loadMenuItems(categoryId = 'all', customHeading = 'Наше меню') {
    try {
        const url = categoryId === 'all'
            ? API_MENU_ITEMS
            : `${API_CATEGORIES}/${categoryId}/items`;

        const items = await apiRequest(url);
        document.getElementById('menu-heading').textContent = customHeading;
        renderMenuItemsTable(items);
    } catch (err) {
        showToast(`Помилка завантаження меню: ${err.message}`, true);
    }
}

function renderMenuItemsTable(items) {
    const tbody = document.getElementById('menu-items-tbody');
    if (!items.length) {
        tbody.innerHTML = '<tr><td colspan="7" class="center">У цьому розділі поки немає позицій.</td></tr>';
        return;
    }

    tbody.innerHTML = items.map(item => `
        <tr>
            <td>${item.id}</td>
            <td><strong>${escapeHtml(item.name)}</strong></td>
            <td>${escapeHtml(item.description)}</td>
            <td>
                ${item.volumeMl} мл
                ${item.isLargePortion ? '<span class="large-portion-text">Велика порція</span>' : ''}
            </td>
            <td>${item.basePriceUah} UAH</td>
            <td><strong>${escapeHtml(item.displayPrice)}</strong></td>
            <td>
                <div class="actions-wrap">
                    <button type="button" class="btn btn-secondary btn-sm" onclick="startEditMenuItem(${item.id})">Змінити</button>
                    <button type="button" class="btn btn-brown-dark btn-sm" onclick="deleteMenuItem(${item.id})">Видалити</button>
                </div>
            </td>
        </tr>
    `).join('');
}

window.startEditMenuItem = async function (id) {
    try {
        const item = await apiRequest(`${API_MENU_ITEMS}/${id}`);
        document.getElementById('item-id').value = item.id;
        document.getElementById('item-name').value = item.name;
        document.getElementById('item-description').value = item.description;
        document.getElementById('item-price').value = item.basePriceUah;
        document.getElementById('item-volume').value = item.volumeMl;
        document.getElementById('item-category-id').value = item.categoryId;

        document.getElementById('save-item-btn').textContent = 'Оновити позицію';
        document.getElementById('cancel-item-edit-btn').classList.remove('hidden');
    } catch (err) {
        showToast(err.message, true);
    }
};

function resetMenuItemForm() {
    document.getElementById('menu-item-form').reset();
    document.getElementById('item-id').value = '';
    document.getElementById('save-item-btn').textContent = 'Додати в меню';
    document.getElementById('cancel-item-edit-btn').classList.add('hidden');
}

window.deleteMenuItem = async function (id) {
    try {
        await apiRequest(`${API_MENU_ITEMS}/${id}`, { method: 'DELETE' });
        showToast(`Позицію #${id} видалено.`);
        await loadMenuItems();
    } catch (err) {
        showToast(err.message, true);
    }
};

document.addEventListener('DOMContentLoaded', async () => {
    await loadCategoriesForSelects();
    await loadMenuItems();

    // Збереження (POST / PUT)
    document.getElementById('menu-item-form').addEventListener('submit', async (e) => {
        e.preventDefault();
        const id = document.getElementById('item-id').value;
        const payload = {
            name: document.getElementById('item-name').value.trim(),
            description: document.getElementById('item-description').value.trim(),
            price: parseFloat(document.getElementById('item-price').value),
            volumeMl: parseInt(document.getElementById('item-volume').value, 10),
            categoryId: parseInt(document.getElementById('item-category-id').value, 10)
        };

        const isEdit = Boolean(id);
        const url = isEdit ? `${API_MENU_ITEMS}/${id}` : API_MENU_ITEMS;
        const method = isEdit ? 'PUT' : 'POST';

        try {
            await apiRequest(url, {
                method,
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(payload)
            });

            showToast(isEdit ? `Позицію #${id} оновлено!` : 'Нову позицію додано до меню!');
            resetMenuItemForm();
            await loadMenuItems();
        } catch (err) {
            showToast(err.message, true);
        }
    });

    document.getElementById('cancel-item-edit-btn').addEventListener('click', resetMenuItemForm);
    document.getElementById('reload-items-btn').addEventListener('click', () => loadMenuItems());

    document.getElementById('delete-all-items-btn').addEventListener('click', async () => {
        if (!confirm('Видалити всі позиції з меню?')) return;
        try {
            await apiRequest(API_MENU_ITEMS, { method: 'DELETE' });
            showToast('Усі позиції меню очищено.');
            await loadMenuItems();
        } catch (err) {
            showToast(err.message, true);
        }
    });

    // Вкладки «Усе меню / Кава / Десерти»
    document.querySelectorAll('.tab-btn').forEach(btn => {
        btn.addEventListener('click', async () => {
            document.querySelectorAll('.tab-btn').forEach(b => b.classList.remove('active'));
            btn.classList.add('active');

            if (btn.dataset.filter === 'all') {
                document.getElementById('filter-category-select').value = 'all';
                await loadMenuItems('all', 'Наше меню');
                return;
            }

            const targetName = btn.dataset.filterName.toLowerCase();
            const foundCategory = allCategories.find(c => c.name.toLowerCase().includes(targetName));

            if (!foundCategory) {
                showToast(`Розділ «${btn.textContent}» ще не створено. Додайте його в «Особистому кабінеті».`, true);
                return;
            }

            document.getElementById('filter-category-select').value = foundCategory.id;
            await loadMenuItems(foundCategory.id, `Розділ: ${foundCategory.name}`);
        });
    });

    // Фільтр за випадаючим списком
    document.getElementById('filter-category-select').addEventListener('change', async (e) => {
        const val = e.target.value;
        if (val === 'all') {
            await loadMenuItems('all', 'Наше меню');
        } else {
            const cat = allCategories.find(c => String(c.id) === val);
            await loadMenuItems(val, cat ? `${cat.name}` : 'Наше меню');
        }
    });

    // Пошук за ID
    document.getElementById('search-category-btn')?.addEventListener('click', async () => {
        const id = document.getElementById('search-id-input').value;
        if (!id) return showToast('Введіть ID розділу для пошуку.', true);

        try {
            // 1. Отримуємо інформацію про саму категорію (GET /api/Categories/{id})
            const cat = await apiRequest(`${API_CATEGORIES}/${id}`);

            // 2. Отримуємо всі позиції цієї категорії (GET /api/Categories/{id}/items)
            const items = await apiRequest(`${API_CATEGORIES}/${id}/items`);

            // 3. Оновлюємо заголовок, підзаголовок, селект і таблицю на сторінці
            document.getElementById('menu-heading').textContent = `Розділ #${cat.id}: ${cat.name}`;
            const subtitle = document.querySelector('#menu-heading + .muted');
            if (subtitle) subtitle.textContent = cat.description;

            const filterSelect = document.getElementById('filter-category-select');
            if (filterSelect) filterSelect.value = String(cat.id);

            document.querySelectorAll('.tab-btn').forEach(b => b.classList.remove('active'));
            renderMenuItemsTable(items);
            showToast(`Відображено розділ «${cat.name}» (${items.length} поз.)`);
        } catch (err) {
            showToast(err.message, true);
        }
    });
});