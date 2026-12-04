namespace Nexid.Common.Cqrs;

/// <summary>Marker shared by commands and queries; lets pipeline behaviours target both.</summary>
/// <typeparam name="TResult">What the handler returns.</typeparam>
public interface IRequestCqrs<TResult>;
