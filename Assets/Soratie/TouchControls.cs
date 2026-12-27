using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

namespace Soratie {
public partial class Game {
    // 0 пешком, 1 машина, 2 трактор, 3 лодка, 4 меню
    public int TouchMode=>paused||mapOpen||listOpen||atAlbum?4:driving?1:onTractor?2:boating?3:0;
    float baseScale=-1,baseShadow;
    public static bool Lite;
    public float TouchSteer;
    public float WheelShown=>onTractor?fieldSteer:steer;
    public void MobileTune(bool fast){
        Lite=fast;
        var urp=UniversalRenderPipeline.asset;
        if(urp){
            if(baseScale<0){baseScale=urp.renderScale;baseShadow=urp.shadowDistance;}
            urp.renderScale=fast?.55f:baseScale*.85f;urp.shadowDistance=fast?0:baseShadow;
            urp.msaaSampleCount=1;urp.maxAdditionalLightsCount=fast?1:4;urp.supportsHDR=!fast;
        }
        reflectEvery=fast?30:8;QualitySettings.lodBias=fast?.7f:1f;
        mirrorMode=0;QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
    }
}
// Сенсор изображает клавиатуру и мышь, поэтому остальной код игры не меняется.
public class TouchControls : MonoBehaviour {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot(){
        if(!Application.isMobilePlatform)return;
        var go=new GameObject("TouchControls");DontDestroyOnLoad(go);go.AddComponent<TouchControls>();
    }
    struct Btn{
        public string text;public Key key;public int mouse,scroll;public Rect r;
        public Btn(string t,Key k,float x,float y,float w=1.5f,float h=1.2f,int m=0,int s=0){text=t;key=k;r=new Rect(x,y,w,h);mouse=m;scroll=s;}
    }
    // x<0 отсчитывается от правого края, y от низа; единица = 1/9 высоты экрана
    static readonly Btn[][] layouts={
        new[]{ new Btn("Взять",Key.E,-1.8f,.3f,1.6f,1.6f), new Btn("Клик",Key.None,-3.5f,.3f,1.5f,1.5f,1),
            new Btn("Положить",Key.None,-5.2f,.3f,1.5f,1.2f,2), new Btn("Инстр.",Key.R,-1.8f,2.1f),
            new Btn("Сесть",Key.F,-3.5f,2.1f), new Btn("Прыжок",Key.Space,-1.8f,3.5f), new Btn("Бег",Key.LeftShift,-3.5f,3.5f),
            new Btn("Туалет",Key.P,-5.2f,1.8f), new Btn("Пить",Key.X,-5.2f,3.2f), new Btn("Есть",Key.Q,-5.2f,4.6f) },
        new[]{ new Btn("ГАЗ",Key.W,-2.1f,.3f,1.9f,2.8f), new Btn("ТОРМОЗ\nНАЗАД",Key.S,-4.2f,.3f,1.9f,2f),
            new Btn("Завести",Key.I,-1.8f,3.4f), new Btn("Ручник",Key.Space,-3.5f,3.4f), new Btn("Выйти",Key.F,-1.8f,4.8f),
            new Btn("Клик",Key.None,-3.5f,4.8f,1.5f,1.2f,1), new Btn("Сигнал",Key.H,.3f,4.9f) },
        new[]{ new Btn("ГАЗ",Key.W,-2.1f,.3f,1.9f,2.8f), new Btn("НАЗАД",Key.S,-4.2f,.3f,1.9f,2f),
            new Btn("Завести",Key.I,-1.8f,3.4f), new Btn("Тормоз",Key.Space,-3.5f,3.4f), new Btn("Выйти",Key.F,-1.8f,4.8f),
            new Btn("Скорость",Key.LeftShift,-3.5f,4.8f), new Btn("Лебёдка",Key.J,.3f,4.9f), new Btn("Фары",Key.L,2f,4.9f) },
        new[]{ new Btn("ВПЕРЁД",Key.W,-2.1f,.3f,1.9f,2.8f), new Btn("НАЗАД",Key.S,-4.2f,.3f,1.9f,2f),
            new Btn("◄",Key.A,.3f,.4f,2.1f,2.1f), new Btn("►",Key.D,2.6f,.4f,2.1f,2.1f),
            new Btn("Мотор",Key.I,-1.8f,3.4f), new Btn("E",Key.E,-3.5f,3.4f), new Btn("F",Key.F,-1.8f,4.8f) },
        new[]{ new Btn("Закрыть",Key.Escape,-1.8f,.3f), new Btn("Ввод",Key.Enter,-3.5f,.3f),
            new Btn("+",Key.None,-1.8f,1.8f,1.5f,1.2f,0,1), new Btn("−",Key.None,-3.5f,1.8f,1.5f,1.2f,0,-1),
            new Btn("Кнопки\nбольше",Key.None,.3f,.3f,2f,1.2f), new Btn("Кнопки\nменьше",Key.None,2.5f,.3f,2f,1.2f),
            new Btn("Графика",Key.None,4.7f,.3f,2f,1.2f), new Btn("Онлайн\nвкл/выкл",Key.None,6.9f,.3f,2.2f,1.2f) }
    };
    static readonly Btn[] top={ new Btn("Меню",Key.Escape,-1.6f,-1.1f,1.4f,.9f), new Btn("Карта",Key.M,-3.1f,-1.1f,1.4f,.9f),
        new Btn("Помощь",Key.L,-4.6f,-1.1f,1.4f,.9f), new Btn("Записи",Key.Tab,-6.1f,-1.1f,1.4f,.9f) };

