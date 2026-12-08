using Microsoft.ML.OnnxRuntime;

namespace Nexid.Bio.Onnx;

/// <summary>Thread-safe wrapper over an ONNX Runtime session (InferenceSession.Run is thread-safe).</summary>
public sealed class OnnxModelOnnx : IDisposable
{
    private readonly SessionOptions _sessionOptions;
    private readonly InferenceSession _session;
    private int _disposed;

    public OnnxModelOnnx(string path, int intraOpThreads)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"ONNX model not found: {path}", path);
        }

        _sessionOptions = new SessionOptions
        {
            GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
            ExecutionMode = ExecutionMode.ORT_SEQUENTIAL
        };

        if (intraOpThreads > 0)
        {
            _sessionOptions.IntraOpNumThreads = intraOpThreads;
        }

        try
        {
            _session = new InferenceSession(path, _sessionOptions);
        }
        catch
        {
            _sessionOptions.Dispose();
            throw;
        }

        Path = path;
        InputName = _session.InputNames[0];
        InputDimensions = _session.InputMetadata[InputName].Dimensions;
        OutputNames = _session.OutputNames;
    }

    public string Path { get; }

    public string InputName { get; }

    public int[] InputDimensions { get; }

    public IReadOnlyList<string> OutputNames { get; }

    /// <summary>Runs inference on a float32 tensor and returns every output, flattened, in model order.</summary>
    public IReadOnlyList<float[]> Run(float[] input, long[] shape)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);

        using var inputValue = OrtValue.CreateTensorValueFromMemory(input, shape);
        using var runOptions = new RunOptions();
        var inputs = new Dictionary<string, OrtValue>(1) { [InputName] = inputValue };

        using var outputs = _session.Run(runOptions, inputs, OutputNames);
        var result = new float[outputs.Count][];
        for (var i = 0; i < outputs.Count; i++)
        {
            result[i] = outputs[i].GetTensorDataAsSpan<float>().ToArray();
        }

        return result;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _session.Dispose();
        _sessionOptions.Dispose();
    }
}
