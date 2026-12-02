
public partial class GameplayData
{
    public RTCurrencyData exampleCurrencyData;

    partial void PartialConstructor()
    {
        exampleCurrencyData = new();
    }
}
