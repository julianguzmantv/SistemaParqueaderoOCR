namespace Parqueadero.Services.OCR.PlateRecognizer;

/// <summary>
/// Response from Plate Recognizer API
/// </summary>
public class PlateRecognizerResponse
{
    public int Version { get; set; }
    public List<PlateResult> Results { get; set; } = new();
    public double ProcessingTimeMs { get; set; }
    public int Credit { get; set; }
}

public class PlateResult
{
    public double? Confidence { get; set; }
    public string Plate { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public double? ProcessingTimeMs { get; set; }
    public List<Candidate> Candidates { get; set; } = new();
    public Box Box { get; set; } = new();
}

public class Candidate
{
    public string Plate { get; set; } = string.Empty;
    public double? Confidence { get; set; }
    public double? Score { get; set; }
}

public class Box
{
    public int XMin { get; set; }
    public int YMin { get; set; }
    public int XMax { get; set; }
    public int YMax { get; set; }
}
