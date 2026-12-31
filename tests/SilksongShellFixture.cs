// Typed native-data/art/construction seams only. Production shell/entry/layout,
// page Build, HUD suppression, slide/action and input bodies are generated intact.
#pragma warning disable CS0649, CS0414
using System.Collections;
using System.Reflection;
using SsShellContracts.Engine;
using Object=SsShellContracts.Engine.Object;
using TmpText=SsShellContracts.Engine.TextMeshProUGUI;
using TmpAlign=SsShellContracts.Engine.TextAlignmentOptions;
namespace SsShellContracts;

internal static class EngineBoundary
{
    internal static readonly List<Coroutine> Coroutines=new();
    internal static int Discovery,Io,Serialization,Probes;
    internal static void DrainBringup()
    {
        // Only Bringup requests are driven; frame-end cleanup remains resident.
        foreach(var c in Coroutines.ToArray())
            if(c.Routine.GetType().Name.Contains("Bringup")){Drain(c.Routine);Coroutines.Remove(c);}
    }
    static void Drain(IEnumerator routine)
    {
        // Advance only the typed engine clock at yielded frame boundaries. The
        // unchanged presentation owns activation/settle/readiness decisions.
        int frames=0;
        while(routine.MoveNext())
        {
            if(++frames>1000) throw new InvalidOperationException("host coroutine did not terminate within the fixture frame budget");
            if(routine.Current is IEnumerator child) Drain(child);
            else Time.realtimeSinceStartup += Time.unscaledDeltaTime;
        }
    }
}
public static class FixtureAccess
{
    public static object Field(object target,string name)
    {
        for(var t=target.GetType();t!=null;t=t.BaseType){var f=t.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);if(f!=null)return f.GetValue(target);}
        throw new MissingFieldException(target.GetType().Name,name);
    }
    public static T Field<T>(object target,string name)=>(T)Field(target,name);
    public static void Set(object target,string name,object value)
    {
        for(var t=target.GetType();t!=null;t=t.BaseType){var f=t.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);if(f!=null){f.SetValue(target,value);return;}}
        throw new MissingFieldException(target.GetType().Name,name);
    }
    public static void Call(object target,string method,params object[] args)
    {
        try{target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public)!.Invoke(target,args);}
        catch(TargetInvocationException e){System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException!).Throw();}
    }
    public static Action<T> Delegate<T>(object target,string method)=>(Action<T>)target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)!.CreateDelegate(typeof(Action<T>),target);
    public static Action Delegate(object target,string method)=>(Action)target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)!.CreateDelegate(typeof(Action),target);
}
public static class DsConfig
{
    public static int Int(string key,int fallback)=>fallback;
    public static bool Bool(string key,bool fallback)=>fallback;
    public static string Str(string key,string fallback)=>fallback;
}
public static class PortSettings
{
    public static bool Enabled=true;
    public static string Health;
    public static string GetString(string key,string fallback=null)=>key=="port.health"?Health??fallback:fallback;
    public static event Action Changed;
    public static bool GetBool(string key,bool fallback)=>key=="dualscreen_enabled"?Enabled:fallback;
}
// Silksong installs its frame host at boot; the fixture models that default.
public static partial class DsFrame{static DsFrame(){Host=SilksongFrameHost.Instance;}}
public static class DsGameData{public static bool InGame=true;public static string IdleReason=>"No save";}
public static partial class DsTouch
{
    public struct Point{public int FingerId;public TouchPhase Phase;public Vector2 Position;public double Time;}
    static bool _ready=true;static int _frame=-1;
    static readonly List<Point> Batch=new();
    public static bool Ready
    {
        get
        {
            // JNI's readiness query consumes the native frame batch even when
            // companion gesture polling is suppressed. Model that I/O boundary.
            if(_frame!=Time.frameCount){_frame=Time.frameCount;Batch.Clear();Batch.AddRange(Events);Events.Clear();}
            return _ready;
        }
        set{_ready=value;_frame=-1;Batch.Clear();}
    }
    public static Vector2 SurfaceSize=new(1240,1080);
    public static long Generation=1;
    public static readonly List<Point> Events=new();
    public static bool Begin(){Ready=true;return true;}public static void Stop(){Ready=false;Events.Clear();Generation++;}
    public static void CollectSecondScreen(List<Point> into){into.Clear();if(Ready)into.AddRange(Batch);}
}
public static partial class DsTheme
{
    public static FontAsset Display=new();public static bool HasFont=false;
    public static void ForgetFont(){}
    public static readonly Sprite EdgeFade=new(){name="edge-fade"};
}
public static partial class DsWidgets
{
    // Native font/art construction boundary. Geometry is production Place/Stretch.
    public static TmpText Label(Transform parent,string name,string text,float size,Color color,TmpAlign alignment=TmpAlign.Left,bool display=false)
    {
        var label=Rect(parent,name).gameObject.AddComponent<TmpText>();label.text=text;label.fontSize=size;label.color=color;return label;
    }
}
// The game's own menu is the boundary: what the owner may ask of its copy, and nothing it draws.
public sealed class FakeCopy : IDsMenuCopy
{
    public int Index{get;private set;}=-1;
    public bool Ready{get;set;}=true;public bool Stale{get;set;}public bool NativeOpen{get;set;}
    public readonly List<int> Opened=new();public int Ticks,Releases,Destroys;
    public int TabAt(Vector2 world)=>world.y>7f?(int)((world.x-DsGameMenu.Place.x+10f)/4f):-1;
    public void Open(int index){Index=index;Opened.Add(index);}
    public void Tick(){Ticks++;}public void Release(){Releases++;}public void Destroy(){Destroys++;}
}
public sealed class DsMenu : DsGameMenu
{
    public static Func<FakeCopy> Create;
    public static int Tries;
    public FakeCopy Copy;public int Cancels,Suspends,Drops,Ticks;
    public readonly List<DsGestureType> Gestures=new();public Vector2 LastLayout,LastWorld;
    public readonly List<(int Before,int Index)> Moves=new();
    public DsMenu(RectTransform root):base(root,new[]{"inventory","loadout","tasks","journal","map"},1<<5|1<<6,-45f,new(520f,192f),0.8f){}
    protected override IDsMenuCopy CreateCopy(){Tries++;Copy=Create==null?new FakeCopy():Create();return Copy;}
    protected override void Opened(int before,int index){Moves.Add((before,index));}
    protected override void TickPage(int index,float dt){Ticks++;}
    protected override void PageGesture(int index,DsGesture g,Vector2 layout,Vector2 world){Gestures.Add(g.Type);LastLayout=layout;LastWorld=world;}
    protected override void CancelPage(){Cancels++;}
    protected override void SuspendPage(){Suspends++;}
    protected override void DropPages(){Drops++;}
}
public partial class DsMapView
{
    Camera _rooms,_decor,_srcRooms,_srcDecor;bool _visible,_contentDark;float _settleUntil;
    Transform _compass;
    string _lastScene;
    Vector3 _worldCentreLocal;public Vector3 NextWorldCentre;Vector3 WorldCentreLocal()=>NextWorldCentre;
    bool _zoneBoundsOk,_describedRig;
    int _lastDropped;
    MapNextAreaDisplay[] _arrows;
    GameMap _map=new();bool GameMapShowing;public int ArrowHides,Polls,Drives;
    RenderTexture _rt=new();
    public RenderTexture Texture=>_rt;public Vector2 PanState=>_pan;
    public bool HasAnyMap=true;
    public GlobalEnums.MapZone CurrentZone=>GlobalEnums.MapZone.NONE;public string ZoneName=>"";
    readonly Transform _parent;
    public DsMapView(Transform parent){_parent=parent;}
    public void Build(int w,int h)
    {
        Texture.width=w;Texture.height=h;
        var rig=new GameObject("map-art-boundary");rig.transform.SetParent(_parent);
        _rooms=rig.AddComponent<Camera>();_decor=rig.AddComponent<Camera>();
        SetVisible(false);
    }
    public bool Poll(){Polls++;return true;}public bool Drive(){Drives++;return true;}
    void HideNextAreaArrows(){ArrowHides++;}
    public void RefreshMarkers(){}
    public bool TryToMapLocal(Vector2 uv,out Vector2 local){local=uv;return true;}
    public bool TryToViewport(Vector2 local,out Vector2 uv){uv=local;return true;}
}
public class GameMap:Component{}
public class MapNextAreaDisplay:Component{}
public class CameraRenderToMesh:Component{}
public class HUDCamera:Component{public GameObject GameplayChild;}
public class GameCameras
{
    public static GameCameras instance=new();public Camera hudCamera,mainCamera;public bool IsHudVisible=true;
}
public static class HudGlobalHide{public static bool IsHidden=false;}
public class ToolItem{}
public class SilkSpool:Component{}
public class BindOrbHudFrame:Component{}
public class BlueHealth:Component{}
public class ToolHudIcon:Component{public ToolItem CurrentTool;}
public class PlayMakerFSM:Component
{
    public string FsmName="health_display";
    public FsmVariables FsmVariables=new();
}
public class FsmVariables
{
    public FsmInt Number=new();
    public FsmInt FindFsmInt(string name)=>name=="Health Number"?Number:null;
}
public class FsmInt{public int Value;}
public class PlayerData{public static PlayerData instance=new();public int CurrentMaxHealth=5;}
public class JitterSelf:Component
{
    bool isActive;
    Vector3 initialPosition;
    Transform overrideTransform;
    public void SetOrigin(Vector3 value){isActive=true;initialPosition=value;overrideTransform=transform;}
}
public class GameManager
{
    public delegate void GameStateEvent(GlobalEnums.GameState state);public delegate void PausedEvent(bool paused);public delegate void EnterSceneEvent();
    public static GameManager SilentInstance;
    public static GameManager instance=>SilentInstance;
    public GameMap gameMap;public string sceneName;
    public bool IsInSceneTransition,isPaused;public UIManager ui=new();
    public event GameStateEvent GameStateChange;public event PausedEvent GamePausedChange;
    public event Action UnloadingLevel;public event EnterSceneEvent OnFinishedEnteringScene;
    public int Subscribers=0;
    public void Pause(bool value){isPaused=value;ui.uiState=value?GlobalEnums.UIState.PAUSED:GlobalEnums.UIState.PLAYING;GamePausedChange?.Invoke(value);}
    public void Boundary(){GameStateChange?.Invoke(GlobalEnums.GameState.LOADING);}
    public void Enter(){GameStateChange?.Invoke(GlobalEnums.GameState.ENTERING_LEVEL);}
    public void Unload(){UnloadingLevel?.Invoke();}
    public void Finish(){IsInSceneTransition=false;OnFinishedEnteringScene?.Invoke();}
    public int PauseSubscriptions=>GamePausedChange?.GetInvocationList().Length??0;
}
public class UIManager{public GlobalEnums.UIState uiState=GlobalEnums.UIState.PLAYING;public string VisibleNativeMenu="Pause";}
public partial class DsHudView : IDsHeaderHud
{
    readonly DsHudRenderScope<GameObject> _scope=new(go=>go!=null,go=>go.layer,(go,v)=>go.layer=v);
    readonly DsHudRenderScope<GameObject> _canvasScope=new(go=>go!=null,go=>go.layer,(go,v)=>go.layer=v);
    readonly DsHudSuppressionScope<Renderer> _overlayRendererScope=new(r=>r!=null,r=>r.forceRenderingOff,(r,v)=>r.forceRenderingOff=v);
    readonly DsHudSuppressionScope<CanvasRenderer> _overlayCanvasScope=new(r=>r!=null,r=>r.cull,(r,v)=>r.cull=v);
    readonly List<Renderer> _overlayRenderers=new(),_renderers=new(),_scratch=new();
    readonly List<CanvasRenderer> _overlayCanvasRenderers=new();
    readonly List<Transform> _roots=new();
    readonly List<PlayMakerFSM> _healthFsms=new();
    readonly List<BlueHealth> _blueHealth=new();
    readonly List<ToolHudIcon> _toolIcons=new();
    readonly List<Canvas> _toolCanvases=new();
    readonly List<Graphic> _toolGraphics=new();
    readonly List<GameObject> _canvasTargets=new();
    readonly List<Vector3> _maskPositions=new();
    Transform _health,_tools,_barParent,_capRAnchor;
    SilkSpool _spool;
    BindOrbHudFrame _bindFrame;
    Matrix4x4 _worldToFrame;
    Bounds _bounds;
    int _activeTools,_activeToolCanvases;
    float _zoom=1,_scale=1,_maskPixelPitch,_rowSplitPx,_healthEndPx,_toolSplitPx,_maskCentrePx,_toolOffsetPx;
    static readonly FieldInfo JitterActive=typeof(JitterSelf).GetField("isActive",BindingFlags.Instance|BindingFlags.NonPublic);
    static readonly FieldInfo JitterOrigin=typeof(JitterSelf).GetField("initialPosition",BindingFlags.Instance|BindingFlags.NonPublic);
    static readonly FieldInfo JitterTransform=typeof(JitterSelf).GetField("overrideTransform",BindingFlags.Instance|BindingFlags.NonPublic);
    Transform _overlayRoot;
    Camera _capture,_scopedCamera;RenderTexture _texture;RawImage _image,_silkImage,_toolsImage;TmpText _fallback;
    GameCameras _gameCameras;Transform _hudRoot;Coroutine _canvasCleanup;
    int _capturedFrame=-1,_savedMask,_canvasFrame=-1,_hiddenFrame=-1;
    bool _wanted,_stopped,_failed,_presented,_submitted;
    const float ToolGapPitches=28f/55f,HealthMargin=.35f,ToolMargin=.85f;
    static bool ShowTop=>DsGameMenu.HealthPlace.OnTop();
    float _waitingSince;string _waitingReason;
    public readonly List<GameObject> NativeTargets=new();
    public int Binds,Captures,CanvasRestores;
    public void Build(RectTransform host,float width,float height,float scale)
    {
        // HUD camera/art construction boundary; actual admission, visibility,
        // scopes, before/after render, stop/disable and late-update execute intact.
        _image=DsWidgets.Rect(host,"hud-photo-boundary").gameObject.AddComponent<RawImage>();
        _texture=new(){width=(int)width,height=(int)height};_image.texture=_texture;
        _capture=new GameObject("hud-camera-boundary").AddComponent<Camera>();_capture.transform.SetParent(host);
        _hudRoot=new GameObject("native-hud-boundary").transform;
        _gameCameras=GameCameras.instance;
        var native=new GameObject("native-health"){layer=5};
        native.AddComponent<Renderer>(); native.transform.SetParent(_hudRoot);
        NativeTargets.Add(native);_health=native.transform;_roots.Add(_health);
        for(int i=1;i<=2;i++)
        {
            var mask=new GameObject("mask"+i){layer=5};mask.transform.SetParent(_health);mask.transform.position=new Vector3(i-1,0,0);
            mask.AddComponent<PlayMakerFSM>().FsmVariables.Number.Value=i;
            mask.AddComponent<SpriteRenderer>().sprite=new Sprite();
        }
        _tools=new GameObject("tools").transform;_tools.SetParent(_hudRoot);_roots.Add(_tools);
        _spool=new GameObject("spool").AddComponent<SilkSpool>();_spool.transform.SetParent(_hudRoot);_roots.Add(_spool.transform);
        _bindFrame=_spool.gameObject.AddComponent<BindOrbHudFrame>();_spool.gameObject.AddComponent<SpriteRenderer>().sprite=new Sprite();
        _capRAnchor=new GameObject("cap").transform;_capRAnchor.SetParent(_spool.transform);_capRAnchor.position=new Vector3(2,-1,0);
        _barParent=_spool.transform;
        _overlayRoot=new GameObject("captured-backdrop-boundary").transform;
        _overlayRoot.gameObject.AddComponent<Renderer>();_overlayRoot.gameObject.AddComponent<CanvasRenderer>();
    }
    IEnumerator RestoreCanvasAtFrameEnd(){yield break;}
    bool TryBind(){Binds++;return true;}
    void Waiting(string reason){}
    string CanvasState()=>"modeled canvas boundary";
    void Diagnostic(){}
    static float HudPad=>6;
    static float ToolGap=>28;
    readonly List<GameObject> _targets=new();
    bool FrameCamera(){Captures++;return FrameCameraBody();}
    void ApplySplit(){}
}
