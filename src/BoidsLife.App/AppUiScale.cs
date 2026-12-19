namespace BoidsLife.App;

internal static class AppUiScale
{
    public static int Pixels(int logicalPixels) => new Control().LogicalToDeviceUnits(logicalPixels);
}
