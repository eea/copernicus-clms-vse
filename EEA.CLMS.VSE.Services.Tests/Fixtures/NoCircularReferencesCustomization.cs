using AutoFixture;

namespace EEA.CLMS.VSE.Services.Tests.Fixtures;

/// <summary>
/// Ensures that any AutoFixture circular references are ignored.
/// These are often found in EF relationships
/// </summary>
public class NoCircularReferencesCustomization : ICustomization
{
    public void Customize(IFixture fixture)
    {
        fixture
            .Behaviors
            .OfType<ThrowingRecursionBehavior>()
            .ToList()
            .ForEach(behavior =>
                fixture
                    .Behaviors
                    .Remove(behavior)
            );
        fixture
            .Behaviors
            .Add(new OmitOnRecursionBehavior());
    }
}
