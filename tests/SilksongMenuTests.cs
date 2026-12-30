using SsShellContracts.Engine;
using Xunit;
using static SsShellContracts.FixtureAccess;
namespace SsShellContracts;

[CollectionDefinition("SS production shell",DisableParallelization=true)]
public class SilksongShellCollection{}

[Collection("SS production shell")]
public partial class SilksongMenuTests
{
    sealed class Live : IDisposable
    {
        internal readonly GameManager Manager;
        internal readonly DualScreenV2 Owner;
        internal DsMenu Menu=>Field<DsMenu>(Owner,"_shell");
        internal FakeCopy Copy=>Menu.Copy;
        internal Camera Camera=>Field<Camera>(Menu,"_camera");
        internal DsHudView Hud=>Field<DsHudView>(Menu,"_hud");
        internal Live(string health=null,bool paused=false,Func<FakeCopy> create=null)
        {
            Time.unscaledTime=10;Time.frameCount=1;DsGameData.InGame=true;
            DsTouch.SurfaceSize=new(1240,1080);Time.realtimeSinceStartup=10;
            Display.displays=new[]{new Display(),new Display()};
            PortSettings.Enabled=true;PortSettings.Health=health;DsMenu.Create=create;DsMenu.Tries=0;
            DsTouch.Ready=true;DsTouch.Events.Clear();Debug.Errors.Clear();
            Manager=new(){isPaused=paused};Manager.ui.uiState=paused?GlobalEnums.UIState.PAUSED:GlobalEnums.UIState.PLAYING;
            GameManager.SilentInstance=Manager;
            GameObject.LastAdded=null;
            typeof(DualScreenV2).GetMethod("Bootstrap",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,null);
            Owner=Assert.IsType<DualScreenV2>(GameObject.LastAdded);
            Call(Owner,"Start");EngineBoundary.DrainBringup();
            Update();
        }
        internal void Update(){Call(Owner,"Update");Time.frameCount++;}
        internal void Touch(TouchPhase phase,float x,float layoutY,double after=0)=>
            DsTouch.Events.Add(new(){FingerId=1,Phase=phase,Position=new(x,1080-layoutY),Time=Time.unscaledTime+after});
        internal void Tap(float x,float layoutY){Touch(TouchPhase.Began,x,layoutY);Touch(TouchPhase.Ended,x,layoutY,.05);Update();}
        internal void Sticks()
        {
            InControl.InputManager.ActiveDevice.HoldSticks(true);Update();Update();
            InControl.InputManager.ActiveDevice.HoldSticks(false);Update();
        }
        public void Dispose()
        {
            Call(Owner,"Shutdown");Call(Owner,"Shutdown");GameManager.SilentInstance=null;
            PortSettings.Health=null;DsMenu.Create=null;InControl.InputManager.ActiveDevice.HoldSticks(false);
        }
    }

    [Fact]
    public void The_menu_opens_on_the_map_and_a_tab_moves_to_its_page()
    {
        using var live=new Live();
        Assert.Equal("map",live.Menu.ActiveId);Assert.Equal(new[]{4},live.Copy.Opened);Assert.True(live.Camera.enabled);
        live.Tap(310,40);
        Assert.Equal("loadout",live.Menu.ActiveId);Assert.Equal(new[]{4,1},live.Copy.Opened);
        Assert.Equal((4,1),live.Menu.Moves[^1]);
        live.Tap(310,40);
        Assert.Equal(new[]{4,1},live.Copy.Opened);Assert.Empty(Debug.Errors);
    }

    [Theory][InlineData(null)][InlineData("bottom")][InlineData("both")]
    public void The_page_fills_the_screen_wherever_health_is(string health)
    {
        using var live=new Live(health);
        Assert.Equal(health!=null,Field(live.Menu,"_hud")!=null);
        live.Tap(620,540);
        Assert.Equal(DsGameMenu.Place.x,live.Menu.LastWorld.x,3);Assert.Equal(0f,live.Menu.LastWorld.y,3);
        live.Tap(1239,540);
        float half=live.Camera.orthographicSize*1240f/1080f,edge=half*619f/620f;
        Assert.Equal(DsGameMenu.Place.x+edge,live.Menu.LastWorld.x,2);Assert.True(half>=9.99f);
    }

    [Fact]
    public void Health_follows_its_setting_without_a_restart_of_the_game()
    {
        using var live=new Live();var first=live.Menu;live.Tap(310,40);
        PortSettings.Health="bottom";live.Update();
        Assert.NotSame(first,live.Menu);Assert.Equal(1,first.Copy.Destroys);Assert.NotNull(live.Hud);
        Assert.Equal("loadout",live.Menu.ActiveId);
        PortSettings.Health="top";live.Update();
        Assert.Null(Field(live.Menu,"_hud"));Assert.Equal(0,Camera.PreSubscribers);
    }

