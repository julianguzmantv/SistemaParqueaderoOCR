using Parqueadero.Services.OCR.PlateRecognizer;

namespace Parqueadero.Services.OCR;

public interface IPlateRecognizerService
{
    /// <summary>
    /// Sends image to Plate Recognizer API and gets OCR result
    /// </summary>
    Task<PlateRecognizerResponse?> RecognizePlateAsync(string imagePath);

    /// <summary>
    /// Sends image file to Plate Recognizer API
    /// </summary>
    Task<PlateRecognizerResponse?> RecognizePlateFromFileAsync(string imagePath);
}
