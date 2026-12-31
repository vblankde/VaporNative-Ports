// Exact-shaped scalar/native API boundary, isolated from published HK fixtures.
namespace SsShellContracts.GlobalEnums
{
    public enum GameState{PLAYING,PAUSED,EXITING_LEVEL,LOADING,ENTERING_LEVEL}
    public enum UIState{PLAYING,PAUSED,MAIN_MENU_HOME}
    public enum MapZone{NONE}
}
namespace SsShellContracts.TeamCherry.Localization
{
    public struct LocalisedString{public override string ToString()=>"native-text-boundary";}
    public static class Language{public static string Get(string key,string sheet)=>key;}
}
namespace SsShellContracts.InControl
{
    public sealed class Stick { public bool IsPressed; }
    public sealed class Device
    {
        public readonly Stick LeftStickButton = new(), RightStickButton = new();
        public void HoldSticks(bool held) => LeftStickButton.IsPressed = RightStickButton.IsPressed = held;
    }
    public static class InputManager { public static readonly Device ActiveDevice = new(); }
}
