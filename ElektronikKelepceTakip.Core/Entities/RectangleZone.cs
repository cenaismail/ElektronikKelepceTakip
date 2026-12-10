namespace ElektronikKelepceTakip.Core.Entities
{
    public class RectangleZone : RestrictedZone
    {
        public float Left { get; set; }
        public float Top { get; set; }
        public float Width { get; set; }
        public float Height { get; set; }

        public override float DistanceFrom(float x, float y)
        {
            float right = Left + Width;
            float bottom = Top + Height;

            float dx = MathF.Max(0, MathF.Max(Left - x, x - right));
            float dy = MathF.Max(0, MathF.Max(Top - y, y - bottom));

            return MathF.Sqrt(dx * dx + dy * dy);
        }
    }
}