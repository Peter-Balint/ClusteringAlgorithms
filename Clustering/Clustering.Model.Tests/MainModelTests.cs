using Clustering.Model.DataRepresentation;

namespace Clustering.Model.Tests;

public class MainModelTests
{
    private static MainModel CreateModel(DisplayMode mode = DisplayMode.Spatial2D)
    {
        var model = new MainModel();
        model.ParameterSet.DisplayMode = mode;
        model.ParameterSet.InitialClusterNumber = 1;
        model.ParameterSet.IterationNumber = 2;
        model.ParameterSet.SpatialDistanceMetric = SpatialDistanceMetric.Euclidean;
        model.Initialize();
        return model;
    }

    [Theory]
    [InlineData(DisplayMode.Spatial2D, 2)]
    [InlineData(DisplayMode.Spatial3D, 3)]
    [InlineData(DisplayMode.Image, 3)]
    public void AddPoint_UsesDisplayModeAndRaisesEvent(DisplayMode mode, int dimension)
    {
        var model = CreateModel(mode);
        IDataPoint? created = null;
        object? sender = null;
        model.PointCreated += (source, point) => { sender = source; created = point; };
        model.AddPoint([10, 20, 30]);
        Assert.Same(model, sender);
        Assert.Same(Assert.Single(model.GetAllPoints()), created);
        Assert.Equal(dimension, created!.Dimension);
        if (mode == DisplayMode.Image) Assert.IsType<LabColorPoint>(created);
        model.RemovePoint(created.Id);
        Assert.Empty(model.GetAllPoints());
    }

    [Fact]
    public void NewPointSet_ReplacesPointsAndRaisesBatchEvent()
    {
        var model = CreateModel();
        model.AddPoint([99, 99]);
        IDataPoint[]? received = null;
        model.PointsCreated += (_, points) => received = points;
        model.NewPointSet([[1, 2], [3, 4]]);
        Assert.Equal(2, received!.Length);
        Assert.Equal(new[] { 0, 1 }, received.Select(point => point.Id));
        Assert.Equal(new double[] { 1, 2 }, model.GetAllPoints().First().GetAllCoordinates());
    }

    [Fact]
    public void IsRunnable_RequiresEnoughPointsAndUserDefinedCenters()
    {
        var model = CreateModel();
        Assert.False(model.IsRunnable);
        model.AddPoint([0, 0]);
        Assert.False(model.IsRunnable);
        model.AddPoint([2, 2]);
        Assert.True(model.IsRunnable);
        model.ParameterSet.InitialClusterNumber = 0;
        Assert.False(model.IsRunnable);
        model.ParameterSet.InitialClusterNumber = 1;
        model.ParameterSet.ClusterInitializationMethod = ClusterInitializationMethod.UserDefined;
        Assert.False(model.IsRunnable);
        IDataPoint? center = null;
        model.CenterCreated += (_, point) => center = point;
        model.AddCenter([1, 1]);
        Assert.True(model.IsRunnable);
        Assert.Equal(-1, center!.Id);
        Assert.Equal(new double[] { 1, 1 }, center.GetAllCoordinates());
    }

    [Fact]
    public void Initialize_PreservesPointsUnlessDisplayModeChanges()
    {
        var model = CreateModel();
        model.AddPoint([1, 2]);
        model.ParameterSet.IterationNumber = 5;
        model.Initialize();
        Assert.Single(model.GetAllPoints());
        model.ParameterSet.DisplayMode = DisplayMode.Spatial3D;
        model.Initialize();
        Assert.Empty(model.GetAllPoints());
    }

    [Fact]
    public void NewParameterSetAndRevert_RestoreSavedValues()
    {
        var model = new MainModel();
        model.NewParameterSet();
        Assert.Null(model.PreviousParameterSet);
        model.ParameterSet.Seed = 17;
        model.NewParameterSet();
        Assert.NotSame(model.ParameterSet, model.PreviousParameterSet);
        model.ParameterSet.Seed = 99;
        model.RevertParameters();
        Assert.Equal(17, model.ParameterSet.Seed);
        Assert.Null(model.PreviousParameterSet);
        model.RevertParameters();
        Assert.Equal(17, model.ParameterSet.Seed);
        model.NewParameterSet();
        Assert.Null(model.PreviousParameterSet);
    }

    [Fact]
    public async Task RunClustering_PublishesResultsAndForwardsProgress_AfterStopResetsCancellation()
    {
        var model = CreateModel();
        Assert.False(model.ResultsAvailable);
        Assert.Null(model.Results);
        model.NewPointSet([[0, 0], [2, 0]]);
        model.ParameterSet.IterationNumber = 3;
        model.StopClustering();
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var progress = new List<int>();
        model.StepFinished += (_, step) => progress.Add(step);
        model.ClusteringFinished += (_, _) => completion.TrySetResult();
        _ = model.RunClustering();
        await completion.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(model.ResultsAvailable);
        Assert.Equal(3, model.Results!.GetStepCount());
        Assert.Equal(new[] { 1, 2 }, progress);
        Assert.Equal(new double[] { 1, 0 }, model.Results.GetStepAt(2).Item2[0].CenterPoint.GetAllCoordinates());
    }
}
