public partial class RTCurrencyData
{
    protected int totalCurrency;

    public int TotalCurrency => totalCurrency;

    public void DeductCurrency(int amount)
    {
        totalCurrency -= amount;
    }

    public void AddCurrency(int amount)
    {
        totalCurrency += amount;
    }
}
