namespace AuctionPlatform.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class IntegrationTestCollection : ICollectionFixture<AuctionApiFactory>
{
    public const string Name = "Integration";
}
