using UnityEngine;
using System.Net;
using System.Net.Sockets;

namespace Soratie {
// Двое в одной Wi-Fi: телефоны сами находят друг друга и передают положение.
public class Net : MonoBehaviour {
    const int Port=47796;
    UdpClient udp;IPEndPoint friend;float seen=-9,next;
    readonly int me=new System.Random().Next();
    GameObject body,car;Vector3 goal;float yaw;bool riding;
    public bool On=>udp!=null;
    public string Status=>!On?"":Time.unscaledTime-seen<3?"Друг в игре":"Ищу друга по Wi-Fi...";
    public void Toggle(){
        if(On){Close();return;}
        try{
            udp=new UdpClient();
            udp.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.ReuseAddress,true);
            udp.Client.Bind(new IPEndPoint(IPAddress.Any,Port));
            udp.EnableBroadcast=true;
        }catch(System.Exception e){Debug.LogWarning(e);Close();}
    }
    void Close(){udp?.Close();udp=null;friend=null;seen=-9;if(body)body.SetActive(false);if(car)car.SetActive(false);}
    void OnDestroy()=>Close();
    GameObject Part(PrimitiveType type,Transform parent,Vector3 pos,Vector3 scale,Color color){
        var g=GameObject.CreatePrimitive(type);Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if(shader){var m=new Material(shader);m.SetColor("_BaseColor",color);g.GetComponent<Renderer>().material=m;}
        return g;
    }
    public void Tick(Vector3 eye,float myYaw,bool inVehicle){
        if(!On)return;
        try{
            if(Time.unscaledTime>=next){
                next=Time.unscaledTime+.07f;
                var ms=new System.IO.MemoryStream();var w=new System.IO.BinaryWriter(ms);
                w.Write(me);w.Write(eye.x);w.Write(eye.y);w.Write(eye.z);w.Write(myYaw);w.Write(inVehicle);
                var data=ms.ToArray();
                var to=Time.unscaledTime-seen<3?friend:new IPEndPoint(IPAddress.Broadcast,Port);
                udp.Send(data,data.Length,to);
            }
            while(udp.Available>0){
                var from=new IPEndPoint(IPAddress.Any,0);
                var r=new System.IO.BinaryReader(new System.IO.MemoryStream(udp.Receive(ref from)));
                if(r.BaseStream.Length!=21||r.ReadInt32()==me)continue;
                goal=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());yaw=r.ReadSingle();riding=r.ReadBoolean();
                friend=from;seen=Time.unscaledTime;
            }
        }catch(SocketException e){Debug.LogWarning(e.Message);}
        Show(Time.unscaledTime-seen<3);
    }
    void Show(bool visible){
        if(!body){
            if(!visible)return;
            body=new GameObject("Friend");
            Part(PrimitiveType.Capsule,body.transform,new Vector3(0,-.85f,0),new Vector3(.5f,.65f,.4f),new Color(.1f,.3f,.8f));
            Part(PrimitiveType.Sphere,body.transform,Vector3.zero,Vector3.one*.34f,new Color(.85f,.65f,.5f));
            car=new GameObject("FriendRide");
            Part(PrimitiveType.Cube,car.transform,new Vector3(0,-.75f,0),new Vector3(1.7f,.8f,3.8f),new Color(.8f,.15f,.1f));
            body.transform.position=goal;
        }
        body.SetActive(visible);car.SetActive(visible&&riding);
        float k=1-Mathf.Exp(-12*Time.unscaledDeltaTime);
        body.transform.position=Vector3.Lerp(body.transform.position,goal,k);
        body.transform.rotation=Quaternion.Slerp(body.transform.rotation,Quaternion.Euler(0,yaw,0),k);
        car.transform.SetPositionAndRotation(body.transform.position,body.transform.rotation);
    }
}
}
