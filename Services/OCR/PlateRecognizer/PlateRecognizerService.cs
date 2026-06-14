using System.Net.Http.Headers;
using System.Text.Json;
using Parqueadero.Services.OCR.PlateRecognizer;

namespace Parqueadero.Services.OCR;

/// <summary>
/// Service to integrate with Plate Recognizer API
/// Documentation: https://platerecognizer.com/
/// </summary>
public class PlateRecognizerService : IPlateRecognizerService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<PlateRecognizerService> _logger;
    private readonly string _apiKey;
    private readonly string _apiUrl = "https://api.platerecognizer.com/v1/";

    public PlateRecognizerService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<PlateRecognizerService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _apiKey = configuration["APITokens:platerecognizer"] ?? throw new InvalidOperationException("Plate Recognizer API key not configured");
    }

    public async Task<PlateRecognizerResponse?> RecognizePlateAsync(string imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            _logger.LogWarning("Image path is empty");
            return null;
        }

        try
        {
            // Check if path is URL or local file
            if (imagePath.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                return await RecognizePlateFromUrlAsync(imagePath);
            }
            else
            {
                return await RecognizePlateFromFileAsync(imagePath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error recognizing plate: {ex.Message}");
            return null;
        }
    }

    public async Task<PlateRecognizerResponse?> RecognizePlateFromFileAsync(string imagePath)
    {
        try
        {
            // Resolve full path
            var fullPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", imagePath);
            
            if (!File.Exists(fullPath))
            {
                _logger.LogWarning($"Image file not found: {fullPath}");
                return null;
            }

            using var fileStream = File.OpenRead(fullPath);
            using var content = new MultipartFormDataContent();
            
            var streamContent = new StreamContent(fileStream);
            streamContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/*");
            content.Add(streamContent, "upload", Path.GetFileName(fullPath));

            return await CallPlateRecognizerApiAsync(content);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error recognizing plate from file: {ex.Message}");
            return null;
        }
    }

    private async Task<PlateRecognizerResponse?> RecognizePlateFromUrlAsync(string imageUrl)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(imageUrl), "upload_url");

            return await CallPlateRecognizerApiAsync(content);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error recognizing plate from URL: {ex.Message}");
            return null;
        }
    }

    private async Task<PlateRecognizerResponse?> CallPlateRecognizerApiAsync(MultipartFormDataContent content)
    {
        try
        {
            // Set API key header
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Token", _apiKey);

            var response = await _httpClient.PostAsync($"{_apiUrl}plate-reader/", content);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError($"Plate Recognizer API error: {response.StatusCode} - {await response.Content.ReadAsStringAsync()}");
                return null;
            }

            var jsonContent = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<PlateRecognizerResponse>(jsonContent, new JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true 
            });

            _logger.LogInformation($"Plate recognition successful. Detected {result?.Results?.Count ?? 0} plates");
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error calling Plate Recognizer API: {ex.Message}");
            return null;
        }
    }
}
