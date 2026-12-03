namespace Clustering.Model.DataRepresentation
{
    public interface IDataPoint
    {
        public int Id { get; }
        public int Dimension { get; }
        public int ClusterId { get; set; }

        /// <summary>
        /// Gets the coordinate at the index as a double
        /// </summary>
        public double GetCoordinateAt(int index);

        /// <summary>
        /// Returns all the coordinates as an array of doubles
        /// </summary>
        public double[] GetAllCoordinates();

        /// <summary>
        /// Creates and returns a deep copy of the point. Id is preserved
        /// </summary>
        public IDataPoint DeepCopy();
    }
}
