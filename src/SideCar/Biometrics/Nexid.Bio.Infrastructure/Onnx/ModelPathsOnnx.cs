using Microsoft.Extensions.Hosting;

namespace Nexid.Bio.Onnx;

public static class ModelPathsOnnx
{
    public static string? Resolve(string? path, IHostEnvironment environment)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        return System.IO.Path.IsPathRooted(path)
            ? path
            : System.IO.Path.GetFullPath(System.IO.Path.Combine(environment.ContentRootPath, path));
    }
}