    Keyboard kb;Mouse mouse;Game game;
    readonly Dictionary<int,int> fingers=new Dictionary<int,int>(); // -1 стик, -2 обзор, иначе кнопка
    readonly HashSet<int> down=new HashSet<int>();
    int mode,stickFinger=-1;Vector2 pointer,origin,stick;Texture2D disc,ring;
    float turn,lastAngle;
    Vector2 Hub=>new Vector2(U*2.6f,U*2.5f);
    float size,frame=.02f;bool fast;Net net;

    void Awake(){
        net=gameObject.AddComponent<Net>();
        size=PlayerPrefs.GetFloat("touchSize",1.2f);fast=PlayerPrefs.GetInt("touchFast",1)==1;
        kb=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
        Screen.orientation=ScreenOrientation.LandscapeLeft;
        disc=new Texture2D(64,64);
        for(int x=0;x<64;x++)for(int y=0;y<64;y++)
            disc.SetPixel(x,y,new Color(1,1,1,Vector2.Distance(new Vector2(x,y),new Vector2(32,32))<31?1:0));
        disc.Apply();
        ring=new Texture2D(256,256);
        for(int x=0;x<256;x++)for(int y=0;y<256;y++){
            var v=new Vector2(x-128,y-128);float d=v.magnitude;
            bool on=d<127&&d>103||d<34||d<=103&&(Mathf.Abs(v.y)<11||v.y<0&&Mathf.Abs(v.x)<11);
            ring.SetPixel(x,y,on?new Color(.08f,.08f,.08f,.85f):Color.clear);
        }
        ring.Apply();
    }
    float U=>Screen.height/9f*size;
    void Press(string t){
        if(t.StartsWith("Онлайн"))net.Toggle();
        else if(t=="Графика"){fast=!fast;PlayerPrefs.SetInt("touchFast",fast?1:0);game.MobileTune(fast);}
        else if(t.StartsWith("Кнопки")){size=Mathf.Clamp(size+(t.EndsWith("больше")?.05f:-.05f),1f,1.35f);PlayerPrefs.SetFloat("touchSize",size);}
    }
    int Count=>layouts[mode].Length+(mode<4?top.Length:0);
    Btn Get(int i)=>i<layouts[mode].Length?layouts[mode][i]:top[i-layouts[mode].Length];
    Rect Area(Btn b){
        float u=U;
        return new Rect(b.r.x<0?Screen.width+b.r.x*u:b.r.x*u,b.r.y<0?Screen.height+b.r.y*u:b.r.y*u,b.r.width*u,b.r.height*u);
    }
    void Update(){
        if(!game){game=FindAnyObjectByType<Game>();if(!game)return;game.MobileTune(fast);}
        frame=Mathf.Lerp(frame,Time.unscaledDeltaTime,.05f);
        if(Application.targetFrameRate!=60)Application.targetFrameRate=60;
        var view=Camera.main;
        if(view)net.Tick(view.transform.position,view.transform.eulerAngles.y,game.TouchMode==1||game.TouchMode==2);
        var screen=Touchscreen.current;
        if(screen==null)return;
        int now=game.TouchMode;
        if(now!=mode){mode=now;fingers.Clear();down.Clear();stickFinger=-1;}
        var state=new KeyboardState();
        var alive=new HashSet<int>();down.Clear();
        Vector2 look=Vector2.zero;stick=Vector2.zero;bool menuTouch=false,holding=false;int stickNow=-1;
        bool car=mode==1||mode==2;
        foreach(var t in screen.touches){
            if(!t.press.isPressed&&!t.press.wasPressedThisFrame)continue;
            int id=t.touchId.ReadValue();Vector2 p=t.position.ReadValue();alive.Add(id);
            if(!fingers.TryGetValue(id,out int role)){
                role=-2;
                for(int i=0;i<Count;i++)if(Area(Get(i)).Contains(p)){role=i;break;}
                if(role==-2&&car&&Vector2.Distance(p,Hub)<U*2.2f){role=-3;lastAngle=Angle(p);}
                if(role==-2&&mode==0&&stickFinger<0&&p.x<Screen.width*.4f){role=-1;origin=p;stickFinger=id;}
                fingers[id]=role;
                if(role>=0)Press(Get(role).text);
            }
            if(role==-3){
                float a=Angle(p);turn=Mathf.Clamp(turn-Mathf.DeltaAngle(lastAngle,a),-135,135);lastAngle=a;holding=true;
            }
            else if(role==-1){stickNow=id;stick=Vector2.ClampMagnitude((p-origin)/U,1);}
            else if(role==-2){look+=t.delta.ReadValue();pointer=p;menuTouch=mode==4;}
            else down.Add(role);
        }
        stickFinger=stickNow;
        if(!holding||!car)turn=car?Mathf.MoveTowards(turn,0,400*Time.unscaledDeltaTime):0;
        game.TouchSteer=turn/135f;
        foreach(var id in new List<int>(fingers.Keys))if(!alive.Contains(id))fingers.Remove(id);
        bool left=menuTouch,right=false;int wheel=0;
        foreach(int i in down){
            var b=Get(i);
            if(b.key!=Key.None)state.Set(b.key,true);
            left|=b.mouse==1;right|=b.mouse==2;wheel+=b.scroll;
        }
        if(stick.y>.3f)state.Set(Key.W,true);
        if(stick.y<-.3f)state.Set(Key.S,true);
        if(stick.x<-.3f)state.Set(Key.A,true);
        if(stick.x>.3f)state.Set(Key.D,true);
        var m=new MouseState{position=pointer,delta=look*(700f/Screen.height),scroll=new Vector2(0,wheel)};
        m=m.WithButton(MouseButton.Left,left).WithButton(MouseButton.Right,right);
        InputSystem.QueueStateEvent(kb,state);
        InputSystem.QueueStateEvent(mouse,m);
        kb.MakeCurrent();mouse.MakeCurrent();
    }
    float Angle(Vector2 p)=>Mathf.Atan2(p.y-Hub.y,p.x-Hub.x)*Mathf.Rad2Deg;
    void Circle(Vector2 c,float size,float alpha){
        GUI.color=new Color(1,1,1,alpha);
        GUI.DrawTexture(new Rect(c.x-size/2,Screen.height-c.y-size/2,size,size),disc);
        GUI.color=Color.white;
    }
    void OnGUI(){
        if(!game)return;
        GUI.depth=-100;
        var style=new GUIStyle(GUI.skin.box){fontSize=(int)(U*.3f),alignment=TextAnchor.MiddleCenter};
        for(int i=0;i<Count;i++){
            var b=Get(i);var r=Area(b);r.y=Screen.height-r.yMax;
            GUI.color=down.Contains(i)?Color.yellow:Color.white;
            GUI.Box(r,b.text,style);
        }
        GUI.color=Color.white;
        GUI.Label(new Rect(Screen.width*.4f,4,U*9,U*.5f),"FPS "+Mathf.RoundToInt(1f/frame)+(fast?"  быстро  ":"  красиво  ")+net.Status,new GUIStyle(GUI.skin.label){fontSize=(int)(U*.28f)});
        if(mode==1||mode==2){
            var h=new Vector2(Hub.x,Screen.height-Hub.y);var old=GUI.matrix;
            GUIUtility.RotateAroundPivot(game.WheelShown*135f,h);
            GUI.DrawTexture(new Rect(h.x-U*1.9f,h.y-U*1.9f,U*3.8f,U*3.8f),ring);
            GUI.matrix=old;
        }
        if(mode==0){
            var c=stickFinger>=0?origin:new Vector2(U*2.2f,U*2.2f);
            Circle(c,U*2.4f,.2f);Circle(c+stick*U*.8f,U*1.1f,.55f);
        }
    }
}
}
