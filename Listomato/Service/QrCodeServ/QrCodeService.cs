using Avalonia.Media;

using Net.Codecrete.QrCodeGenerator;

namespace Listomato.Service.QrCodeServ;

public sealed class QrCodeService : IQrCodeService
{
    public Geometry? Draw(string text)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);

        try
        {
            return Geometry.Parse(QrCode.EncodeText(text, QrCode.Ecc.Low).ToGraphicsPath());
        }
        catch (DataTooLongException)
        {
            return null;
        }
    }
}
