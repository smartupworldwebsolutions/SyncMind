using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace OmniAIHub
{
    public sealed class SyncBrainService : IDisposable
    {
        private readonly InferenceSession? _session;
        private readonly Dictionary<string, int> _vocab;
        private readonly string _modelPath;

        public bool IsLoaded => _session != null;
        public string StatusSummary { get; }

        public SyncBrainService(string baseDir)
        {
            _modelPath = Path.Combine(baseDir, "Models", "sync-brain-int8.onnx");
            string vocabPath = Path.Combine(baseDir, "Models", "vocab.txt");
            _vocab = LoadVocab(vocabPath);

            if (!File.Exists(_modelPath))
            {
                StatusSummary = "Sync Brain: model file missing";
                return;
            }

            try
            {
                var opts = new SessionOptions
                {
                    IntraOpNumThreads = 2,
                    InterOpNumThreads = 1
                };
                _session = new InferenceSession(_modelPath, opts);
                long mb = new FileInfo(_modelPath).Length / (1024 * 1024);
                StatusSummary = $"Sync Brain ONNX loaded ({mb} MB, CPU threads=2)";
            }
            catch (Exception ex)
            {
                StatusSummary = $"Sync Brain fallback ({ex.Message.Split('\n')[0]})";
            }
        }

        private static Dictionary<string, int> LoadVocab(string vocabPath)
        {
            var dict = new Dictionary<string, int>(StringComparer.Ordinal);
            if (!File.Exists(vocabPath))
                return dict;

            int idx = 0;
            foreach (var line in File.ReadLines(vocabPath))
            {
                string token = line.Trim();
                if (token.Length > 0 && !dict.ContainsKey(token))
                    dict[token] = idx++;
            }
            return dict;
        }

        public float[] Embed(string text)
        {
            const int dim = 384;
            if (_session == null || string.IsNullOrWhiteSpace(text))
                return new float[dim];

            try
            {
                int clsId = _vocab.TryGetValue("[CLS]", out var c) ? c : 101;
                int sepId = _vocab.TryGetValue("[SEP]", out var s) ? s : 102;
                int unkId = _vocab.TryGetValue("[UNK]", out var u) ? u : 100;

                var words = text.ToLowerInvariant()
                    .Split(new[] { ' ', '\t', '\r', '\n', '.', ',', '!', '?', ':', ';', '(', ')' },
                           StringSplitOptions.RemoveEmptyEntries)
                    .Take(62)
                    .ToArray();

                var tokens = new List<long>(words.Length + 2) { clsId };
                foreach (var w in words)
                {
                    tokens.Add(_vocab.TryGetValue(w, out int id) ? id : unkId);
                }
                tokens.Add(sepId);

                int seqLen = tokens.Count;
                var inputIds = new DenseTensor<long>(new[] { 1, seqLen });
                var attentionMask = new DenseTensor<long>(new[] { 1, seqLen });
                var tokenTypeIds = new DenseTensor<long>(new[] { 1, seqLen });

                for (int i = 0; i < seqLen; i++)
                {
                    inputIds[0, i] = tokens[i];
                    attentionMask[0, i] = 1;
                    tokenTypeIds[0, i] = 0;
                }

                var inputs = new List<NamedOnnxValue>();
                foreach (var inputMeta in _session.InputMetadata)
                {
                    if (inputMeta.Key.Contains("input_ids", StringComparison.OrdinalIgnoreCase))
                        inputs.Add(NamedOnnxValue.CreateFromTensor(inputMeta.Key, inputIds));
                    else if (inputMeta.Key.Contains("attention_mask", StringComparison.OrdinalIgnoreCase))
                        inputs.Add(NamedOnnxValue.CreateFromTensor(inputMeta.Key, attentionMask));
                    else if (inputMeta.Key.Contains("token_type", StringComparison.OrdinalIgnoreCase))
                        inputs.Add(NamedOnnxValue.CreateFromTensor(inputMeta.Key, tokenTypeIds));
                }

                using var results = _session.Run(inputs);
                var outputTensor = results.First().AsTensor<float>();

                var pooled = new float[dim];
                int tokenCount = outputTensor.Dimensions.Length == 3 ? outputTensor.Dimensions[1] : 1;
                int vecDim = outputTensor.Dimensions.Length == 3 ? outputTensor.Dimensions[2] : outputTensor.Dimensions[^1];
                int copyDim = Math.Min(dim, vecDim);

                if (outputTensor.Dimensions.Length == 3)
                {
                    for (int t = 0; t < tokenCount; t++)
                    {
                        for (int d = 0; d < copyDim; d++)
                            pooled[d] += outputTensor[0, t, d];
                    }
                    for (int d = 0; d < copyDim; d++)
                        pooled[d] /= Math.Max(1, tokenCount);
                }
                else
                {
                    for (int d = 0; d < copyDim; d++)
                        pooled[d] = outputTensor[0, d];
                }

                double norm = Math.Sqrt(pooled.Sum(x => (double)x * x));
                if (norm > 1e-9)
                {
                    for (int d = 0; d < copyDim; d++)
                        pooled[d] = (float)(pooled[d] / norm);
                }

                return pooled;
            }
            catch
            {
                return new float[dim];
            }
        }

        public static float CosineSimilarity(float[] a, float[] b)
        {
            int len = Math.Min(a.Length, b.Length);
            double dot = 0;
            for (int i = 0; i < len; i++)
                dot += (double)a[i] * b[i];
            return (float)dot;
        }

        public void Dispose()
        {
            _session?.Dispose();
        }
    }
}
