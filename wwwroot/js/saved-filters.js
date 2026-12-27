(function () {
    const saveForm = document.getElementById('saveFilterForm');
    if (!saveForm) return;

    const modal = document.getElementById('saveFilterModal');
    const filtersForm = document.getElementById('filtersForm');

    function getToken() {
        return saveForm.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
    }

    // При открытии модалки — заполняем скрытые поля текущими параметрами из формы фильтров
    if (modal) {
        modal.addEventListener('show.bs.modal', function () {
            if (!filtersForm) return;

            function val(name) {
                const el = filtersForm.querySelector(`[name="${name}"]`);
                return el ? el.value : '';
            }

            const fields = ['startDate', 'endDate', 'typeFilter', 'tagFilter', 'search',
                'categoryFilter', 'minAmount', 'maxAmount', 'pageSize'];

            fields.forEach(name => {
                let input = saveForm.querySelector(`input[name="${name}"]`);
                if (!input) {
                    input = document.createElement('input');
                    input.type = 'hidden';
                    input.name = name;
                    saveForm.appendChild(input);
                }
                input.value = val(name);
            });

            document.getElementById('savedFilterName').value = '';
        });
    }

    saveForm.addEventListener('submit', async function (e) {
        e.preventDefault();

        const name = document.getElementById('savedFilterName').value.trim();
        if (!name) return;

        const body = new URLSearchParams();
        body.append('Name', name);
        body.append('__RequestVerificationToken', getToken());

        // Добавляем все скрытые поля (параметры фильтра)
        saveForm.querySelectorAll('input[type="hidden"]').forEach(inp => {
            if (inp.name && inp.name !== '__RequestVerificationToken') {
                body.append(inp.name, inp.value);
            }
        });

        const resp = await fetch('/SavedFilters/Save', {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body
        });

        if (!resp.ok) {
            const err = await resp.json().catch(() => ({}));
            alert(err.error || 'Не удалось сохранить фильтр');
            return;
        }

        // Закрываем модалку и перезагружаем страницу
        const bsModal = bootstrap.Modal.getInstance(modal);
        if (bsModal) bsModal.hide();
        location.reload();
    });

    // Удаление сохранённого фильтра (вызывается из onclick)
    window.deleteSavedFilter = async function (id) {
        if (!confirm('Удалить сохранённый фильтр?')) return;

        const body = new URLSearchParams();
        body.append('id', id);
        body.append('__RequestVerificationToken', getToken());

        const resp = await fetch('/SavedFilters/Delete', {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body
        });

        if (resp.ok) {
            location.reload();
        }
    };
})();