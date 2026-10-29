using Clustering.Model.DataRepresentation;

namespace Clustering.Model.Algorithm
{
    internal interface IAlgorithm
    {
        /// <summary>
        /// Runs the clustering algorithm of the object referenced by the IAlgorithm reference on the provided PointCloud.
        /// Returns the results as a StepSequence object. Cancellable by the passed CancellationToken if ran asynchronously.
        /// </summary>
        public StepSequence Run(PointCloud pointCloud, CancellationToken ct, List<IDataPoint>? initialCenters);
        event EventHandler<int> StepFinished;
    }
}
