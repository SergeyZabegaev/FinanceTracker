// График динамики накоплений на странице Savings/Index.
(function () {
    const canvas = document.getElementById('savingsChart');
    if (!canvas) return;

    function formatRub(value) {
        return new Intl.NumberFormat('ru-RU', {
            style: 'currency', currency: 'RUB', maximumFractionDigits: 0
        }).format(value);
    }

    const url = canvas.getAttribute('data-url');
    fetch(url)
        .then(r => r.json())
        .then(data => {
            new Chart(canvas, {
                type: 'line',
                data: {
                    labels: data.labels,
                    datasets: [{
                        label: 'Сбережения',
                        data: data.values,
                        borderColor: '#0d6efd',
                        backgroundColor: 'rgba(13,110,253,0.1)',
                        tension: 0.3,
                        fill: true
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
})();