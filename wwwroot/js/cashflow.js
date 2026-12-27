(function () {
    // Состояние фильтров
    let state = {
        year: null,
        month: null,
        fromYear: null,
        toYear: null,
        yearsCount: null
    };

    const currentYearBtn = document.getElementById('currentYearBtn');
    const yearSelect = document.getElementById('yearSelect');
    const monthSelect = document.getElementById('monthSelect');
    const rangeBtns = document.querySelectorAll('.range-btn');
    const fromYearSelect = document.getElementById('fromYearSelect');
    const toYearSelect = document.getElementById('toYearSelect');
    const rangeApplyBtn = document.getElementById('rangeApplyBtn');

    const filtersEl = document.getElementById('cashflowFilters');
    const currentYear = filtersEl ? parseInt(filtersEl.getAttribute('data-current-year')) : new Date().getFullYear();

    let cashFlowChart = null;

    function formatRub(value) {
        return new Intl.NumberFormat('ru-RU', {
            style: 'currency', currency: 'RUB', maximumFractionDigits: 0
        }).format(value);
    }

    function updateActiveButtons() {

        if (currentYearBtn) {
            currentYearBtn.classList.remove('btn-primary', 'btn-outline-secondary');
            currentYearBtn.classList.add(
                state.month === null && state.year === currentYear && !state.fromYear && !state.yearsCount
                    ? 'btn-primary' : 'btn-outline-secondary');
        }

        rangeBtns.forEach(btn => {
            const n = parseInt(btn.getAttribute('data-years'));
            btn.classList.remove('btn-primary', 'btn-outline-secondary');
            btn.classList.add(state.yearsCount === n ? 'btn-primary' : 'btn-outline-secondary');
        });
    }

    // Градиент для заливки (создаётся при первом рендере)
    function makeGradient(ctx, colorTop, colorBottom) {
        const g = ctx.createLinearGradient(0, 0, 0, ctx.canvas.height || 300);
        g.addColorStop(0, colorTop);
        g.addColorStop(1, colorBottom);
        return g;
    }

    function loadCashFlow() {
        updateActiveButtons();

        const params = new URLSearchParams();
        if (state.fromYear && state.toYear) {
            params.append('fromYear', state.fromYear);
            params.append('toYear', state.toYear);
        } else if (state.yearsCount) {
            params.append('yearsCount', state.yearsCount);
        } else if (state.year) {
            params.append('year', state.year);
            if (state.month) params.append('month', state.month);
        }

        const qs = params.toString() ? `?${params.toString()}` : '';

        fetch('/CashFlow/GetCashFlow' + qs)
            .then(r => r.json())
            .then(data => {
                // Сводка
                document.getElementById('cfBalance').textContent = formatRub(data.balance);
                document.getElementById('cfIncome').textContent = formatRub(data.totalIncome);
                document.getElementById('cfExpense').textContent = formatRub(data.totalExpense);

                const balEl = document.getElementById('cfBalance');
                balEl.classList.remove('text-success', 'text-danger', 'text-body');
                if (data.balance > 0) balEl.classList.add('text-success');
                else if (data.balance < 0) balEl.classList.add('text-danger');
                else balEl.classList.add('text-body');

                const canvas = document.getElementById('cashFlowChart');
                const ctx = canvas.getContext('2d');

                if (!cashFlowChart) {
                    const incomeGrad = makeGradient(ctx, 'rgba(25,135,84,0.35)', 'rgba(25,135,84,0.02)');
                    const expenseGrad = makeGradient(ctx, 'rgba(220,53,69,0.35)', 'rgba(220,53,69,0.02)');

                    cashFlowChart = new Chart(ctx, {
                        type: 'line',
                        data: {
                            labels: data.labels,
                            datasets: [
                                {
                                    label: 'Доходы',
                                    data: data.incomes,
                                    borderColor: '#198754',
                                    backgroundColor: incomeGrad,
                                    borderWidth: 2.5,
                                    tension: 0.4,
                                    fill: true,
                                    pointRadius: 2.5,
                                    pointHoverRadius: 5,
                                    pointBackgroundColor: '#198754',
                                    pointBorderColor: '#fff',
                                    pointBorderWidth: 1
                                },
                                {
                                    label: 'Расходы',
                                    data: data.expenses,
                                    borderColor: '#dc3545',
                                    backgroundColor: expenseGrad,
                                    borderWidth: 2.5,
                                    tension: 0.4,
                                    fill: true,
                                    pointRadius: 2.5,
                                    pointHoverRadius: 5,
                                    pointBackgroundColor: '#dc3545',
                                    pointBorderColor: '#fff',
                                    pointBorderWidth: 1
                                }
                            ]
                        },
                        options: {
                            responsive: true,
                            interaction: { mode: 'index', intersect: false },
                            plugins: {
                                legend: {
                                    position: 'top',
                                    labels: { usePointStyle: true, boxWidth: 8, padding: 16 }
                                },
                                tooltip: {
                                    backgroundColor: 'rgba(33,37,41,0.95)',
                                    padding: 12,
                                    cornerRadius: 8,
                                    callbacks: {
                                        label: ctx => `${ctx.dataset.label}: ${formatRub(ctx.parsed.y)}`,
                                        afterBody: ctx => {
                                            const idx = ctx[0].dataIndex;
                                            const inc = data.incomes[idx] || 0;
                                            const exp = data.expenses[idx] || 0;
                                            return 'Баланс: ' + formatRub(inc - exp);
                                        }
                                    }
                                }
                            },
                            scales: {
                                x: {
                                    grid: { display: false },
                                    ticks: { color: '#6c757d', maxRotation: 0, autoSkipPadding: 12 }
                                },
                                y: {
                                    beginAtZero: true,
                                    grid: { color: 'rgba(0,0,0,0.06)' },
                                    ticks: { callback: v => formatRub(v), color: '#6c757d' }
                                }
                            }
                        }
                    });
                } else {
                    // Обновляем градиенты (на случай изменения размера canvas)
                    cashFlowChart.data.labels = data.labels;
                    cashFlowChart.data.datasets[0].data = data.incomes;
                    cashFlowChart.data.datasets[1].data = data.expenses;
                    cashFlowChart.data.datasets[0].backgroundColor =
                        makeGradient(ctx, 'rgba(25,135,84,0.35)', 'rgba(25,135,84,0.02)');
                    cashFlowChart.data.datasets[1].backgroundColor =
                        makeGradient(ctx, 'rgba(220,53,69,0.35)', 'rgba(220,53,69,0.02)');
                    cashFlowChart.update();
                }
            });
    }

    // --- Обработчики ---

    if (currentYearBtn) {
        currentYearBtn.addEventListener('click', () => {
            state.fromYear = null;
            state.toYear = null;
            state.yearsCount = null;
            state.month = null;
            state.year = currentYear;
            yearSelect.value = currentYear;
            monthSelect.value = '';
            loadCashFlow();
        });
    }

    yearSelect.addEventListener('change', () => {
        state.fromYear = null;
        state.toYear = null;
        state.yearsCount = null;
        state.year = parseInt(yearSelect.value);
        // месяц оставляем, если выбран (тогда по дням этого месяца выбранного года)
        loadCashFlow();
    });

    monthSelect.addEventListener('change', () => {
        const v = monthSelect.value;
        state.fromYear = null;
        state.toYear = null;
        state.yearsCount = null;
        state.month = v ? parseInt(v) : null;
        state.year = parseInt(yearSelect.value);
        loadCashFlow();
    });

    rangeBtns.forEach(btn => {
        btn.addEventListener('click', () => {
            const n = parseInt(btn.getAttribute('data-years'));
            state.fromYear = null;
            state.toYear = null;
            state.year = null;
            state.month = null;
            state.yearsCount = n;
            monthSelect.value = '';
            loadCashFlow();
        });
    });

    if (rangeApplyBtn) {
        rangeApplyBtn.addEventListener('click', () => {
            const fy = parseInt(fromYearSelect.value);
            const ty = parseInt(toYearSelect.value);
            if (isNaN(fy) || isNaN(ty)) return;

            state.yearsCount = null;
            state.year = null;
            state.month = null;
            state.fromYear = Math.min(fy, ty);
            state.toYear = Math.max(fy, ty);
            monthSelect.value = '';
            loadCashFlow();
        });
    }

    // Инициализация: по умолчанию — текущий год по месяцам
    state.year = currentYear;
    state.month = null;
    state.fromYear = null;
    state.toYear = null;
    state.yearsCount = null;

    if (yearSelect) yearSelect.value = currentYear;
    if (monthSelect) monthSelect.value = '';

    loadCashFlow();
})();