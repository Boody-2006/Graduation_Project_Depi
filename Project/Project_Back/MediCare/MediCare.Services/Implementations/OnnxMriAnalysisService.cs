
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SkiaSharp;
using System.Text.Json;

namespace MediCare.Services.Implementations
{
    public class OnnxMriAnalysisService : IMriAnalysisService, IDisposable
    {
        private const int ImageSize = 224;

        // Keep the exact class order used during model training.
        private static readonly string[] Labels =
        {
            "glioma",
            "meningioma",
            "notumor",
            "pituitary"
        };

        private readonly InferenceSession _session;

        public OnnxMriAnalysisService(IWebHostEnvironment environment)
        {
            var modelPath = Path.Combine(
                environment.ContentRootPath,
                "Models",
                "mri_model.onnx");

            if (!File.Exists(modelPath))
            {
                throw new FileNotFoundException(
                    "MRI ONNX model was not found.",
                    modelPath);
            }

            _session = new InferenceSession(modelPath);
        }

        public Task<MriAnalysisOutput> AnalyzeAsync(
            string imagePath,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var original = SKBitmap.Decode(imagePath)
                ?? throw new InvalidOperationException(
                    "The MRI image could not be decoded.");

            using var image = original.Resize(
                new SKImageInfo(
                    ImageSize,
                    ImageSize,
                    SKColorType.Rgba8888,
                    SKAlphaType.Opaque),
                new SKSamplingOptions(
                    SKFilterMode.Linear,
                    SKMipmapMode.Linear))
                ?? throw new InvalidOperationException(
                    "The MRI image could not be resized.");

            var tensor = new DenseTensor<float>(
                new[] { 1, ImageSize, ImageSize, 3 });

            for (int y = 0; y < ImageSize; y++)
            {
                for (int x = 0; x < ImageSize; x++)
                {
                    var pixel = image.GetPixel(x, y);

                    // The model includes Rescaling(1/127.5, offset=-1).
                    // Send raw RGB pixel values from 0 to 255.
                    tensor[0, y, x, 0] = pixel.Red;
                    tensor[0, y, x, 1] = pixel.Green;
                    tensor[0, y, x, 2] = pixel.Blue;
                }
            }

            var inputName = _session.InputMetadata.Keys.First();

            using var results = _session.Run(new[]
            {
                NamedOnnxValue.CreateFromTensor(inputName, tensor)
            });

            var output = results.First().AsTensor<float>();
            var scores = output.ToArray();

            if (scores.Length != Labels.Length)
            {
                throw new InvalidOperationException(
                    "The MRI model returned an unexpected number of classes.");
            }

            var predictedIndex = Array.IndexOf(
                scores, scores.Max());

            var classScores = Labels
                .Select((label, index) => new
                {
                    Label = label,
                    Score = (double)scores[index]
                })
                .ToDictionary(x => x.Label, x => x.Score);

            return Task.FromResult(new MriAnalysisOutput(
                Labels[predictedIndex],
                scores[predictedIndex],
                JsonSerializer.Serialize(classScores),
                "mobilenetv2-onnx-v1"));
        }

        public void Dispose()
        {
            _session.Dispose();
        }
    }
}
