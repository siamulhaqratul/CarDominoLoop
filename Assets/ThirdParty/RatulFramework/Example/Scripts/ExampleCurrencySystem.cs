public class ExampleCurrencySystem : RTCurrencySystem
{
    public override void Awake()
    {
        base.Awake();

        currencyData = gameplayData.exampleCurrencyData;
        currencyText.text = CurrencyFormatter.FormattedRNACount(currencyData.TotalCurrency, 2);
    }
}
