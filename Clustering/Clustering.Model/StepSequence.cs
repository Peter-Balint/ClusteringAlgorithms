
using Clustering.Model.DataRepresentation;

namespace Clustering.Model
{
    public class StepSequence
    {
        private List<IDataPoint[]> _points;
        private List<Cluster[]> _clusters;

        public StepSequence()
        {
            _points = new List<IDataPoint[]>();
            _clusters = new List<Cluster[]>();
        }

        /// <summary>
        /// Saves a copy of the data points and clusters as a step
        /// </summary>
        public void SaveStepCopy(IDataPoint[] points, Cluster[] clusters)
        {
            IDataPoint[] copiedPoints = new IDataPoint[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                copiedPoints[i] = points[i].DeepCopy();
            }
            _points.Add(copiedPoints);

            Cluster[] copiedClusters = new Cluster[clusters.Length];
            for (int i = 0; i < clusters.Length; i++)
            {
                copiedClusters[i] = new Cluster(clusters[i].Id, clusters[i].CenterPoint.DeepCopy());
            }
            _clusters.Add(copiedClusters);
        }

        /// <summary>
        /// Gets the number of steps saved
        /// </summary>
        public int GetStepCount()
        {
            return _points.Count;
        }

        /// <summary>
        /// Gets a step by index
        /// </summary>
        public (IDataPoint[], Cluster[]) GetStepAt(int stepIndex)
        {
            return (_points.ElementAt(stepIndex), _clusters.ElementAt(stepIndex));
        }
    }
}
