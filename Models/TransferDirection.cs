namespace FinanceTracker.Models;

public enum TransferDirection
{
    None = 0,           // не перевод
    ToSavings = 1,      // с основного на сберегательный
    FromSavings = 2     // со сберегательного на основной
}
