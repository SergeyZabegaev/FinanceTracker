(function () {
    // Состояние фильтров
    let state = {
        year: null,
        month: null,
        categoryId: null
    };

    const monthBtns = document.querySelectorAll('.month-btn');
    const yearBtn = document.getElementById('yearBtn');
    const yearSelect = document.getElementById('yearSelect');
    const categorySelect = document.getElementById('categorySelect');

    function formatRub(value) {
        return new Intl.NumberFormat('ru-RU', {
            style: 'currency', currency: 'RUB', maximumFractionDigits: 0
        }).format(value);
    }

    function updateActiveButtons() {
        monthBtns.forEach(btn => {
            const m = parseInt(btn.getAttribute('data-month'));
            btn.classList.remove('btn-primary', 'btn-outline-secondary');
            btn.classList.add(state.month === m ? 'btn-primary' : 'btn-outline-secondary');
        });

        if (yearBtn) {
            yearBtn.classList.remove('btn-primary', 'btn-outline-secondary');
            yearBtn.classList.add(state.month === null && state.year !== null ? 'btn-primary' : 'btn-outline-secondary');
        }
    }

    // --- Графики ---
    let monthlyChart = null;
    let categoryChart = null;
    let topChart = null;

    function loadDashboard() {
        updateActiveButtons();

        const params = new URLSearchParams();
        if (state.year) params.append('year', state.year);
        if (state.month) params.append('month', state.month);
        if (state.categoryId) params.append('categoryId', state.categoryId);

        const qs = params.toString() ? `?${params.toString()}` : '';

        // KPI
        fetch('/Dashboard/GetKpi' + qs)
            .then(r => r.json())
            .then(data => {
                document.getElementById('kpiIncome').textContent = formatRub(data.income);
                document.getElementById('kpiExpense').textContent = formatRub(data.expense);
                document.getElementById('kpiBalance').textContent = formatRub(data.balance);

                // Баланс: bg-info / bg-warning
                const balanceCard = document.getElementById('kpiBalanceCard');
                balanceCard.classList.remove('bg-info', 'bg-warning', 'bg-success', 'bg-danger');
                balanceCard.classList.add(data.balance >= 0 ? 'bg-info' : 'bg-warning');

                // Норма сбережений
                document.getElementById('kpiSavingsRate').textContent = data.savingsRate + '%';
                document.getElementById('kpiSavingsAmount').textContent =
                    (data.balance >= 0 ? 'отложено ' : 'перерасход ') + formatRub(Math.abs(data.balance));

                const savingsCard = document.getElementById('kpiSavingsCard');
                savingsCard.classList.remove('bg-info', 'bg-warning', 'bg-success', 'bg-danger', 'bg-primary');
                savingsCard.classList.add(data.savingsRateClass || 'bg-info');
                // Средний чек и количество операций
                const avgEl = document.getElementById('kpiAverageExpense');
                if (avgEl) avgEl.textContent = formatRub(data.averageExpense);

                const cntEl = document.getElementById('kpiOperationsCount');
                if (cntEl) cntEl.textContent = data.operationsCount;
                setChange('kpiIncomeChange', data.incomeChange);
                setChange('kpiExpenseChange', data.expenseChange);
                setChange('kpiBalanceChange', data.balanceChange);

            });

        // График 1
        fetch('/Dashboard/GetMonthlyData' + qs)
            .then(r => r.json())
            .then(data => {
                if (!monthlyChart) {
                    monthlyChart = new Chart(document.getElementById('monthlyChart'), {
                        type: 'line',
                        data: {
                            labels: data.labels,
                            datasets: [
                                {
                                    label: 'Доходы',
                                    data: data.incomes,
                                    borderColor: '#198754',
                                    backgroundColor: 'rgba(25,135,84,0.1)',
                                    tension: 0.3,
                                    fill: true
                                },
                                {
                                    label: 'Расходы',
                                    data: data.expenses,
                                    borderColor: '#dc3545',
                                    backgroundColor: 'rgba(220,53,69,0.1)',
                                    tension: 0.3,
                                    fill: true
                                }
                            ]
                        },
                        options: {
                            responsive: true,
                            plugins: {
                                legend: { position: 'top' },
                                tooltip: {
                                    callbacks: {
                                        label: ctx => `${ctx.dataset.label}: ${formatRub(ctx.parsed.y)}`
                                    }
                                }
                            },
                            scales: {
                                y: {
                                    beginAtZero: true,
                                    ticks: { callback: v => formatRub(v) }
                                }
                            }
                        }
                    });
                } else {
                    monthlyChart.data.labels = data.labels;
                    monthlyChart.data.datasets[0].data = data.incomes;
                    monthlyChart.data.datasets[1].data = data.expenses;
                    monthlyChart.update();
                }
            });

        // График 2 (donut)
        fetch('/Dashboard/GetExpensesByCategory' + qs)
            .then(r => r.json())
            .then(data => {
                if (!categoryChart) {
                    categoryChart = new Chart(document.getElementById('categoryChart'), {
                        type: 'doughnut',
                        data: {
                            labels: data.labels,
                            datasets: [{
                                data: data.values,
                                backgroundColor: [
                                    '#0d6efd', '#6610f2', '#d63384', '#fd7e14',
                                    '#198754', '#20c997', '#ffc107', '#6c757d',
                                    '#dc3545', '#0dcaf0'
                                ]
                            }]
                        },
                        options: {
                            responsive: true,
                            plugins: {
                                legend: { position: 'bottom' },
                                tooltip: {
                                    callbacks: {
                                        label: ctx => `${ctx.label}: ${formatRub(ctx.parsed)}`
                                    }
                                }
                            }
                        }
                    });
                } else {
                    categoryChart.data.labels = data.labels;
                    categoryChart.data.datasets[0].data = data.values;
                    categoryChart.update();
                }
            });

        // График 3 (bar, топ-5)
        fetch('/Dashboard/GetTopExpenseCategories' + qs)
            .then(r => r.json())
            .then(data => {
                if (!topChart) {
                    topChart = new Chart(document.getElementById('topChart'), {
                        type: 'bar',
                        data: {
                            labels: data.labels,
                            datasets: [{
                                label: 'Сумма расходов',
                                data: data.values,
                                backgroundColor: '#dc3545'
                            }]
                        },
                        options: {
                            responsive: true,
                            plugins: {
                                legend: { display: false },
                                tooltip: {
                                    callbacks: {
                                        label: ctx => formatRub(ctx.parsed.y)
                                    }
                                }
                            },
                            scales: {
                                y: {
                                    beginAtZero: true,
                                    ticks: { callback: v => formatRub(v) }
                                }
                            }
                        }
                    });
                } else {
                    topChart.data.labels = data.labels;
                    topChart.data.datasets[0].data = data.values;
                    topChart.update();
                }
            });
    }

    // --- Обработчики ---
    monthBtns.forEach(btn => {
        btn.addEventListener('click', () => {
            const m = parseInt(btn.getAttribute('data-month'));
            if (state.month === m) {
                // Повторный клик по активному месяцу — ничего (по ТЗ)
                return;
            }
            state.month = m;
            state.year = parseInt(yearSelect.value);
            loadDashboard();
        });
    });

    if (yearBtn) {
        yearBtn.addEventListener('click', () => {
            const y = parseInt(yearSelect.value);
            if (state.month === null && state.year === y) {
                // Повторный клик по «Год» — сброс к текущему месяцу (по умолчанию)
                const filtersEl = document.getElementById('dashboardFilters');
                state.month = filtersEl ? parseInt(filtersEl.getAttribute('data-current-month')) : null;
                state.year = filtersEl ? parseInt(filtersEl.getAttribute('data-current-year')) : y;
                if (yearSelect && state.year) yearSelect.value = state.year;
            } else {
                state.year = y;
                state.month = null;
            }
            loadDashboard();
        });
    }

    yearSelect.addEventListener('change', () => {
        const y = parseInt(yearSelect.value);
        state.year = y;
        // Если выбран месяц — оставляем месяц, меняем год. Иначе — 12 месяцев выбранного года.
        loadDashboard();
    });

    categorySelect.addEventListener('change', () => {
        const v = categorySelect.value;
        state.categoryId = v ? parseInt(v) : null;
        loadDashboard();
    });

    // Инициализация: по умолчанию — текущий месяц
    const filtersEl = document.getElementById('dashboardFilters');
    const currentMonth = filtersEl ? parseInt(filtersEl.getAttribute('data-current-month')) : null;
    const currentYear = filtersEl ? parseInt(filtersEl.getAttribute('data-current-year')) : null;

    state.year = currentYear;
    state.month = currentMonth;
    state.categoryId = null;

    // Синхронизируем select года с текущим годом (на случай, если он ещё не установлен)
    if (yearSelect && currentYear) {
        yearSelect.value = currentYear;
    }

    function setChange(elId, value) {
        const el = document.getElementById(elId);
        if (!el) return;

        if (value === null || value === undefined) {
            el.textContent = '';
            return;
        }

        const sign = value > 0 ? '+' : '';
        const arrow = value > 0 ? '↑' : (value < 0 ? '↓' : '');
        el.textContent = `${arrow} ${sign}${value}%`;

        el.classList.remove('text-white', 'text-white-50');
        el.classList.add(value === 0 ? 'text-white-50' : 'text-white');
    }

    loadDashboard();
})();