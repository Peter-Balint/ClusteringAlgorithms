using Clustering.Model.DataRepresentation;

namespace Clustering.Model.Tests;

public class StepSequenceTests
{
    [Fact]
    public void SaveStepCopy_KeepsIndependentPointAndCenterSnapshots()
    {
        var sequence = new StepSequence();
        Assert.Equal(0, sequence.GetStepCount());
        var point = new SpatialPoint([1, 2], 2, 7, 1);
        var cluster = new Cluster(1, point);
        sequence.SaveStepCopy([point], [cluster]);
        point.ClusterId = 2;
        cluster.CenterPoint = new SpatialPoint([9, 9], 2, -1);
        sequence.SaveStepCopy([point], [cluster]);

        Assert.Equal(2, sequence.GetStepCount());
        var (points, clusters) = sequence.GetStepAt(0);
        Assert.NotSame(point, points[0]);
        Assert.NotSame(cluster, clusters[0]);
        Assert.NotSame(points[0], clusters[0].CenterPoint);
        Assert.Equal(1, points[0].ClusterId);
        Assert.Equal(1, clusters[0].Id);
        Assert.Equal(new double[] { 1, 2 }, clusters[0].CenterPoint.GetAllCoordinates());
        Assert.Equal(2, sequence.GetStepAt(1).Item1[0].ClusterId);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void GetStepAt_WithoutMatchingStep_Throws(int index)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StepSequence().GetStepAt(index));
    }
}
