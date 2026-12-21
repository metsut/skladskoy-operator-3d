using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Depot {
public enum Kind { Terminal, Pallet, Cell, Desk, Gate, Handle, Ground }
public class Target {
    public Kind kind;
    public int i;
    public Vector3 point;
    public Renderer stripe;
    public Material original;
    public TextMesh info;
}
public class Warehouse : MonoBehaviour {
    public GameObject shelf,full,box,lamp,trolley;
    public Material concrete,wood,roof,steel;
    public Font font;
    public Shader labels;
    public CharacterController actor;
    public Camera eye;
    public readonly List<Target> targets=new List<Target>();
    public Transform cart,hand;
    public Vector3 spawn;
    public Material focus;
    public bool Pushing=>s.cart;
    public bool Carrying=>game.Hand!=null;
    public Target grip;
    public BoxCollider body;
    public static readonly Vector3 CartHalf=new Vector3(.36f,.51f,.60f);

    public const float Reach=.932f;
    public Vector3 Stand=>cart.position-cart.forward*Reach;
    public static Vector3 Ground(Unit u)=>new Vector3(u.x,.2f,u.z);
    public void Park(){
        s.parked=true;s.cartX=cart.position.x;s.cartZ=cart.position.z;s.cartYaw=cart.eulerAngles.y;
        body.enabled=true;
        Physics.SyncTransforms();
    }
    public void Follow(){
        var t=actor.transform;
        var p=t.position+t.forward*Reach;p.y=0;
        cart.SetPositionAndRotation(p,t.rotation);
    }
    void LateUpdate(){if(ink && ink.mainTexture!=font.material.mainTexture)ink.mainTexture=font.material.mainTexture;}
    readonly Dictionary<string,Material> colors=new Dictionary<string,Material>();
    readonly List<GameObject> moving=new List<GameObject>();
    Material ink;
    Shift game;
    Mission m=>game.m;
    Snapshot s=>game.s;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    Material Paint(string hex){
        if(!colors.ContainsKey(hex)){
            var mat=new Material(steel);
            ColorUtility.TryParseHtmlString("#"+hex,out Color color);
            mat.mainTexture=null;mat.color=color;mat.SetFloat("_Metallic",.08f);mat.SetFloat("_Smoothness",.27f);
            colors[hex]=mat;
        }
        return colors[hex];
    }
    GameObject Block(string name,Vector3 p,Vector3 size,Material mat,bool solid=false,Transform parent=null){
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name=name;g.transform.SetParent(parent?parent:transform,false);
        g.transform.localPosition=p;g.transform.localScale=size;
        g.GetComponent<BoxCollider>().enabled=solid;
        g.GetComponent<Renderer>().sharedMaterial=mat;
        return g;
    }
    GameObject Copy(GameObject template,Vector3 pos,float scale=1,Transform parent=null){
        var g=Instantiate(template,parent?parent:transform,false);
        g.transform.localPosition=pos;
        g.transform.localScale*=scale;
        g.SetActive(true);
        return g;
    }
    TextMesh Print(string value,Vector3 pos,float height,Transform parent=null){
        var t=new GameObject("Маркировка").AddComponent<TextMesh>();
        t.transform.SetParent(parent?parent:transform,false);
        t.transform.localPosition=pos;
        t.font=font;t.fontSize=64;t.characterSize=height*10/64;
        t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;
        t.fontStyle=FontStyle.Bold;t.text=value;
        t.GetComponent<Renderer>().sharedMaterial=ink;
        t.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        return t;
    }
    void Sign(string value,Vector3 p,float w,string col,float h=.46f){
        Block(value,p,V(w,h,.07f),Paint(col));
        Print(value,p-Vector3.forward*.042f,h*.55f);
        if(value.StartsWith("УПАКОВКА")||value.StartsWith("СТОЛ")||value.StartsWith("КОМПЛЕКТАЦИЯ"))
            Print(value,p+Vector3.forward*.042f,h*.55f).transform.localRotation=Quaternion.Euler(0,180,0);
    }
    void Add(Kind kind,int i,Vector3 p,string text,float width,string hex){
        Block(text,p,V(width,.26f,.04f),Paint("202930"));
        var stripe=Block("Индикатор",p+V(0,-.139f,-.005f),V(width,.044f,.05f),Paint(hex)).GetComponent<Renderer>();
        targets.Add(new Target{kind=kind,i=i,point=p,stripe=stripe,original=stripe.sharedMaterial,info=Print(text,p-V(0,0,.026f),kind==Kind.Pallet?.119f:.138f)});
    }
    void Obstacle(Vector3 p,Vector3 size){
        var col=gameObject.AddComponent<BoxCollider>();col.center=p;col.size=size;
    }
    void Door(float x,float z,string text,string col){
        Block("Ворота",V(x,1.8f,z),V(3.12f,3.6f,.12f),Paint("515B61"));
        for(int i=0;i<16;i++)Block("Секция",V(x,.12f+i*.21f,z-.08f),V(3,.19f,.065f),Paint("899196"));
        foreach(int side in new[]{-1,1}){
            Block("Отбойник",V(x+side*1.52f,.52f,z-.18f),V(.14f,1.04f,.14f),Paint("F3B643"));
            for(int j=0;j<3;j++)Block("Полоса",V(x+side*1.52f,.22f+j*.29f,z-.18f),V(.145f,.12f,.15f),Paint("242B30"));
        }
        Sign(text,V(x,3.73f,z-.14f),3.22f,col);
    }
    void Rack(int r,float x,float z){
        Copy(shelf,V(x,.04f,z));
        Obstacle(V(x,1.97f,z),V(4.46f,3.94f,1.26f));
        Sign(((char)('A'+r))+"   /   "+(r%3==2?"БЫТОВАЯ ХИМИЯ":"ПРОДУКТЫ   +   НАПИТКИ"),V(x,3.76f,z-.69f),4.4f,r%3==2?"784838":"344F54",.4f);
        for(int j=0;j<6 && r*6+j<m.bins.Length;j++){
            int c=r*6+j;
            Add(Kind.Cell,c,V(x+(j%3-1)*1.46f,1.165f+(j/3)*1.29f,z-.68f),m.bins[c].address,1.34f,"81AF82");
        }
        for(int k=0;k<8;k++)Copy(box,V(x-1.8f+k*.51f,2.87f,z),1.12f);
    }
    public void Build(Shift state){
        game=state;
        ink=new Material(labels);ink.mainTexture=font.material.mainTexture;
        focus=Paint("8DFF58");focus.EnableKeyword("_EMISSION");focus.SetColor("_EmissionColor",new Color(.25f,.9f,.07f));
        float w=m.width/2f,d=m.depth/2f;
        var floor=Instantiate(concrete);floor.mainTextureScale=new Vector2(w*.33f,d*.33f);
        var wall=Instantiate(wood);wall.mainTextureScale=new Vector2(w*.35f,2);
        Block("Бетон",V(0,-.1f,0),V(w*2,.2f,d*2),floor,true);
        Block("Потолок",V(0,7.36f,0),V(w*2,.2f,d*2),roof);
        foreach(int side in new[]{1,-1}){
            Block("Стена",V(side*(w+.1f),3.65f,0),V(.2f,7.3f,d*2),wall,true);
            Block("Стена",V(0,3.65f,side*(d+.1f)),V(w*2,7.3f,.2f),wall,true);
            Block("Цоколь",V(side*(w-.02f),.38f,0),V(.05f,.76f,d*2),Paint("424B4D"));
            Block("Цоколь",V(0,.38f,side*(d-.02f)),V(w*2,.76f,.05f),Paint("424B4D"));
        }
        var beams=Paint("384046");
        for(float z=d-1;z>-d;z-=4.6f){
            Block("Балка",V(0,6.99f,z),V(2*w,.34f,.18f),beams);
            foreach(int side in new[]{1,-1})Block("Опора",V((w-.08f)*side,3.5f,z),V(.15f,7,.2f),beams);
            for(float x=-w+2.35f;x<w;x+=5){
                Copy(lamp,V(x,6.65f,z),.85f);
            }
        }
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.78f,.81f,.86f);
        RenderSettings.ambientEquatorColor=new Color(.58f,.60f,.62f);
        RenderSettings.ambientGroundColor=new Color(.34f,.31f,.29f);
        var sun=new GameObject("Рассеянный свет").AddComponent<Light>();
        sun.type=LightType.Directional;sun.intensity=1.09f;sun.color=new Color(1,.95f,.86f);
        sun.transform.rotation=Quaternion.Euler(54,-32,0);sun.shadows=LightShadows.Soft;sun.shadowStrength=.6f;
        foreach(var r in GetComponentsInChildren<Renderer>())if(r.name=="Потолок"||r.name=="Стена"||r.name=="Балка")r.shadowCastingMode=ShadowCastingMode.Off;
        float tx=m.bins.Length==0?-3.75f:-w+2;
        Door(tx+.5f,d-.16f,"ПРИЁМКА","36634F");
        float tz=d-1.18f;
        Block("Терминал",V(tx,.59f,tz),V(.76f,1.18f,.55f),beams,true);
        Block("Дисплей",V(tx,1.42f,tz),V(1,.63f,.14f),Paint("1B2628"));
        Sign("НАКЛАДНАЯ",V(tx,1.43f,tz-.11f),.96f,"30634F",.255f);
        Add(Kind.Terminal,0,V(tx,1.03f,tz-.31f),"ТЕРМИНАЛ",1,"69C781");
        spawn=V(tx,.035f,tz-(m.bins.Length==0?4.7f:5.25f));
        for(int i=0;i<m.lots.Length;i++){
            int cols=m.bins.Length==0?5:3;
            float x=tx+(m.bins.Length==0?1.64f:1.55f)+(i%cols)*(m.bins.Length==0?1.43f:1.38f);
            float z=tz-(i/cols)*3.25f;
            Obstacle(V(x,.52f,z),V(1.16f,1.04f,.98f));
            for(int k=-1;k<=1;k++)Block("Полоз",V(x+k*.46f,.07f,z),V(.12f,.14f,1),Paint("916540"));
            for(int k=-2;k<=2;k++)Block("Паллет",V(x,.15f,z+k*.205f),V(1.2f,.07f,.18f),Paint("BD9261"));
            Add(Kind.Pallet,i,V(x,.164f,z-.56f),m.lots[i].id,1.21f,"E7AD3E");
        }
        float rx=m.id==0?-.65f:m.id==4?-4f:-2.3f;
        int n=(m.bins.Length+5)/6;
        if(n==3)rx=-2.2f;
        if(m.id==3)rx=-8;
        int columns=n<=3?n:n==4?2:3;
        for(int i=0;i<n;i++)Rack(i,rx+(i%columns)*4.65f,d-1.05f-(i/columns)*5.45f);
        if(n>0){
            float lineZ=d-3.85f;
            Block("Маршрут",V(0,.006f,lineZ),V(2*w-.6f,.012f,.056f),Paint("EBC05A"));
            for(float x=-w+1;x<w-1;x+=2.25f)
                Block("Граница прохода",V(x,.005f,lineZ-1.42f),V(1.13f,.01f,.06f),Paint("EBC05A"));
            if(m.tables>0){
                for(int side=-1;side<=1;side+=2)
                    Block("Упаковка",V((m.id==0?3.5f:0)+(m.tables-1)*1.55f,.007f,-d+2.55f+side*1.35f),V(m.tables*3.1f,.01f,.07f),Paint("E7CA90"));
            }
            for(int i=0;i<m.tables;i++){
                float x=(m.id==0?3.5f:0)+i*3.1f,z=-d+2.5f;
                Block("Стол",V(x,.88f,z),V(2.42f,.11f,1.2f),Paint("BA9166"),true);
                Obstacle(V(x,.43f,z),V(2.32f,.86f,1.15f));
                foreach(float k in new[]{-1f,1f})Block("Тумба",V(x+k,.42f,z),V(.32f,.84f,1.1f),beams);
                Sign("УПАКОВКА   /   0"+(i+1),V(x,2.65f,z+.56f),2.66f,"886133",.38f);
                Block("Стойка",V(x-1.12f,1.72f,z+.55f),V(.07f,1.74f,.07f),beams);
                Block("Стойка",V(x+1.12f,1.72f,z+.55f),V(.07f,1.74f,.07f),beams);
                Add(Kind.Desk,i,V(x,.83f,z+.63f),"СТОЛ 0"+(i+1),1.46f,"EBBA46");
                var front=targets[targets.Count-1].info.transform;
                front.localPosition+=V(0,0,.052f);front.localRotation=Quaternion.Euler(0,180,0);
                Sign("СТОЛ 0"+(i+1),V(x,.83f,z-.63f),1.46f,"704F32",.27f);
            }
            for(int i=1;i<=m.gates;i++){
                float x=w-2.1f-(i-1)*3.85f;
                Door(x,d-.16f,"ОТГРУЗКА   /   0"+i,"365B76");
                Add(Kind.Gate,i,V(x,1.38f,d-.44f),"ВОРОТА   0"+i,1.62f,"69A1D1");
            }

            for(float x=-w+2.55f;x<(m.tables==0?w-2.2f:-2.7f);x+=4.6f){
                Copy(full,V(x,.05f,-d+.78f));Obstacle(V(x,2,-d+.78f),V(4.47f,4,1.3f));
            }
            Sign("КОМПЛЕКТАЦИЯ",V(rx+2.24f,4.52f,d-1.55f),3.4f,"384D57");
        }
        cart=new GameObject("Тележка").transform;
        actor.GetComponent<Footsteps>().site=this;
        var model=Copy(trolley,V(0,.226f,0),.5f,cart);
        model.transform.localRotation=Quaternion.Euler(0,-90,0);
        model.transform.localScale=Vector3.Scale(model.transform.localScale,V(1,1.94f,1.12f));
        body=cart.gameObject.AddComponent<BoxCollider>();body.size=CartHalf*2;body.center=V(0,.55f,0);
        var bar=Block("Ручка",V(0,1.055f,-.53f),V(.63f,.056f,.056f),Paint("F1AC34"),false,cart).GetComponent<Renderer>();
        grip=new Target{kind=Kind.Handle,stripe=bar,original=bar.sharedMaterial};
        if(s.parked)cart.SetPositionAndRotation(V(s.cartX,0,s.cartZ),Quaternion.Euler(0,s.cartYaw,0));
        else cart.position=V(tx+(m.lots.Length>3&&m.bins.Length>0?-1.15f:1.2f),0,spawn.z+(m.id==0?2.45f:1.04f));
        s.cart=false;
        Park();
        if(Physics.CheckCapsule(spawn+Vector3.up*.38f,spawn+Vector3.up*1.48f,.3f,1))
            spawn=Stand+Vector3.up*.035f;
        hand=new GameObject("В руках").transform;hand.SetParent(actor.transform,false);hand.localPosition=V(0,1.12f,.405f);
        actor.enabled=false;actor.transform.position=s.hasPose?V(s.px,.035f,s.pz):spawn;actor.transform.rotation=Quaternion.identity;actor.enabled=true;
        Refresh();
    }
    GameObject Crate(Vector3 pos,string label,float scale,Transform parent=null){
        var g=new GameObject(label);g.transform.SetParent(parent?parent:transform,false);g.transform.localPosition=pos;
        moving.Add(g);g.transform.localScale=Vector3.one*scale;
        Copy(box,Vector3.zero,1,g.transform);
        Block("Этикетка",V(0,0,-.206f),V(.35f,.131f,.012f),Paint("FAF3DE"),false,g.transform);
        var txt=Print(label,V(0,.008f,-.214f),.059f,g.transform);txt.color=new Color(.08f,.1f,.12f);
        for(int j=0;j<12;j++)Block("Штрих",V(-.105f+j*.019f,-.038f,-.214f),V(j%3==0?.012f:.005f,.023f,.002f),Paint("252621"),false,g.transform);
        return g;
    }
    public void Refresh(){
        foreach(var obj in moving){obj.SetActive(false);Destroy(obj);}moving.Clear();
        foreach(var a in targets){
            int i=a.i;
            if(a.kind==Kind.Pallet){
                var l=m.lots[i];int k=0;
                foreach(var u in game.LotUnits(i).Where(x=>x.place<=Place.Accepted)){
                    Crate(a.point+V((k%2-.5f)*.51f,.256f+k/4*.47f,.32f+(k/2%2)*.48f),game.products[u.sku].sku,1.12f);
                    k++;
                }
                a.info.text=l.id+"   "+game.products[l.sku].sku+"   ×"+k;
                a.original=Paint(game.LotUnits(i).Any(x=>x.place==Place.Issue)?"ED6143":game.LotUnits(i).Any(x=>x.place==Place.Pending)?"E7AD3E":"6BC385");
            }
            if(a.kind==Kind.Cell){
                int k=0;
                foreach(var u in game.Shelf(i)){
                    Crate(a.point+V((k%3-1)*.405f,-.927f+(k/6)*.41f,.39f+(k/3%2)*.44f),game.products[u.sku].sku,.96f);k++;
                }
                a.info.text=m.bins[i].address+"    "+game.Used(i)+"/"+m.bins[i].capacity;
                a.original=Paint(k==0?"87B7A1":game.Used(i)>=m.bins[i].capacity?"E77254":"E5B447");
            }
            if(a.kind==Kind.Desk){
                int k=0;
                for(int j=0;j<m.orders.Length;j++){
                    Parcel p=s.parcels[j];
                    if(p.desk!=i||p.sent||s.phase==Phase.Dispatch&&s.index==j&&s.carryingParcel)continue;
                    if(p.label!=""){Crate(a.point+V(-.84f+k*.58f,.39f,-.39f),p.label,1.35f);k++;}
                    else foreach(var u in s.items.Where(x=>x.order==j && x.place==Place.Table)){
                        Crate(a.point+V((k%5-2)*.41f,.31f+k/10*.4f,-.37f-(k/5%2)*.42f),game.products[u.sku].sku,.94f);k++;
                    }
                }
            }
            a.stripe.sharedMaterial=a.original;
        }
        int slot=0;
        foreach(var u in game.Loose){
            string label=game.Label(u);
            if(u.support==Support.Trolley){
                if(u==s.parcelCargo)Crate(V(0,.55f,0),label,1.28f,cart);
                else Crate(V((.5f-slot%2)*.34f,.455f+slot/6*.34f,.36f-slot/2%3*.36f),label,.82f,cart);
                slot++;
            }else if(u.support==Support.Hands)Crate(Vector3.zero,label,1,hand);
            else{
                var g=Crate(Ground(u),label,1);
                g.transform.rotation=Quaternion.Euler(0,u.yaw,0);
                g.AddComponent<BoxCollider>().size=Vector3.one*.405f;
            }
        }
        Physics.SyncTransforms();
    }
}
}
