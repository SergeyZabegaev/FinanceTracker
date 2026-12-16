// Три графика на дашборде: динамика по месяцам, структура расходов, топ-5 категорий.
// URL для fetch берутся из data-* атрибутов на <canvas>.
(function () {
    function formatRub(value) {
        return new Intl.NumberFormat('ru-RU', {
            style: 'currency', currency: 'RUB', maximumFractionDigits: 0
        }).format(value);
    }

    // --- График 1: динамика по месяцам ---
    const monthlyCanvas = document.getElementById('monthlyChart');
    if (monthlyCanvas) {
        const url = monthlyCanvas.getAttribute('data-url');
        fetch(url)
            .then(r => r.json())
            .then(data => {
                new Chart(monthlyCanvas, {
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
            });
    }

    // --- График 2: структура расходов (donut) ---
    const categoryCanvas = document.getElementById('categoryChart');
    if (categoryCanvas) {
        const url = categoryCanvas.getAttribute('data-url');
        fetch(url)
            .then(r => r.json())
            .then(data => {
                new Chart(categoryCanvas, {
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
            });
    }

    // --- График 3: топ-5 категорий (bar) ---
    const topCanvas = document.getElementById('topChart');
    if (topCanvas) {
        const url = topCanvas.getAttribute('data-url');
        fetch(url)
            .then(r => r.json())
            .then(data => {
                new Chart(topCanvas, {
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
            });
    }
})();