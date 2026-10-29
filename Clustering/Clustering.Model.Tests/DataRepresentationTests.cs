using Clustering.Model.DataRepresentation;

namespace Clustering.Model.Tests;

public class DataRepresentationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Points_PreserveCoordinatesAndIdentity_WhenCopied(bool lab)
    {
        IDataPoint point = lab
            ? new LabColorPoint([50, 12, -8], 7, 3)
            : new SpatialPoint([50, 12, -8], 3, 7, 3);
        var copy = point.DeepCopy();

        Assert.NotSame(point, copy);
        Assert.Equal(7, copy.Id);
        Assert.Equal(3, copy.ClusterId);
        Assert.Equal(3, copy.Dimension);
        Assert.Equal(new double[] { 50, 12, -8 }, copy.GetAllCoordinates());
        Assert.Equal(12, copy.GetCoordinateAt(1));
        copy.ClusterId = 9;
        Assert.Equal(3, point.ClusterId);
    }

    [Fact]
    public void SpatialPoint_CopiesInputAndReturnedCoordinates()
    {
        double[] coordinates = [1, 2, 3];
        var point = new SpatialPoint(coordinates, 2, 0);
        coordinates[0] = 99;
        point.GetAllCoordinates()[1] = 99;
        Assert.Equal(new double[] { 1, 2 }, point.GetAllCoordinates());
        Assert.Throws<IndexOutOfRangeException>(() => point.GetCoordinateAt(2));
    }

    [Theory]
    [InlineData(SpatialDistanceMetric.Manhattan, 7)]
    [InlineData(SpatialDistanceMetric.Euclidean, 5)]
    [InlineData(SpatialDistanceMetric.Sup, 4)]
    public void SpatialDistances_ReturnKnownDistanceAndAreSymmetric(SpatialDistanceMetric metric, double expected)
    {
        IDistanceStrategy strategy = metric switch
        {
            SpatialDistanceMetric.Manhattan => new ManhattanDistance(),
            SpatialDistanceMetric.Euclidean => new EuclideanDistance(),
            _ => new SupDistance()
        };
        var a = new SpatialPoint([-1, -2, 5], 3, 0);
        var b = new SpatialPoint([2, 2, 5], 3, 1);
        Assert.Equal(expected, strategy.Distance(a, b), 10);
        Assert.Equal(expected, strategy.Distance(b, a), 10);
        Assert.Equal(0, strategy.Distance(a, a));
    }

    [Fact]
    public void LabDistance_MatchesKnownCiede2000Pair()
    {
        var strategy = new LabDistance();
        var a = new LabColorPoint([50, 2.6772, -79.7751], 0);
        var b = new LabColorPoint([50, 0, -82.7485], 1);
        Assert.Equal(2.0425, strategy.Distance(a, b), 4);
        Assert.Equal(strategy.Distance(a, b), strategy.Distance(b, a), 10);
        Assert.Equal(0, strategy.Distance(a, a), 10);
    }

    [Fact]
    public void Cluster_PreservesIdAndAllowsCenterReplacement()
    {
        var first = new SpatialPoint([1, 2], 2, 0);
        var second = new SpatialPoint([3, 4], 2, 1);
        var cluster = new Cluster(5, first);
        Assert.Equal(5, cluster.Id);
        Assert.Same(first, cluster.CenterPoint);
        cluster.CenterPoint = second;
        Assert.Same(second, cluster.CenterPoint);
    }

    [Fact]
    public void PointCloud_AddRemoveAndReset_ManageIdsPointsAndClusters()
    {
        Func<double[], int, IDataPoint> factory = (values, id) => new SpatialPoint(values, 2, id);
        var cloud = new PointCloud(factory);
        var first = cloud.AddPoint([1, 2]);
        var second = cloud.AddPoint([3, 4]);
        Assert.Same(factory, cloud.GetPointFactoryMethod());
        Assert.Equal(2, cloud.PointCount);
        Assert.Equal(new[] { 0, 1 }, cloud.GetIds());
        Assert.Same(first, cloud.GetPoint(0));
        cloud.RemovePoint(0);
        cloud.RemovePoint(999);
        Assert.Equal(2, cloud.AddPoint([5, 6]).Id);
        Assert.Throws<KeyNotFoundException>(() => cloud.GetPoint(0));
        cloud.AddCluster(4, second);
        second.ClusterId = 4;
        cloud.ResetClustersOnly();
        Assert.Empty(cloud.GetClusters());
        Assert.Equal(2, cloud.PointCount);
        Assert.All(cloud.GetAllPoints(), point => Assert.Equal(0, point.ClusterId));
        cloud.AddCluster(1, second);
        cloud.Reset();
        Assert.Empty(cloud.GetAllPoints());
        Assert.Empty(cloud.GetClusters());
        Assert.Equal(0, cloud.PointCount);
        Assert.Equal(0, cloud.AddPoint([7, 8]).Id);
    }
}
