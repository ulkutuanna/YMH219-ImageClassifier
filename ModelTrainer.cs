using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Vision;

namespace YMH219_ImageClassifier;

public class ImageData
{
    public string ImagePath { get; set; } = "";
    public string Label { get; set; } = "";
}

public class ModelInput
{
    public byte[] Image { get; set; } = Array.Empty<byte>();
    public uint LabelAsKey { get; set; }
    public string ImagePath { get; set; } = "";
    public string Label { get; set; } = "";
}

public class ModelOutput
{
    public string ImagePath { get; set; } = "";
    public string Label { get; set; } = "";
    public string PredictedLabel { get; set; } = "";
    public float[] Score { get; set; } = Array.Empty<float>();
}

public class ModelTrainer
{
    private static readonly string[] Uzantilar = { ".jpg", ".jpeg", ".png", ".bmp" };

    public string Train(string veriSetiKlasoru, string modelKayitYolu)
    {
        if (!Directory.Exists(veriSetiKlasoru))
            throw new DirectoryNotFoundException("Veri seti klasörü bulunamadı.");

        var resimler = LoadImages(veriSetiKlasoru).ToList();
        if (resimler.Select(r => r.Label).Distinct().Count() < 2)
            throw new InvalidOperationException(
                "En az iki kategori klasörü (içinde görüntü olan) gerekli.");

        var mlContext = new MLContext(seed: 1);

        IDataView veri = mlContext.Data.LoadFromEnumerable(resimler);
        veri = mlContext.Data.ShuffleRows(veri);

        var onIsleme = mlContext.Transforms.Conversion
            .MapValueToKey("LabelAsKey", "Label")
            .Append(mlContext.Transforms.LoadRawImageBytes(
                outputColumnName: "Image", imageFolder: null, inputColumnName: "ImagePath"));

        IDataView islenmis = onIsleme.Fit(veri).Transform(veri);

        var bolunmus = mlContext.Data.TrainTestSplit(islenmis, testFraction: 0.3, seed: 1);

        var secenekler = new ImageClassificationTrainer.Options
        {
            FeatureColumnName = "Image",
            LabelColumnName = "LabelAsKey",
            ValidationSet = bolunmus.TestSet,
            Arch = ImageClassificationTrainer.Architecture.MobilenetV2,
            Epoch = 50,
            BatchSize = 10,
            LearningRate = 0.01f,
            TestOnTrainSet = false,
            ReuseTrainSetBottleneckCachedValues = true,
            ReuseValidationSetBottleneckCachedValues = true
        };

        var pipeline = mlContext.MulticlassClassification.Trainers.ImageClassification(secenekler)
            .Append(mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

        ITransformer model = pipeline.Fit(bolunmus.TrainSet);

        // Doğrulama setinde doğruluk hesapla
        var tahminler = model.Transform(bolunmus.TestSet);
        var liste = mlContext.Data.CreateEnumerable<ModelOutput>(tahminler, reuseRowObject: false).ToList();
        int dogru = liste.Count(x => x.Label == x.PredictedLabel);
        double oran = liste.Count == 0 ? 0 : (double)dogru / liste.Count;

        mlContext.Model.Save(model, bolunmus.TrainSet.Schema, modelKayitYolu);

        return $"Eğitim tamamlandı. Test doğruluğu: %{oran * 100:F1} ({dogru}/{liste.Count})";
    }

    private static IEnumerable<ImageData> LoadImages(string klasor)
    {
        foreach (var dizin in Directory.GetDirectories(klasor))
        {
            string etiket = Path.GetFileName(dizin);
            foreach (var dosya in Directory.GetFiles(dizin))
            {
                if (Uzantilar.Contains(Path.GetExtension(dosya).ToLowerInvariant()))
                    yield return new ImageData { ImagePath = dosya, Label = etiket };
            }
        }
    }
}