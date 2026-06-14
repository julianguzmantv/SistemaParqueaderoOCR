using Parqueadero.Services.OCR.PlateRecognizer;

namespace Parqueadero.Services.OCR;

public interface ITesseractPlateRecognizerService
{
    Task<PlateRecognizerResponse?> RecognizePlateAsync(string imagePath);
    Task<PlateRecognizerResponse?> RecognizePlateFromFileAsync(string imagePath);
}
