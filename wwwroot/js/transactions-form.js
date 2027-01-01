// Форма транзакции (Create/Edit):
// - фильтрация категорий по типу (Income/Expense)
// - показ/скрытие блока «Счёт-получатель» при Type = Transfer
// - скрытие блока «Категория» при Type = Transfer
(function () {
    const typeSelect = document.getElementById('typeSelect');
    const toAccountBlock = document.getElementById('toAccountBlock');
    const categoryBlock = document.getElementById('categoryBlock');
    const categorySelect = document.getElementById('categorySelect');

    if (!typeSelect) return;

    function updateFormVisibility() {
        const selectedType = typeSelect.value;
        const isTransfer = selectedType === 'Transfer';

        if (toAccountBlock) toAccountBlock.style.display = isTransfer ? 'block' : 'none';
        if (categoryBlock) categoryBlock.style.display = isTransfer ? 'none' : 'block';

        if (!isTransfer && categorySelect) {
            const options = categorySelect.options;
            for (let i = 0; i < options.length; i++) {
                const opt = options[i];
                const dataType = opt.getAttribute('data-type');

                if (!dataType) {
                    opt.style.display = '';
                    opt.disabled = false;
                    continue;
                }

                const matches = dataType === selectedType;
                opt.style.display = matches ? '' : 'none';
                opt.disabled = !matches;
            }

            const currentOpt = options[categorySelect.selectedIndex];
            if (currentOpt && currentOpt.getAttribute('data-type') &&
                currentOpt.getAttribute('data-type') !== selectedType) {
                categorySelect.value = '';
            }
        }
    }

    typeSelect.addEventListener('change', updateFormVisibility);
    updateFormVisibility();
})();