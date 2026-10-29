
namespace Clustering.Model.DataRepresentation
{
    public class PointCloud
    {
        private Dictionary<int, IDataPoint> _points;
        private List<Cluster> _clusters;
        private Func<double[], int, IDataPoint> CreatePoint;
        private int _newId = 0;

        public int PointCount => _points.Count;

        public PointCloud(Func<double[], int, IDataPoint> createPoint)
        {
            _points = new Dictionary<int, IDataPoint>(256); //to skip frequent early capacity increases, without too much space wasted for smaller dicts
            CreatePoint = createPoint;
            _clusters = new List<Cluster>();
        }

        /// <summary>
        /// Creates and adds a data point to the collection from double coordinates
        /// </summary>
        public IDataPoint AddPoint(double[] coordinates)
        {
            IDataPoint point = CreatePoint(coordinates, GetNewId());
            _points.Add(point.Id, point);
            return point;
        }

        /// <summary>
        /// Removes a point from the collection by id
        /// </summary>
        public void RemovePoint(int PointId)
        {
            _points.Remove(PointId);
        }

        /// <summary>
        /// Adds a new cluster with id and center point
        /// </summary>
        public void AddCluster(int id, IDataPoint centerPoint)
        {
            _clusters.Add(new Cluster(id, centerPoint));
        }

        /// <summary>
        /// Gets the current delegate by which new points are created
        /// </summary>
        public Func<double[], int, IDataPoint> GetPointFactoryMethod()
        {
            return CreatePoint;
        }

        /// <summary>
        /// Gets a unique id for data points in this pointcloud
        /// </summary>
        private int GetNewId()
        {
            int newId = _newId;
            _newId++;
            return newId;
        }

        /// <summary>
        /// Gets all ids currently in use
        /// </summary>
        public int[] GetIds()
        {
            return _points.Keys.ToArray();
        }

        /// <summary>
        /// Gets all points from the collection
        /// </summary>
        public IEnumerable<IDataPoint> GetAllPoints()
        {
            return _points.Values;
        }

        /// <summary>
        /// Gets point by id
        /// </summary>
        public IDataPoint GetPoint(int id)
        {
            return _points[id];
        }

        /// <summary>
        /// Gets all clusters from the collection
        /// </summary>
        public IEnumerable<Cluster> GetClusters()
        {
            return _clusters;
        }

        /// <summary>
        /// Clears the collections holding data points and clusters and related fields
        /// </summary>
        public void Reset()
        {
            _points.Clear();
            _clusters.Clear();
            _newId = 0;
        }

        /// <summary>
        /// Resets the collection holding clusters and the cluster identities of data points
        /// </summary>
        public void ResetClustersOnly()
        {
            if (_clusters.Count > 0)
            {
                _clusters.Clear();
                foreach (KeyValuePair<int, IDataPoint> pointMapping in _points)
                {
                    pointMapping.Value.ClusterId = 0;
                }
            }
        }
    }
}
