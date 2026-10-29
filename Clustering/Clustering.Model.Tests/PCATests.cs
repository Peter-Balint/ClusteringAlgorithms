using Clustering.Model.DimensionalityReduction;

namespace Clustering.Model.Tests;

public class PCATests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void ReduceDimension_ReplacesRowsWithFiniteProjectedCoordinates(int dimension)
    {
        double[][] points = [[3, 0, 0], [-3, 0, 0], [0, 2, 0], [0, -2, 0], [0, 0, 1], [0, 0, -1]];
        var original = points[0];
        PCA.ReduceDimension(points, dimension);
        Assert.Equal(6, points.Length);
        Assert.NotSame(original, points[0]);
        Assert.All(points, point =>
        {
            Assert.Equal(dimension, point.Length);
            Assert.All(point, value => Assert.True(double.IsFinite(value)));
        });
        // The x axis has the largest variance and is retained at either rank.
        var squaredDistance = points[0].Zip(points[1], (a, b) => (a - b) * (a - b)).Sum();
        Assert.Equal(36, squaredDistance, 3);
    }

    [Fact]
    public void NewPointSetFromHigherDimension_PopulatesModelWithProjectedPoints()
    {
        var model = new MainModel();
        model.Initialize();
        double[][] points = [[1, 0, 2], [0, 2, 1], [3, 1, 0], [2, 4, 3]];
        model.NewPointSetFromHigherDimension(points, 2);
        var actual = model.GetAllPoints().ToArray();
        Assert.Equal(points.Length, actual.Length);
        for (var i = 0; i < points.Length; i++)
            Assert.Equal(points[i], actual[i].GetAllCoordinates());
    }
}
