using Avalonia.Media;

namespace Listomato.Service.QrCodeServ;

public interface IQrCodeService
{
    /// <summary>Draws the dark parts of a QR code, one unit per module; null when the text is too long for one.</summary>
    Geometry? Draw(string text);
}