    [Fact]
    public void Pausing_blanks_the_menu_drops_the_touch_and_comes_back_to_the_same_page()
    {
        using var live=new Live("both");live.Tap(310,40);
        live.Touch(TouchPhase.Began,500,500);live.Update();
        int cancels=live.Menu.Cancels,ticks=live.Menu.Ticks,seen=live.Menu.Gestures.Count;
        int releases=live.Copy.Releases;live.Manager.Pause(true);
        Assert.True(live.Copy.Releases>releases);Assert.False(live.Camera.enabled);Assert.True(live.Menu.Cancels>cancels);Assert.False(Field<bool>(live.Hud,"_wanted"));
        live.Touch(TouchPhase.Moved,700,500);live.Touch(TouchPhase.Ended,700,500);live.Update();live.Tap(600,40);
        Assert.Equal(seen,live.Menu.Gestures.Count);Assert.Equal(ticks,live.Menu.Ticks);
        live.Manager.Pause(false);live.Update();
        Assert.True(live.Camera.enabled);Assert.Equal("loadout",live.Menu.ActiveId);Assert.Equal(new[]{4,1},live.Copy.Opened);
        Assert.Equal(1,DsMenu.Tries);Assert.Empty(Debug.Errors);
    }

    [Theory][InlineData(true,false)][InlineData(false,true)]
    public void A_pause_whose_event_was_missed_still_stops_touches(bool paused,bool uiPaused)
    {
        using var live=new Live();
        live.Manager.isPaused=paused;live.Manager.ui.uiState=uiPaused?GlobalEnums.UIState.PAUSED:GlobalEnums.UIState.PLAYING;
        live.Tap(310,40);
        Assert.Equal("map",live.Menu.ActiveId);Assert.False(live.Camera.enabled);
    }

    [Fact]
    public void Starting_paused_builds_nothing_until_play_resumes()
    {
        using var live=new Live(paused:true);
        Assert.Equal(0,DsMenu.Tries);Assert.False(live.Camera.enabled);
        live.Manager.Pause(false);live.Update();
        Assert.Equal(1,DsMenu.Tries);Assert.True(live.Camera.enabled);
    }

    [Fact]
    public void A_room_change_ignores_touches_until_the_room_is_entered()
    {
        using var live=new Live();live.Touch(TouchPhase.Began,500,500);live.Update();
        int releases=live.Copy.Releases;
        live.Manager.IsInSceneTransition=true;live.Manager.Unload();
        Assert.True(live.Copy.Releases>releases);
        int ticks=live.Menu.Ticks,seen=live.Menu.Gestures.Count;
        live.Touch(TouchPhase.Ended,500,500);live.Update();live.Tap(310,40);
        Assert.Equal(ticks,live.Menu.Ticks);Assert.Equal(seen,live.Menu.Gestures.Count);Assert.Equal("map",live.Menu.ActiveId);
        live.Manager.Finish();live.Update();live.Tap(310,40);
        Assert.Equal("loadout",live.Menu.ActiveId);Assert.Equal(1,DsMenu.Tries);
    }

    [Theory][InlineData("bottom")][InlineData("both")]
    public void Health_stays_below_through_a_room_change(string health)
    {
        using var live=new Live(health);var hud=live.Hud;var below=new List<bool>();
        void Look()=>below.Add(Field<bool>(hud,"_wanted"));
        live.Manager.IsInSceneTransition=true;live.Manager.Unload();Look();live.Update();Look();
        live.Manager.Boundary();Look();live.Update();Look();
        live.Manager.Enter();Look();live.Update();Look();
        live.Manager.Finish();Look();live.Update();Look();
        Assert.DoesNotContain(false,below);Assert.Same(hud,live.Hud);Assert.Empty(Debug.Errors);
    }

    [Fact]
    public void A_copy_of_another_save_is_replaced_on_the_page_that_was_open()
    {
        using var live=new Live();live.Tap(310,40);var old=live.Copy;int cancels=live.Menu.Cancels;
        old.Stale=true;Time.unscaledTime+=3;live.Update();
        Assert.NotSame(old,live.Copy);Assert.Equal(1,old.Destroys);Assert.Equal(1,live.Menu.Drops);
        Assert.Equal(cancels,live.Menu.Cancels);
        Assert.Equal(new[]{1},live.Copy.Opened);Assert.True(live.Camera.enabled);
    }

    [Fact]
    public void A_menu_that_cannot_be_copied_yet_is_retried_every_two_seconds()
    {
        FakeCopy ready=null;
        using var live=new Live(create:()=>ready);
        for(int i=0;i<50;i++)live.Update();
        Assert.Equal(1,DsMenu.Tries);Assert.False(live.Camera.enabled);live.Tap(310,40);
        ready=new FakeCopy();Time.unscaledTime+=2.1f;live.Update();
        Assert.Equal(2,DsMenu.Tries);Assert.True(live.Camera.enabled);Assert.Equal(new[]{4},ready.Opened);
    }

    [Fact]
    public void A_copy_that_is_still_loading_stays_dark()
    {
        var slow=new FakeCopy{Ready=false};
        using var live=new Live(create:()=>slow);live.Update();
        Assert.False(live.Camera.enabled);Assert.Empty(slow.Opened);Assert.True(slow.Ticks>0);
        slow.Ready=true;live.Update();
        Assert.True(live.Camera.enabled);Assert.Equal(new[]{4},slow.Opened);
    }

