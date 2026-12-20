namespace Wane.IntegrationTests;

/// <summary>
/// Puts the test classes that use <see cref="WaneApiFactory"/> in one collection, so they share its
/// container and run one after the other, because they share one database.
/// </summary>
[CollectionDefinition(Name)]
public class IntegrationCollection : ICollectionFixture<WaneApiFactory>
{
    /// <summary>The name of the collection, used by <c>[Collection]</c> on the test classes.</summary>
    public const string Name = "Integration";
}
