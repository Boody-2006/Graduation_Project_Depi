
using System.Text.Json;
using MediCare.Services.Interfaces;

namespace MediCare.Services.Implementations
{
    /// <summary>
    /// TEMPORARY mock: always returns the same demo result (it does NOT read the image).
    /// Replace it with the real model service later; nothing else needs to change.
    /// </summary>
    public class MockMriAnalysisService : IMriAnalysisService
    {
        public Task<MriAnalysisOutput> AnalyzeAsync(
            string imagePath,
            CancellationToken cancellationToken = default)
        {
            var scores = new Dictionary<string, double>
            {
                [MriClasses.Glioma] = 0.87,
                [MriClasses.Meningioma] = 0.07,
                [MriClasses.Pituitary] = 0.04,
                [MriClasses.NoTumor] = 0.02
            };

            var result = new MriAnalysisOutput(
                MriClasses.Glioma,
                0.87,
                JsonSerializer.Serialize(scores),
                "mock-v0");

            return Task.FromResult(result);
        }
    }
}
