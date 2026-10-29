using Clustering.Model.Algorithm;
using Clustering.Model.DataRepresentation;

namespace Clustering.Model.Tests;

public class KMeansAlgorithmTests
{
    private static PointCloud CreateCloud()
    {
        var cloud = new PointCloud((values, id) => new SpatialPoint(values, 2, id));
        foreach (double x in new double[] { 0, 2, 10, 12 }) cloud.AddPoint([x, 0]);
        return cloud;
    }

    private static ParameterSet Parameters() => new()
    {
        InitialClusterNumber = 2,
        ClusterInitializationMethod = ClusterInitializationMethod.UserDefined,
        SpatialDistanceMetric = SpatialDistanceMetric.Euclidean,
        TerminateCondition = TerminateCondition.IterationNumber,
        IterationNumber = 3,
        RandomizationType = RandomizationType.Seeded,
        Seed = 42
    };

    private static List<IDataPoint> Centers() =>
        [new SpatialPoint([0, 0], 2, -1), new SpatialPoint([12, 0], 2, -1)];

    [Theory]
    [InlineData(SpatialDistanceMetric.Manhattan)]
    [InlineData(SpatialDistanceMetric.Euclidean)]
    [InlineData(SpatialDistanceMetric.Sup)]
    public void Run_AssignsSeparatedGroupsAndComputesMeanCenters(SpatialDistanceMetric metric)
    {
        var parameters = Parameters();
        parameters.SpatialDistanceMetric = metric;
        var algorithm = new KMeansAlgorithm(parameters);
        var progress = new List<int>();
        algorithm.StepFinished += (_, step) => progress.Add(step);
        var result = algorithm.Run(CreateCloud(), CancellationToken.None, Centers());
        Assert.Equal(3, result.GetStepCount());
        Assert.Equal(new[] { 1, 2 }, progress);
        var (points, clusters) = result.GetStepAt(2);
        Assert.Equal(new[] { 0, 0, 1, 1 }, points.Select(point => point.ClusterId));
        Assert.Equal(new double[] { 1, 0 }, clusters[0].CenterPoint.GetAllCoordinates());
        Assert.Equal(new double[] { 11, 0 }, clusters[1].CenterPoint.GetAllCoordinates());
        Assert.Equal(new double[] { 0, 0 }, result.GetStepAt(0).Item2[0].CenterPoint.GetAllCoordinates());
    }

    [Fact]
    public void Run_MedoidCenters_AreActualMembersOfTheirClusters()
    {
        var parameters = Parameters();
        parameters.CenterType = CenterType.Medoid;
        var result = new KMeansAlgorithm(parameters).Run(CreateCloud(), CancellationToken.None, Centers());
        var (points, clusters) = result.GetStepAt(result.GetStepCount() - 1);
        foreach (var cluster in clusters)
            Assert.Contains(points, point => point.Id == cluster.CenterPoint.Id && point.ClusterId == cluster.Id);
    }

    [Fact]
    public void Run_MinimalDelta_StopsWhenCentersConverge()
    {
        var parameters = Parameters();
        parameters.TerminateCondition = TerminateCondition.MinimalDelta;
        parameters.MinimalDelta = 0.001;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var result = new KMeansAlgorithm(parameters).Run(CreateCloud(), timeout.Token, Centers());
        Assert.False(timeout.IsCancellationRequested);
        Assert.Equal(3, result.GetStepCount());
    }

    [Fact]
    public void Run_CancellationFromStepEvent_StopsFurtherIterations()
    {
        var parameters = Parameters();
        parameters.IterationNumber = 100;
        using var cancellation = new CancellationTokenSource();
        var algorithm = new KMeansAlgorithm(parameters);
        algorithm.StepFinished += (_, _) => cancellation.Cancel();
        var result = algorithm.Run(CreateCloud(), cancellation.Token, Centers());
        Assert.Equal(2, result.GetStepCount());
    }

    [Fact]
    public void Run_SeededInitialization_SelectsDistinctReproducibleCenters()
    {
        var parameters = Parameters();
        parameters.ClusterInitializationMethod = ClusterInitializationMethod.RandomDataPoint;
        var algorithm = new KMeansAlgorithm(parameters);
        var first = algorithm.Run(CreateCloud(), CancellationToken.None);
        var second = algorithm.Run(CreateCloud(), CancellationToken.None);
        var firstCenters = first.GetStepAt(0).Item2.Select(cluster => cluster.CenterPoint.Id).ToArray();
        Assert.Equal(2, firstCenters.Distinct().Count());
        Assert.Equal(firstCenters, second.GetStepAt(0).Item2.Select(cluster => cluster.CenterPoint.Id));
    }

    [Fact]
    public void Run_ImageMode_UsesLabPointsAndAveragesColors()
    {
        var parameters = Parameters();
        parameters.DisplayMode = DisplayMode.Image;
        parameters.InitialClusterNumber = 1;
        parameters.IterationNumber = 2;
        var cloud = new PointCloud((values, id) => new LabColorPoint(values, id));
        cloud.AddPoint([20, 0, 0]);
        cloud.AddPoint([40, 0, 0]);
        var result = new KMeansAlgorithm(parameters).Run(cloud, CancellationToken.None,
            [new LabColorPoint([20, 0, 0], -1)]);
        Assert.Equal(new double[] { 30, 0, 0 }, result.GetStepAt(1).Item2[0].CenterPoint.GetAllCoordinates());
    }
}
