namespace Nexid.Common.Caching.Configuration;

/// <summary>ElastiCache IAM authentication (<c>Cache:AwsIam</c>). The AWS credentials come from the default chain
/// (environment, profile, ECS task role, EC2 instance profile, EKS Pod Identity or IRSA).</summary>
public sealed class AwsIamOptionsConfiguration
{
    /// <summary>The replication group or serverless cache name, as in <c>aws elasticache describe-…</c>.</summary>
    public string? CacheName { get; set; }

    /// <summary>The AWS Region of the cache, for example <c>eu-west-1</c>. Empty: <c>AWS_REGION</c>.</summary>
    public string? Region { get; set; }

    /// <summary>True for an ElastiCache Serverless cache (the token then names <c>ResourceType=ServerlessCache</c>).</summary>
    public bool Serverless { get; set; }
}
