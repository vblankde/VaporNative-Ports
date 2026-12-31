public sealed class LogoRules
{
    const long LastPictures = 2;

    readonly float patience;
    float waited;

    public LogoRules(float patience) => this.patience = patience;

    public bool HasEnded(long picture, long pictures, float seconds)
    {
        waited += seconds;
        return waited >= patience || pictures > LastPictures && picture >= pictures - LastPictures;
    }
}
