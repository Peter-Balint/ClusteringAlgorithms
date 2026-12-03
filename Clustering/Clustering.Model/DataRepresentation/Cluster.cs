
namespace Clustering.Model.DataRepresentation
{
    public class Cluster
    {
        public int Id { get; }

        public IDataPoint CenterPoint;

        public Cluster(int id, IDataPoint centerPoint)
        {
            Id = id;
            CenterPoint = centerPoint;
        }
    }
}
