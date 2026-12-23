using EventSystem.Api.Services.Interfaces;
using QRCoder;

namespace EventSystem.Api.Services;

public class QrCodeService : IQrCodeService
{
    public string GeneratePngBase64(string content)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(data);
        var bytes = qrCode.GetGraphic(10);
        return Convert.ToBase64String(bytes);
    }
}
