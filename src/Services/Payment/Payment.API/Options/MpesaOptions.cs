namespace Payment.API.Options;

public sealed class MpesaOptions
{
    public const string SectionName = "Mpesa";

    public bool Enabled { get; set; }
    public string Environment { get; set; } = "sandbox";
    public string BaseUrl { get; set; } = "https://sandbox.safaricom.co.ke";
    public string ConsumerKey { get; set; } = string.Empty;
    public string ConsumerSecret { get; set; } = string.Empty;
    public string BusinessShortCode { get; set; } = string.Empty;
    public string Passkey { get; set; } = string.Empty;
    public string TransactionType { get; set; } = "CustomerPayBillOnline";
    public string CallbackUrl { get; set; } = string.Empty;
    public string CallbackSecret { get; set; } = string.Empty;
    public string AccountReferencePrefix { get; set; } = "ESHOP";

    public bool IsConfigured =>
        Enabled
        && !string.IsNullOrWhiteSpace(ConsumerKey)
        && !string.IsNullOrWhiteSpace(ConsumerSecret)
        && !string.IsNullOrWhiteSpace(BusinessShortCode)
        && !string.IsNullOrWhiteSpace(Passkey)
        && !string.IsNullOrWhiteSpace(CallbackUrl);
}
