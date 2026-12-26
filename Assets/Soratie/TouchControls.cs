using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections.Generic;

namespace Soratie {
// Сенсор изображает клавиатуру и мышь, поэтому остальной код игры не меняется.
public class TouchControls : MonoBehaviour {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot(){
        if(!Application.isMobilePlatform)return;
        var go=new GameObject("TouchControls");DontDestroyOnLoad(go);go.AddComponent<TouchControls>();
    }
    Keyboard kb;Mouse mouse;
    readonly Dictionary<int,int> fingers=new Dictionary<int,int>(); // палец -> кнопка, -1 стик, -2 обзор
    readonly Dictionary<int,Vector2> starts=new Dictionary<int,Vector2>();
    bool more;Vector2 pointer,stick;

    static readonly string[] names={"E","F","ЛКМ","ПКМ","I","Пробел","Shift","Esc","L","M","...",
        "R","C","V","G","Tab","Enter","+","-","1","2","3","4","J","H","T","Z","O"};
    static readonly Key[] keys={Key.E,Key.F,Key.None,Key.None,Key.I,Key.Space,Key.LeftShift,Key.Escape,Key.L,Key.M,Key.None,
        Key.R,Key.C,Key.V,Key.G,Key.Tab,Key.Enter,Key.None,Key.None,Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4,Key.J,Key.H,Key.T,Key.Z,Key.O};
    const int Main=11;

    void Awake(){
        kb=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
        Screen.orientation=ScreenOrientation.LandscapeLeft;
    }
    float U=>Screen.height/9f;
    // координаты: начало внизу слева
    Rect Area(int i){
        float u=U,w=Screen.width;
        if(i<Main){
            if(i>=7)return new Rect(w-(11-i)*u*1.15f,Screen.height-u*1.1f,u,u);
            int col=i%3,row=i/3;
            return new Rect(w-(col+1)*u*1.45f,u*.3f+row*u*1.4f,u*1.3f,u*1.25f);
        }
        int n=i-Main;
        return new Rect(w*.22f+(n%6)*u*1.3f,Screen.height-u*(2.4f+n/6*1.15f),u*1.2f,u);
    }
    int Hit(Vector2 p){
        for(int i=0;i<(more?names.Length:Main);i++)if(Area(i).Contains(p))return i;
        return -3;
    }
    void Update(){
        var screen=Touchscreen.current;
        if(screen==null)return;
        var state=new KeyboardState();
        var down=new HashSet<int>();var alive=new HashSet<int>();
        Vector2 look=Vector2.zero;stick=Vector2.zero;
        foreach(var t in screen.touches){
            if(!t.press.isPressed&&!t.press.wasPressedThisFrame)continue;
            int id=t.touchId.ReadValue();Vector2 p=t.position.ReadValue();alive.Add(id);
            if(!fingers.TryGetValue(id,out int role)){
                role=Hit(p);
                if(role==-3)role=p.x<Screen.width*.35f?-1:-2;
                else if(role==10)more=!more;
                fingers[id]=role;starts[id]=p;
            }
            if(role==-1){
                stick=Vector2.ClampMagnitude((p-starts[id])/U,1);
            }else if(role==-2){
                look+=t.delta.ReadValue();pointer=p;
            }else down.Add(role);
        }
        foreach(var id in new List<int>(fingers.Keys))if(!alive.Contains(id)){fingers.Remove(id);starts.Remove(id);}
        foreach(int i in down)if(keys[i]!=Key.None)state.Set(keys[i],true);
        if(stick.y>.35f)state.Set(Key.W,true);
        if(stick.y<-.35f)state.Set(Key.S,true);
        if(stick.x<-.35f)state.Set(Key.A,true);
        if(stick.x>.35f)state.Set(Key.D,true);
        var m=new MouseState{position=pointer,delta=look*(1080f/Screen.height),
            scroll=new Vector2(0,down.Contains(17)?1:down.Contains(18)?-1:0)};
        m=m.WithButton(MouseButton.Left,down.Contains(2)).WithButton(MouseButton.Right,down.Contains(3));
        InputSystem.QueueStateEvent(kb,state);
        InputSystem.QueueStateEvent(mouse,m);
        kb.MakeCurrent();mouse.MakeCurrent();
    }
    void OnGUI(){
        GUI.depth=-100;
        var style=new GUIStyle(GUI.skin.box){fontSize=(int)(U*.32f),alignment=TextAnchor.MiddleCenter};
        for(int i=0;i<(more?names.Length:Main);i++){
            var r=Area(i);r.y=Screen.height-r.yMax;
            GUI.Box(r,names[i],style);
        }
    }
}
}
