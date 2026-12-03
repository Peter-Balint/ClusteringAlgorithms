using Clustering.Model.Algorithm;
using Clustering.Model.DataRepresentation;
using Clustering.Model.DimensionalityReduction;


namespace Clustering.Model
{
    public class MainModel
    {
        private PointCloud _pointCloud;
        private IAlgorithm _algorithm;
        private CancellationTokenSource _tokenSource;
        private List<IDataPoint> _handPickedInitialCenters;
        private bool _firstParameterSet = true;

        public ImageHandler ImageHandler { get; }
        public ParameterSet ParameterSet { get; private set; }
        public ParameterSet? PreviousParameterSet { get; set; }
        public StepSequence? Results { get; private set; }
        public bool ResultsAvailable => Results != null;
        public bool NewResultsAvailable { get; private set; } = false;
        public bool IsRunnable => ParameterSet.InitialClusterNumber != 0 && _pointCloud.PointCount > ParameterSet.InitialClusterNumber
            && (ParameterSet.ClusterInitializationMethod == ClusterInitializationMethod.RandomDataPoint || _handPickedInitialCenters.Count >= ParameterSet.InitialClusterNumber);

        public event EventHandler? ClusteringFinished;
        public event EventHandler<int>? StepFinished;
        public event EventHandler<IDataPoint>? PointCreated;
        public event EventHandler<IDataPoint[]>? PointsCreated;
        public event EventHandler<IDataPoint>? CenterCreated;

        public MainModel()
        {
            ParameterSet = new ParameterSet();
            PreviousParameterSet = null;
            ImageHandler = new ImageHandler();
            _tokenSource = new CancellationTokenSource();
            _handPickedInitialCenters = [];
        }

        /// <summary>
        /// Creates a delegate for point creation based on the current parameters
        /// </summary>
        private Func<double[], int, IDataPoint> CreatePointFactory()
        {
            return ParameterSet.DisplayMode switch
            {
                DisplayMode.Spatial2D =>
                    (coordinates, id) => new SpatialPoint(coordinates, 2, id),

                DisplayMode.Spatial3D =>
                    (coordinates, id) => new SpatialPoint(coordinates, 3, id),

                DisplayMode.Image =>
                    (coordinates, id) => new LabColorPoint(coordinates, id),

                _ => throw new ArgumentOutOfRangeException(
                    nameof(ParameterSet.DisplayMode))
            };
        }

        /// <summary>
        /// Gets all data points currently in the pointcloud
        /// </summary>
        public IEnumerable<IDataPoint> GetAllPoints()
        {
            return _pointCloud.GetAllPoints();
        }

        /// <summary>
        /// Creates and adds a data point from double coordinates
        /// </summary>
        public void AddPoint(double[] coordinates, int clusterId = 0)
        {
            IDataPoint point = _pointCloud.AddPoint(coordinates);
            PointCreated?.Invoke(this, point);
        }

        /// <summary>
        /// Removes a point by id
        /// </summary>
        public void RemovePoint(int id)
        {
            _pointCloud.RemovePoint(id);
        }

        /// <summary>
        /// Clears the current pointcloud and adds a new set of data points
        /// </summary>
        public void NewPointSet(IEnumerable<double[]> pointCoordinates)
        {
            _pointCloud.Reset();
            foreach (double[] point in pointCoordinates)
            {
                _pointCloud.AddPoint(point);
            }
            PointsCreated?.Invoke(this, _pointCloud.GetAllPoints().ToArray());
            _handPickedInitialCenters.Clear();
        }

        /// <summary>
        /// Reduces the new set of data points to the  desired dimension.
        /// Clears the current pointcloud and adds a new set of data points
        /// </summary>
        public void NewPointSetFromHigherDimension(double[][] pointCoordinates, int toDim)
        {
            PCA.ReduceDimension(pointCoordinates, toDim);
            NewPointSet(pointCoordinates);
        }

        /// <summary>
        /// Adds a new center point to the collection
        /// </summary>
        public void AddCenter(double[] coordinates)
        {
            _handPickedInitialCenters.Add(CreatePointFactory().Invoke(coordinates, -1));
            CenterCreated?.Invoke(this, _handPickedInitialCenters.Last());
        }

        /// <summary>
        /// Adds a new set of parameters, and saves the current one as fallback
        /// </summary>
        public void NewParameterSet()
        {
            if (_firstParameterSet)
            {
                _firstParameterSet = false;
                PreviousParameterSet = null;
            }
            else
            {
                PreviousParameterSet = ParameterSet.Copy();
            }
        }

        /// <summary>
        /// Reinitializes components that observe breaking changes in the parameter set
        /// </summary>
        public void Initialize()
        {
            if (ParameterSet.HasBreakingChanges(PreviousParameterSet))
            {
                _pointCloud = new PointCloud(CreatePointFactory());
                _algorithm = new KMeansAlgorithm(ParameterSet);
                _algorithm.StepFinished += (_, progress) => StepFinished?.Invoke(this, progress);
                if (PreviousParameterSet is null) { PreviousParameterSet = ParameterSet.Copy(); }
            }
        }

        /// <summary>
        /// Reverts the set of parameters to the previous version
        /// </summary>
        public void RevertParameters()
        {
            if (PreviousParameterSet is null) return;
            ParameterSet = PreviousParameterSet;
            PreviousParameterSet = null;
            _firstParameterSet = true;
        }

        /// <summary>
        /// Runs the clustering asynchronously
        /// </summary>
        public async Task RunClustering()
        {
            NewResultsAvailable = false;
            Results = await Task.Run(() => _algorithm.Run(_pointCloud, _tokenSource.Token, _handPickedInitialCenters));
            NewResultsAvailable = true;
            ClusteringFinished?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Cancels the running clustering
        /// </summary>
        public void StopClustering()
        {
            _tokenSource.Cancel();
            _tokenSource.Dispose();
            _tokenSource = new CancellationTokenSource();
        }

        /// <summary>
        /// Loads image from file path
        /// </summary>
        public void LoadImage(string filePath)
        {
            _pointCloud.Reset();
            ImageHandler.LoadImage(filePath, _pointCloud);
        }

        /// <summary>
        /// Clears the currently available results
        /// </summary>
        public void ClearResults()
        {
            Results = null;
        }
    }


}
