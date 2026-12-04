using Nexid.Common.Caching.Redis;

namespace Nexid.Tests.Caching;

public sealed class SigV4PresignerTestsCaching
{
    /// <summary>
    /// Expected value computed with an independent SigV4 implementation that reproduces AWS's published presigned-URL example
    /// (signature aeeed9bb…404 for examplebucket/test.txt), applied to the ElastiCache connect request.
    /// </summary>
    [Fact]
    public void Elasticache_token_is_a_sigv4_presigned_connect_request()
    {
        var token = SigV4PresignerRedis.ElastiCacheToken("Nexid", "nexid-services", "eu-west-1", serverless: true,
            "AKIAIOSFODNN7EXAMPLE", "wJalrXUtnFEMI/K7MDENG/bPxRfiCYEXAMPLEKEY", "FQoGZXIvYXdzEJr//token+/=",
            new DateTimeOffset(2026, 12, 4, 10, 15, 0, TimeSpan.Zero));

        Assert.Equal(
            "nexid/?Action=connect&ResourceType=ServerlessCache&User=nexid-services&X-Amz-Algorithm=AWS4-HMAC-SHA256"
            + "&X-Amz-Credential=AKIAIOSFODNN7EXAMPLE%2F20261204%2Feu-west-1%2Felasticache%2Faws4_request&X-Amz-Date=20261204T101500Z"
            + "&X-Amz-Expires=900&X-Amz-Security-Token=FQoGZXIvYXdzEJr%2F%2Ftoken%2B%2F%3D&X-Amz-SignedHeaders=host"
            + "&X-Amz-Signature=ecfa9022066be1a9fece06e37144fbeba80d9faf927af7173c6c383cd6ae57ba",
            token);
    }

    [Fact]
    public void Node_based_caches_have_no_resource_type_and_no_session_token_without_one()
    {
        var token = SigV4PresignerRedis.ElastiCacheToken("nexid", "svc", "us-east-1", serverless: false, "AK", "SK", null, DateTimeOffset.UnixEpoch);
        Assert.DoesNotContain("ResourceType", token);
        Assert.DoesNotContain("X-Amz-Security-Token", token);
        Assert.StartsWith("nexid/?Action=connect&User=svc&", token);
    }
}
