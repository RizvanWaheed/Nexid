using Amazon.Runtime;
using Amazon.Runtime.Credentials;
using Nexid.Common.Caching.Configuration;

namespace Nexid.Common.Caching.Redis;

/// <summary>ElastiCache IAM tokens (valid 15 minutes) signed with the credentials of the default AWS chain.</summary>
public sealed class AwsIamTokenSourceRedis(CacheOptionsConfiguration options, TimeProvider time) : ICacheTokenSourceRedis
{
    private readonly AWSCredentials _credentials = DefaultAWSCredentialsIdentityResolver.GetCredentials(null);

    public TimeSpan RenewEvery => TimeSpan.FromMinutes(10);

    public async Task<string> GetTokenAsync(CancellationToken ct)
    {
        var region = options.AwsIam.Region is { Length: > 0 } r ? r : Environment.GetEnvironmentVariable("AWS_REGION")
            ?? throw new InvalidOperationException("Cache:AwsIam:Region is not set.");
        var credentials = await _credentials.GetCredentialsAsync().ConfigureAwait(false);
        return SigV4PresignerRedis.ElastiCacheToken(options.AwsIam.CacheName!, options.User!, region, options.AwsIam.Serverless,
            credentials.AccessKey, credentials.SecretKey, credentials.UseToken ? credentials.Token : null, time.GetUtcNow());
    }
}
