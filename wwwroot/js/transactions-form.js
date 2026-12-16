// Фильтрация категорий по типу операции + показ/скрытие блока направления перевода.
// Используется на страницах Create и Edit.
(function () {
    const typeSelect = document.getElementById('typeSelect');
    const transferBlock = document.getElementById('transferDirectionBlock');
    const categoryBlock = document.getElementById('categoryBlock');
    const categorySelect = document.getElementById('categorySelect');

    if (!typeSelect || !categorySelect) return;

    function updateFormVisibility() {
        const selectedType = typeSelect.value;
        const isTransfer = selectedType === 'Transfer';

        if (transferBlock) transferBlock.style.display = isTransfer ? 'block' : 'none';
        if (categoryBlock) categoryBlock.style.display = isTransfer ? 'none' : 'block';

        if (!isTransfer) {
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