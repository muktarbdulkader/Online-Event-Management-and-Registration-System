namespace EventSystem.Api.Services.Interfaces;

public interface IQrCodeService
{
    string GeneratePngBase64(string content);
}