    [Fact]
    public void The_games_own_menu_has_the_touches_to_itself_while_it_is_open()
    {
        using var live=new Live();
        live.Copy.NativeOpen=true;live.Update();int ticks=live.Copy.Ticks;
        live.Tap(310,40);
        Assert.Equal("map",live.Menu.ActiveId);Assert.Equal(ticks,live.Copy.Ticks);Assert.True(live.Camera.enabled);
        live.Copy.NativeOpen=false;live.Update();live.Tap(310,40);
        Assert.Equal("loadout",live.Menu.ActiveId);
    }

    [Fact]
    public void A_finger_held_through_a_pause_cannot_select_afterwards()
    {
        using var live=new Live();live.Touch(TouchPhase.Began,310,40);live.Update();
        live.Manager.Pause(true);live.Update();live.Manager.Pause(false);live.Update();
        live.Touch(TouchPhase.Ended,310,40);live.Update();
        Assert.Equal("map",live.Menu.ActiveId);
    }

    [Fact]
    public void Both_sticks_switch_the_menu_off_and_on_and_leave_health_alone()
    {
        using var live=new Live("both");live.Tap(310,40);
        live.Sticks();
        Assert.False(live.Camera.enabled);Assert.True(Field<bool>(live.Hud,"_wanted"));
        live.Tap(100,40);Assert.Equal("loadout",live.Menu.ActiveId);
        live.Manager.Pause(true);live.Update();Assert.False(Field<bool>(live.Hud,"_wanted"));
        live.Manager.Pause(false);live.Update();Assert.True(Field<bool>(live.Hud,"_wanted"));Assert.False(live.Camera.enabled);
        Call(live.Owner,"RebuildShell");live.Update();Assert.False(live.Camera.enabled);
        live.Sticks();Assert.True(live.Camera.enabled);Assert.Equal("loadout",live.Menu.ActiveId);
    }

    [Fact]
    public void Quitting_to_the_title_blanks_the_menu_after_a_short_grace()
    {
        using var live=new Live();
        DsGameData.InGame=false;live.Update();Assert.True(live.Camera.enabled);
        Time.unscaledTime+=1;live.Update();Assert.False(live.Camera.enabled);
        DsGameData.InGame=true;live.Update();Assert.True(live.Camera.enabled);
    }

    [Fact]
    public void Unplugging_and_leaving_the_app_put_everything_away_once()
    {
        using var live=new Live("both");var menu=live.Menu;var camera=live.Camera;
        Call(live.Owner,"OnApplicationPause",true);
        Assert.False(live.Camera.enabled);
        Call(live.Owner,"OnApplicationPause",false);live.Update();
        Assert.True(live.Camera.enabled);
        Call(live.Owner,"Shutdown");
        Assert.Equal(1,menu.Copy.Destroys);Assert.True(camera.Retired);
        Assert.Equal(0,Camera.PreSubscribers);Assert.Equal(0,Camera.PostSubscribers);
        Assert.Equal(0,live.Manager.PauseSubscriptions);
        Assert.False(DirectDisplayPresentation.IsPrivateCamera(camera));
    }

    [Fact]
    public void Health_capture_gives_the_games_own_health_back_when_paused_midway()
    {
        using var live=new Live("bottom");var hud=live.Hud;
        Call(hud,"LateUpdate");var capture=Field<Camera>(hud,"_capture");Assert.True(capture.enabled);
        Call(hud,"BeforeCamera",capture);
        var overlay=Field<Transform>(hud,"_overlayRoot");
        Assert.True(overlay.GetComponent<Renderer>().forceRenderingOff);Assert.Equal(3,hud.NativeTargets[0].layer);
        live.Manager.Pause(true);
        Assert.Equal(5,hud.NativeTargets[0].layer);Assert.False(overlay.GetComponent<Renderer>().forceRenderingOff);
        int captures=hud.Captures;
        Call(hud,"AfterCamera",capture);Call(hud,"BeforeCamera",capture);Call(hud,"LateUpdate");
        Assert.Equal(captures,hud.Captures);Assert.False(capture.enabled);Assert.Empty(Debug.Errors);
    }

    [Fact]
    public void A_replaced_game_manager_ends_the_old_ones_say()
    {
        using var live=new Live();var oldPause=Field<GameManager.PausedEvent>(live.Owner,"_pauseHandler");
        var next=new GameManager{isPaused=true,IsInSceneTransition=true};next.ui.uiState=GlobalEnums.UIState.PAUSED;
        GameManager.SilentInstance=next;live.Update();oldPause(false);
        Assert.False(live.Camera.enabled);Assert.Equal(0,live.Manager.PauseSubscriptions);Assert.Equal(1,next.PauseSubscriptions);
        next.Pause(false);live.Update();int ticks=live.Menu.Ticks;live.Update();Assert.Equal(ticks,live.Menu.Ticks);
        next.Finish();live.Update();Assert.True(live.Menu.Ticks>ticks);
    }
}
