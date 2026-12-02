namespace LP.Core.Models.Base
{
    public class OutlineVertex
    {
        public Point3D Point { get; set; }
        public double Bulge { get; set; }

        public OutlineVertex(Point3D point, double bulge = 0)
        {
            Point = point;
            Bulge = bulge;
        }
    }
}
