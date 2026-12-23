namespace AstralForge.Domain;

public record Vector3Data(double X, double Y, double Z)
{
    public static Vector3Data One { get; } = new(1, 1, 1);
}
