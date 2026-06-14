using System.Text.RegularExpressions;
using Parqueadero.Services.OCR.PlateRecognizer;

// This service uses the Tesseract .NET wrapper to extract text from images and
// convert it to a PlateRecognizerResponse-like structure. The native Tesseract
// binary/library must be installed on the host for this to work.
namespace Parqueadero.Services.OCR;

public class TesseractPlateRecognizerService : ITesseractPlateRecognizerService
{
    private readonly ILogger<TesseractPlateRecognizerService> _logger;

    public TesseractPlateRecognizerService(ILogger<TesseractPlateRecognizerService> logger)
    {
        _logger = logger;
    }

    public async Task<PlateRecognizerResponse?> RecognizePlateAsync(string imagePath)
    {
        // For simplicity treat same as file-based recognition
        return await RecognizePlateFromFileAsync(imagePath);
    }

    public async Task<PlateRecognizerResponse?> RecognizePlateFromFileAsync(string imagePath)
    {
        try
        {
            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", imagePath);
            if (!File.Exists(fullPath))
            {
                _logger.LogWarning("Tesseract: image file not found: {Path}", fullPath);
                return null;
            }

            // Run OCR in a background task to avoid blocking caller threadpool
            return await Task.Run(() =>
            {
                try
                {
                    using var engine = new Tesseract.TesseractEngine(@"./tessdata", "eng", Tesseract.EngineMode.Default);
                    using var img = Tesseract.Pix.LoadFromFile(fullPath);
                    using var page = engine.Process(img);

                    var text = page.GetText() ?? string.Empty;
                    var meanConfidence = page.GetMeanConfidence(); // 0..1

                    // Normalize and search for candidate plate-like tokens
                    var candidates = new List<Candidate>();
                    var tokenPattern = new Regex("[A-Z0-9\\-]{4,8}", RegexOptions.IgnoreCase);
                    foreach (Match m in tokenPattern.Matches(text.ToUpperInvariant()))
                    {
                        candidates.Add(new Candidate { Plate = m.Value, Confidence = meanConfidence });
                    }

                    var response = new PlateRecognizerResponse
                    {
                        Version = 1,
                        ProcessingTimeMs = 0,
                        Credit = 0
                    };

                    if (candidates.Count > 0)
                    {
                        var best = candidates.OrderByDescending(c => c.Confidence).First();
                        response.Results.Add(new PlateResult
                        {
                            Plate = best.Plate,
                            Confidence = best.Confidence,
                            Candidates = candidates,
                            Box = new Box()
                        });
                    }

                    _logger.LogInformation("Tesseract OCR completed. Candidates: {Count}", candidates.Count);
                    return response;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Tesseract OCR failed");
                    return null;
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Tesseract recognition error for {ImagePath}", imagePath);
            return null;
        }
    }
}
