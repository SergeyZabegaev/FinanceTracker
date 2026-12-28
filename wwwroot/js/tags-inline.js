(function () {
    const tagInput = document.getElementById('tagInput');
    const suggestions = document.getElementById('tagSuggestions');
    const selectedTags = document.getElementById('selectedTags');
    const form = tagInput?.closest('form');

    if (!tagInput || !suggestions || !selectedTags || !form) return;

    let allTags = [];
    let chosen = [];

    // Загружаем существующие теги
    fetch('/Tags/List')
        .then(r => r.json())
        .then(data => { allTags = data; });

    function getToken() {
        return form.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
    }

    function renderChosen() {
        selectedTags.innerHTML = '';
        chosen.forEach((t, idx) => {
            const el = document.createElement('span');
            el.className = 'badge bg-info text-dark me-1 mb-1';
            el.innerHTML = `${t.name} <span style="cursor:pointer" data-idx="${idx}">✖</span>`;
            el.querySelector('span').addEventListener('click', () => {
                chosen.splice(idx, 1);
                renderChosen();
            });
            selectedTags.appendChild(el);
        });

        form.querySelectorAll('input[name="tagIds"]').forEach(h => h.remove());
        chosen.forEach(t => {
            const inp = document.createElement('input');
            inp.type = 'hidden';
            inp.name = 'tagIds';
            inp.value = t.id;
            form.appendChild(inp);
        });
    }

    function renderSuggestions(term) {
        suggestions.innerHTML = '';
        const q = term.trim().toLowerCase();
        if (!q) { suggestions.style.display = 'none'; return; }

        const matches = allTags.filter(t =>
            t.name.toLowerCase().includes(q) && !chosen.some(c => c.id === t.id));

        matches.slice(0, 10).forEach(t => {
            const item = document.createElement('div');
            item.className = 'list-group-item list-group-item-action d-flex justify-content-between align-items-center';

            const nameSpan = document.createElement('span');
            nameSpan.textContent = t.name;
            nameSpan.style.cursor = 'pointer';
            nameSpan.addEventListener('click', () => addTag(t));

            const actions = document.createElement('span');

            const renameBtn = document.createElement('button');
            renameBtn.type = 'button';
            renameBtn.className = 'btn btn-sm btn-outline-secondary me-1';
            renameBtn.textContent = '✏️';
            renameBtn.title = 'Переименовать';
            renameBtn.addEventListener('click', async (e) => {
                e.stopPropagation();
                const newName = prompt('Новое название тега:', t.name);
                if (!newName || newName.trim() === t.name) return;

                const resp = await fetch('/Tags/Rename', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
                    body: new URLSearchParams({
                        id: t.id,
                        name: newName.trim(),
                        __RequestVerificationToken: getToken()
                    })
                });

                if (resp.ok) {
                    const data = await resp.json();
                    t.name = data.name;
                    const chosenTag = chosen.find(c => c.id === t.id);
                    if (chosenTag) chosenTag.name = data.name;
                    renderChosen();
                    renderSuggestions(term);
                } else {
                    alert('Не удалось переименовать (возможно, дубль)');
                }
            });

            const deleteBtn = document.createElement('button');
            deleteBtn.type = 'button';
            deleteBtn.className = 'btn btn-sm btn-outline-danger';
            deleteBtn.textContent = '🗑️';
            deleteBtn.title = 'Удалить';
            deleteBtn.addEventListener('click', async (e) => {
                e.stopPropagation();
                if (!confirm(`Удалить тег «${t.name}»?`)) return;

                const resp = await fetch('/Tags/Delete', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
                    body: new URLSearchParams({
                        id: t.id,
                        __RequestVerificationToken: getToken()
                    })
                });

                if (resp.ok) {
                    allTags = allTags.filter(x => x.id !== t.id);
                    chosen = chosen.filter(x => x.id !== t.id);
                    renderChosen();
                    renderSuggestions(term);
                }
            });

            actions.appendChild(renameBtn);
            actions.appendChild(deleteBtn);
            item.appendChild(nameSpan);
            item.appendChild(actions);
            suggestions.appendChild(item);
        });

        if (matches.length === 0) {
            const item = document.createElement('button');
            item.type = 'button';
            item.className = 'list-group-item list-group-item-action text-primary';
            item.textContent = `Создать тег «${term.trim()}»`;
            item.addEventListener('click', () => quickCreate(term.trim()));
            suggestions.appendChild(item);
        }

        suggestions.style.display = suggestions.children.length ? 'block' : 'none';
    }

    function addTag(tag) {
        if (chosen.some(c => c.id === tag.id)) return;
        chosen.push(tag);
        renderChosen();
        tagInput.value = '';
        suggestions.style.display = 'none';
    }

    async function quickCreate(name) {
        const resp = await fetch('/Tags/QuickCreate', {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: new URLSearchParams({ name, __RequestVerificationToken: getToken() })
        });
        if (!resp.ok) return;
        const data = await resp.json();
        allTags.push(data);
        addTag(data);
    }

    tagInput.addEventListener('input', e => renderSuggestions(e.target.value));
    tagInput.addEventListener('keydown', e => {
        if (e.key === 'Enter') {
            e.preventDefault();
            const term = tagInput.value.trim();
            if (!term) return;
            const existing = allTags.find(t => t.name.toLowerCase() === term.toLowerCase());
            if (existing) addTag(existing);
            else quickCreate(term);
        }
    });

    // Предзаполнить выбранные теги (для Edit)
    const initial = form.getAttribute('data-selected-tags');
    if (initial) {
        try {
            chosen = JSON.parse(initial);
            renderChosen();
        } catch { }
    }
})();