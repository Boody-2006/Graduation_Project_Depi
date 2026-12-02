
namespace MediCare.Services.Interfaces
{
    /// <summary>The result returned by the AI model (or by the mock).</summary>
    public record MriAnalysisOutput(
        string PredictedClass,
        double Confidence,
        string ClassScoresJson,
        string ModelVersion);

    /// <summary>The 4 classes the brain-tumor model can predict.</summary>
    public static class MriClasses
    {
        public const string Glioma = "glioma";
        public const string Meningioma = "meningioma";
        public const string Pituitary = "pituitary";
        public const string NoTumor = "notumor";

        public static readonly string[] All = { Glioma, Meningioma, Pituitary, NoTumor };
    }

    /// <summary>The allowed values of MriAnalysis.ReviewStatus.</summary>
    public static class MriReviewStatus
    {
        public const string Pending = "Pending";
        public const string Verified = "Verified";
        public const string Corrected = "Corrected";
    }

    public interface IMriAnalysisService
    {
        Task<MriAnalysisOutput> AnalyzeAsync(
            string imagePath,
            CancellationToken cancellationToken = default);
    }
}
