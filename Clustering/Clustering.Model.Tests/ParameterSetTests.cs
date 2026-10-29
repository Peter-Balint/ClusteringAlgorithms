namespace Clustering.Model.Tests;

public class ParameterSetTests
{
    [Fact]
    public void Copy_PreservesEveryParameterAndIsIndependent()
    {
        var original = new ParameterSet
        {
            DisplayMode = DisplayMode.Image,
            SpatialDistanceMetric = SpatialDistanceMetric.Sup,
            CenterType = CenterType.Medoid,
            TerminateCondition = TerminateCondition.MinimalDelta,
            IterationNumber = 17,
            MinimalDelta = 0.125,
            ClusterInitializationMethod = ClusterInitializationMethod.UserDefined,
            RandomizationType = RandomizationType.Seeded,
            Seed = 42,
            InitialClusterNumber = 3
        };
        var copy = original.Copy();
        Assert.NotSame(original, copy);
        foreach (var property in typeof(ParameterSet).GetProperties())
            Assert.Equal(property.GetValue(original), property.GetValue(copy));
        copy.Seed = 99;
        Assert.Equal(42, original.Seed);
    }

    [Fact]
    public void HasBreakingChanges_DetectsMissingPreviousModeAndInitializationChanges()
    {
        var parameters = new ParameterSet();
        Assert.True(parameters.HasBreakingChanges(null));
        var previous = parameters.Copy();
        Assert.False(parameters.HasBreakingChanges(previous));
        parameters.DisplayMode = DisplayMode.Image;
        Assert.True(parameters.HasBreakingChanges(previous));
        parameters.DisplayMode = previous.DisplayMode;
        parameters.ClusterInitializationMethod = ClusterInitializationMethod.UserDefined;
        Assert.True(parameters.HasBreakingChanges(previous));
    }

    [Fact]
    public void HasBreakingChanges_AllowsAlgorithmParameterChanges()
    {
        var parameters = new ParameterSet();
        var previous = parameters.Copy();
        parameters.Seed = 7;
        parameters.InitialClusterNumber = 3;
        parameters.IterationNumber = 10;
        parameters.MinimalDelta = 0.01;
        parameters.CenterType = CenterType.Medoid;
        parameters.SpatialDistanceMetric = SpatialDistanceMetric.Euclidean;
        parameters.TerminateCondition = TerminateCondition.MinimalDelta;
        parameters.RandomizationType = RandomizationType.Seeded;
        Assert.False(parameters.HasBreakingChanges(previous));
    }

    [Fact]
    public void GetRandomInstance_RandomMode_ReturnsSeparateGenerators()
    {
        var parameters = new ParameterSet { RandomizationType = RandomizationType.Random };
        Assert.NotSame(parameters.GetRandomInstance(), parameters.GetRandomInstance());
    }

    [Fact]
    public void GetRandomInstance_WithSameSeed_ProducesSameSequence()
    {
        var parameters = new ParameterSet
        {
            RandomizationType = RandomizationType.Seeded,
            Seed = 42
        };

        var first = parameters.GetRandomInstance();
        var second = parameters.GetRandomInstance();

        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(first.Next(), second.Next());
        }
    }
}
