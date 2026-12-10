namespace ElektronikKelepceTakip.Core.Entities
{
    public class CircleZone : RestrictedZone
    {
        public float CenterX { get; set; }
        public float CenterY { get; set; }
        public float Radius { get; set; }

        public override float DistanceFrom(float x, float y)
        {
            float dx = x - CenterX;
            float dy = y - CenterY;
            float distanceToCenter = MathF.Sqrt(dx * dx + dy * dy);

            return MathF.Max(0, distanceToCenter - Radius);
        }
    }
}