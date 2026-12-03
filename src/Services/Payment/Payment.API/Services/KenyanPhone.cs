using BuildingBlocks.Exceptions;

namespace Payment.API.Services;

public static class KenyanPhone
{
    /// <summary>
    /// Normalises a Kenyan mobile number to the 2547XXXXXXXX / 2541XXXXXXXX
    /// format expected by M-Pesa.
    /// </summary>
    public static string Normalize(string phoneNumber)
    {
        var digits = new string(phoneNumber.Where(char.IsDigit).ToArray());

        if (digits.StartsWith('0') && digits.Length == 10)
            digits = "254" + digits[1..];
        else if (digits.StartsWith('7') && digits.Length == 9)
            digits = "254" + digits;
        else if (digits.StartsWith('1') && digits.Length == 9)
            digits = "254" + digits;

        if (digits.Length != 12
            || !digits.StartsWith("254", StringComparison.Ordinal)
            || (digits[3] != '7' && digits[3] != '1'))
        {
            throw new BadRequestException(
                "Enter a valid Kenyan mobile number, for example 0712 345 678.");
        }

        return digits;
    }
}
