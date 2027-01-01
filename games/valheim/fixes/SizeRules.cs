public static class SizeRules
{
    public static int[] Heights(int screen) =>
        new[] { screen / 2, screen * 2 / 3, screen * 3 / 4, screen * 5 / 6, screen };

    public static int Width(int screenWidth, int screenHeight, int height) => screenWidth * height / screenHeight / 2 * 2;
}
