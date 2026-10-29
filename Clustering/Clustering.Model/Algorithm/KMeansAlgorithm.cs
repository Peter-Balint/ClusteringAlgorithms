
using Clustering.Model.DataRepresentation;

namespace Clustering.Model.Algorithm
{
    internal class KMeansAlgorithm : IAlgorithm
    {
        private readonly ParameterSet _parameters;
        private IDistanceStrategy _distanceStrategy;

        public event EventHandler<int>? StepFinished;

        public KMeansAlgorithm(ParameterSet parameters)
        {
            _parameters = parameters;
            if (parameters.DisplayMode == DisplayMode.Spatial2D || parameters.DisplayMode == DisplayMode.Spatial3D)
            {
                switch (parameters.SpatialDistanceMetric)
                {
                    case SpatialDistanceMetric.Euclidean:
                        {
                            _distanceStrategy = new EuclideanDistance();
                            break;
                        }
                    case SpatialDistanceMetric.Manhattan:
                        {
                            _distanceStrategy = new ManhattanDistance();
                            break;
                        }
                    case SpatialDistanceMetric.Sup:
                        {
                            _distanceStrategy = new SupDistance();
                            break;
                        }
                }
            }
            else _distanceStrategy = new LabDistance();
        }

        /// <summary>
        /// Runs the clustering algorithm on the provided PointCloud.
        /// Returns the results as a StepSequence object. Cancellable by the passed CancellationToken if ran asynchronously.
        /// </summary>
        public StepSequence Run(PointCloud pointCloud, CancellationToken ct, List<IDataPoint>? initialCenters = null)
        {
            StepSequence results = new StepSequence();

            pointCloud.ResetClustersOnly();
            List<int> centerIds = new List<int>();
            int[] pointIds = pointCloud.GetIds();
            Random rand = _parameters.GetRandomInstance();

            if (initialCenters is null || _parameters.ClusterInitializationMethod == ClusterInitializationMethod.RandomDataPoint)
            {
                for (int i = 0; i < _parameters.InitialClusterNumber; i++)
                {
                    //can try to check if chosen points are different by value as well, not just different instances of the same point in space or color
                    int index = rand.Next(pointIds.Length);
                    while (centerIds.Contains(pointIds[index]))
                    {
                        index = rand.Next(pointIds.Length);
                    }
                    centerIds.Add(pointIds[index]);
                }
                for (int i = 0; i < _parameters.InitialClusterNumber; i++)
                {
                    pointCloud.AddCluster(i, pointCloud.GetPoint(centerIds[i]));
                }
            }
            else
            {
                for (int i = 0; i < _parameters.InitialClusterNumber; i++)
                {
                    pointCloud.AddCluster(i, initialCenters[i]);
                }
            }

            IDataPoint[] points = pointCloud.GetAllPoints().ToArray();
            Cluster[] clusters = pointCloud.GetClusters().ToArray();

            results.SaveStepCopy(points, clusters);

            int currentStep = 0;
            do
            {
                currentStep++;
                RedistributePoints(points, clusters);
                AssignNewCenters(points, clusters, pointCloud.GetPointFactoryMethod());

                results.SaveStepCopy(points, clusters);
                StepFinished?.Invoke(this, currentStep);
            } while (!IsTerminateConditionFullfilled(results) && !ct.IsCancellationRequested);

            return results;
        }

        /// <summary>
        /// Redistributes the data points between the clusters based on distance from the centerpoints by the current distance strategy
        /// </summary>
        private void RedistributePoints(IDataPoint[] points, Cluster[] clusters)
        {
            double minDistance;
            Cluster closestCluster;
            double distance;

            foreach (IDataPoint point in points)
            {
                minDistance = double.MaxValue;
                closestCluster = null!;
                foreach (Cluster cluster in clusters)
                {
                    distance = _distanceStrategy.Distance(point, cluster.CenterPoint);
                    if (distance <= minDistance)
                    {
                        minDistance = distance;
                        closestCluster = cluster;
                    }
                }
                point.ClusterId = closestCluster.Id;
            }
        }

        /// <summary>
        /// Checks for the ... of the termination condition set as a parameter
        /// </summary>
        private bool IsTerminateConditionFullfilled(StepSequence pastSteps)
        {
            switch (_parameters.TerminateCondition)
            {
                case TerminateCondition.IterationNumber:
                    {
                        if (pastSteps.GetStepCount() == _parameters.IterationNumber) return true;
                        else return false;
                    }
                case TerminateCondition.MinimalDelta:
                    {
                        double maxDelta = 0; double delta;
                        int stepCount = pastSteps.GetStepCount();
                        if (stepCount < 2) return false;
                        Cluster[] lastStepClusters = pastSteps.GetStepAt(stepCount - 1).Item2;
                        Cluster[] stepBeforeClusters = pastSteps.GetStepAt(stepCount - 2).Item2;
                        for (int i = 0; i < lastStepClusters.Length; i++)
                        {
                            delta = _distanceStrategy.Distance(lastStepClusters[i].CenterPoint, stepBeforeClusters[i].CenterPoint);
                            if (delta > maxDelta) maxDelta = delta;
                        }
                        if (maxDelta < _parameters.MinimalDelta) return true;
                        else return false;
                    }
                default: throw new Exception("Unexpected value in parameter Terminate Condition");
            }
        }

        /// <summary>
        /// Assigns new center points to the clusters based on the given data points
        /// </summary>
        private void AssignNewCenters(IDataPoint[] points, Cluster[] clusters, Func<double[], int, IDataPoint> CreatePoint)
        {
            IDataPoint[] pointsInCluster;
            int pointNumber;
            //nem euklidészi metrikánál ugyanaz az átlag?
            double[] centerCoordinates;
            foreach (Cluster cluster in clusters)
            {
                centerCoordinates = new double[points[0].Dimension];
                pointsInCluster = points.Where((p) => p.ClusterId == cluster.Id).ToArray();
                pointNumber = pointsInCluster.Length;
                foreach (IDataPoint point in pointsInCluster)
                {
                    for (int i = 0; i < point.Dimension; i++)
                    {
                        centerCoordinates[i] += point.GetCoordinateAt(i) / pointNumber;
                    }
                }
                if (_parameters.CenterType == CenterType.Mean)
                {
                    //cluster centers don't need their own id when they are not actual points, and if they are they aren't assigned like this
                    cluster.CenterPoint = CreatePoint(centerCoordinates, -1);
                }
                else if (_parameters.CenterType == CenterType.Medoid)
                {
                    //what happens if cluster is empty? for now not possible, but could become problematic later
                    IDataPoint centerMean = CreatePoint(centerCoordinates, -1);
                    IDataPoint bestRepresentative = pointsInCluster[0];
                    double minDistance = _distanceStrategy.Distance(bestRepresentative, centerMean);
                    double distance;
                    for (int i = 1; i < pointsInCluster.Length; i++)
                    {
                        distance = _distanceStrategy.Distance(pointsInCluster[i], centerMean);
                        if (distance < minDistance)
                        {
                            minDistance = distance;
                            bestRepresentative = pointsInCluster[i];
                        }
                    }
                    cluster.CenterPoint = bestRepresentative;
                }
            }
        }
    }
}
