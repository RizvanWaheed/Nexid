namespace Nexid.Common.Cqrs;

/// <summary>The rest of the pipeline (next behaviour, or the handler).</summary>
public delegate Task<TResult> RequestHandlerDelegate<TResult>();
