// Модальное окно «Пополнить/Снять» на карточке «Сбережения».
// Используется на странице Transactions/Index.
(function () {
    const savingsModal = document.getElementById('savingsModal');
    if (!savingsModal) return;

    savingsModal.addEventListener('show.bs.modal', function (event) {
        const button = event.relatedTarget;
        const direction = button.getAttribute('data-direction');
        document.getElementById('savingsDirection').value = direction;

        const title = savingsModal.querySelector('.modal-title');
        const hint = document.getElementById('savingsHint');

        if (direction === 'ToSavings') {
            title.textContent = 'Пополнить сбережения';
            hint.textContent = 'Сумма будет переведена с основного счёта на сберегательный.';
        } else {
            title.textContent = 'Снять со сбережений';
            hint.textContent = 'Сумма вернётся со сберегательного счёта на основной.';
        }

        document.getElementById('savingsAmount').value = '';
    });
})();