using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;
using SmartCodeReviewer.Shared;

namespace SmartCodeReviewer.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReviewController : ControllerBase
{
    private readonly HttpClient _httpClient;
    // Replace this string with a valid Google AI Studio API Key starting with 'AIzaSy'
    private const string ApiKey = "AQ.Ab8RN6IOrj2dps-4RGX8akSsSCX7xUXJnZBrsVzNbK7xrm6oIw";
    private const string GeminiUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash:generateContent?key=" + ApiKey;

    public ReviewController(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    [HttpPost]
    public async Task<IActionResult> PostReview([FromBody] ReviewRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CodeSnippet))
            return BadRequest("Code payload cannot be empty.");

        string diagnosticPrompt = $@"
        You are an elite, automated code quality engineer and security scanner.
        Analyze the following code snippet ({request.Language}).
        You must strictly return a valid JSON payload matching this exact schema structural shape:
        {{
            ""overallAssessment"": ""A high level performance and structural metric summation paragraph goes here."",
            ""lineComments"": [
                {{ ""lineNumber"": 2, ""impactType"": ""Warning"", ""message"": ""Detailed structural observation statement."" }}
            ],
            ""performanceOptimizations"": [""Direct, actionable refactoring task for resource optimizations""],
            ""securityVulnerabilities"": [""OWASP / architectural systemic threat disclosure vectors identified""]
        }}

        Rules:
        - Return RAW JSON text only. Do NOT wrap the text inside markdown code blocks like ```json ... ```.
        - If line comments are provided, ensure the lineNumber aligns precisely with lines starting indexed at 1.
        - impactType options: 'Info', 'Warning', 'Critical'.

        Target Source Code to Analyze:
        {request.CodeSnippet}
        ";

        var payload = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = diagnosticPrompt } } }
            },
            generationConfig = new { responseMimeType = "application/json" }
        };

        var jsonString = JsonSerializer.Serialize(payload);
        var content = new StringContent(jsonString, Encoding.UTF8, "application/json");

        try
        {
            var response = await _httpClient.PostAsync(GeminiUrl, content);
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                return StatusCode((int)response.StatusCode, $"Gemini Remote Gateway Error (HTTP {(int)response.StatusCode}): {errorBody}");
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseBody);
            
            var responseText = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            if (string.IsNullOrEmpty(responseText))
                return StatusCode(500, "Gemini core engine generated an empty response payload.");

            // Deep-cleaning filter for structural safety against leaked markdown tags
            responseText = responseText.Trim();
            if (responseText.StartsWith("```json")) responseText = responseText.Substring(7);
            if (responseText.StartsWith("```")) responseText = responseText.Substring(3);
            if (responseText.EndsWith("```")) responseText = responseText.Substring(0, responseText.Length - 3);
            responseText = responseText.Trim();

            // Enable case-insensitive mapping engine properties to handle AI vocabulary anomalies
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var reviewedModel = JsonSerializer.Deserialize<ReviewResult>(responseText, options);
            return Ok(reviewedModel);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal Review System Execution Core Error: {ex.Message}");
        }
    }
}
