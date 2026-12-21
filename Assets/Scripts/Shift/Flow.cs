using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
namespace Depot {
[Serializable] class Options {
    public float music=.35f,effects=.75f,sensitivity=1;
    public int quality=1;
    public bool fullscreen;
}
public partial class ShiftApp {
    enum View { Loading, Menu, Select, Settings, Play, Terminal, Pause, Confirm, Result, Developer, Packing, Handover, Help }
    static int selected=-1;
    static bool resume,dev;
    static Snapshot sandbox;
    static string Scene=>SceneManager.GetActiveScene().name;
    Campaign data;
    Profile profile;
    Options settings;
    Shift game;
    Snapshot s=>game.s;
    Mission m=>game.m;
    View view,previous,back;
    string prompt;
    Action onYes;
    AudioSource ambience,fx,roll;
    Dictionary<string,AudioClip> sounds;
    float loading,toast,progress,stepTime,yaw,pitch=19;
    int tab,page,slot,desk,gate;
    Unit groundBox;
    bool nearCart,nearGrip;
    Unit SelectedBox=>game.OnCart.ElementAtOrDefault(slot);
    bool NeedsRide=>m.id==0 && s.phase==Phase.Storage && !s.cartUsed;
    float Distance(Vector3 p)=>Vector3.ProjectOnPlane(p-world.actor.transform.position,Vector3.up).magnitude;
    Target focus,goal,holding;
    Animator anim;
    bool free,large,changing;
    AsyncOperation operation;
    string tip,message;
    bool negative;
    static T Read<T>(string key) where T:new(){
        if(PlayerPrefs.HasKey(key))try{return JsonUtility.FromJson<T>(PlayerPrefs.GetString(key));}catch(Exception e){Debug.LogWarning(e.Message);}
        return new T();
    }
    void Save(){
        PlayerPrefs.SetString("operator.progress",JsonUtility.ToJson(profile));
        PlayerPrefs.SetString("operator.settings",JsonUtility.ToJson(settings));PlayerPrefs.Save();
    }
    void Awake(){
        if(preview)preview.SetActive(false);
        profile=Read<Profile>("operator.progress");settings=Read<Options>("operator.settings");
        data=JsonUtility.FromJson<Campaign>(Resources.Load<TextAsset>("Campaign").text);
        profile.ValidateCheckpoint(data);
        if(resume&&!dev&&profile.checkpoint==null)resume=false;
        sounds=Resources.LoadAll<AudioClip>("Audio").ToDictionary(c=>c.name);
        fx=gameObject.AddComponent<AudioSource>();ambience=gameObject.AddComponent<AudioSource>();roll=gameObject.AddComponent<AudioSource>();
        ambience.loop=roll.loop=true;roll.clip=sounds["wheel"];
        Apply();
        Application.targetFrameRate=90;
        if(world){
            type=world.font;
            if(selected<0)selected=0;
            game=new Shift(data,selected,resume?(dev?sandbox:profile.checkpoint):null);
            world.Build(game);
            anim=world.actor.GetComponent<Animator>();
            yaw=m.bins.Length==0?9:13;
            pitch=14;if(s.hasPose){yaw=s.heading;pitch=s.tilt;}
            world.actor.transform.rotation=Quaternion.Euler(0,yaw,0);
            anim.SetBool("Grounded",true);anim.SetFloat("MotionSpeed",1);
            view=View.Play;ambience.clip=sounds["room"];ambience.Play();
            if(s.phase==Phase.Pick&&!game.Pack.opened){tab=1;view=View.Terminal;}
            if(m.start==Phase.Storage && !resume)view=View.Terminal;
            Locate();MoveCamera();if(!resume&&!dev)CheckpointNow();
        }else if(Scene=="LoadingScene"){
            view=View.Loading;

            tip=new[]{"Проверьте количество по накладной","Учитывайте вместимость ячейки","Сверьте артикул перед отгрузкой"}[UnityEngine.Random.Range(0,3)];
        }else{
            selected=-1;dev=resume=false;view=View.Menu;
            ambience.clip=sounds["music"];ambience.Play();
        }
        CursorState();
    }
    void Apply(){
        fx.volume=settings.effects;roll.volume=settings.effects*.5f;
        ambience.volume=world?settings.effects:settings.music;
        if(!Application.isEditor && Screen.fullScreen!=settings.fullscreen)Screen.fullScreen=settings.fullscreen;
        var rp=QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
        if(rp){rp.renderScale=new[]{.78f,1f,1f}[settings.quality];rp.shadowDistance=new[]{0f,20f,40f}[settings.quality];rp.msaaSampleCount=new[]{1,2,4}[settings.quality];}
    }
    void Sound(string clip){fx.PlayOneShot(sounds[clip]);}
    void Launch(int id,bool fromSave=false,bool debug=false){
        if(!debug&&!profile.CanPlay(id))return;
        if(changing)return;
        changing=true;
        selected=id;resume=fromSave;dev=debug;
        SceneManager.LoadScene("LoadingScene");
    }
    void Menu(){if(changing)return;CheckpointNow();changing=true;selected=-1;dev=resume=false;SceneManager.LoadScene("MainMenuScene");}
    void Ask(string txt,Action yes){back=view;prompt=txt;onYes=yes;view=View.Confirm;}
    void OptionsPage(){previous=view;view=View.Settings;}
    void Say(string txt,bool error=false){message=txt;toast=3.25f;negative=error;}
    void OnApplicationQuit(){CheckpointNow();}
    void CheckpointNow(){
        if(game==null||game.ended||changing||dev&&!game.save)return;
        var copy=JsonUtility.FromJson<Snapshot>(JsonUtility.ToJson(s));
        copy.stage=Mathf.Max(1,copy.stage);
        copy.cart=false;copy.parked=true;
        copy.cartX=world.cart.position.x;copy.cartZ=world.cart.position.z;copy.cartYaw=world.cart.eulerAngles.y;
        var pos=world.actor.transform.position;
        copy.hasPose=true;copy.px=pos.x;copy.pz=pos.z;copy.heading=yaw;copy.tilt=pitch;
        if(dev)sandbox=copy;else {profile.checkpoint=copy;Save();}
        game.save=false;
    }
    void After(string sound="scan"){
        CheckpointNow();
        Say(game.notice,game.bad);Sound(game.bad?"error":sound);
        world.Refresh();Locate();
        if(game.ended)End();
    }
    void End(){
        if(view==View.Result)return;
        view=View.Result;
        if(game.won&&!dev){profile.Win(game);Save();}
        Sound(game.won?"win":"fail");
    }
    void CursorState(){
        bool locked=view==View.Play&&!free;
        if(Cursor.lockState!=(locked?CursorLockMode.Locked:CursorLockMode.None))
            Cursor.lockState=locked?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!locked;
    }
    void OnApplicationFocus(bool value){if(!value && view==View.Play && game!=null)view=View.Pause;}
    void Update(){
        if(changing)return;
        if(view==View.Loading){

            loading+=Mathf.Min(.08f,Time.unscaledDeltaTime);
            if(operation==null&&loading>=.25f){
                operation=SceneManager.LoadSceneAsync(selected<0?"MainMenuScene":"GameScene");
                operation.allowSceneActivation=false;
            }
            if(operation!=null&&loading>=2.3f&&operation.progress>=.9f){
                operation.allowSceneActivation=true;
            }
            return;
        }
        toast-=Time.unscaledDeltaTime;
        if(Input.GetKeyDown(KeyCode.F1)&&(view==View.Play||view==View.Help)){
            view=view==View.Help?View.Play:View.Help;
        }
        if(Input.GetKeyDown(KeyCode.F8)&&(view==View.Play||view==View.Menu||view==View.Pause||view==View.Result)){
            previous=view;view=View.Developer;page=0;
        }
        if(Input.GetKeyDown(KeyCode.Escape)){
            switch(view){
                case View.Play:CheckpointNow();view=View.Pause;break;
                case View.Help:view=View.Play;break;
                case View.Pause:case View.Packing:case View.Handover:case View.Terminal:view=View.Play;break;
                case View.Settings:Apply();Save();view=previous;break;
                case View.Select:view=View.Menu;break;
                case View.Confirm:view=back;break;
                case View.Developer:view=previous;break;
            }
        }
        if(Input.GetKeyDown(KeyCode.Tab)){
            if(view==View.Play){view=View.Terminal;tab=s.phase>=Phase.Pick?1:0;page=0;}
            else if(view==View.Terminal)view=View.Play;
        }
        free=Input.GetKey(KeyCode.LeftAlt);CursorState();
        if(game==null)return;
        bool active=view==View.Play||view==View.Terminal||view==View.Packing||view==View.Handover;
        if(active){
            float before=m.limit-s.elapsed;
            game.Tick(Time.unscaledDeltaTime);
            foreach(int limit in new[]{60,15})if(before>limit&&m.limit-s.elapsed<=limit){Sound("warning");Say("Осталось "+limit+" секунд!",true);}
            if(game.ended){End();active=false;}
        }
        anim.speed=view==View.Play?1:0;
        if(view!=View.Play||free){holding=null;progress=0;roll.Stop();return;}
        Move();
        Locate();
        Interact();
    }
    bool Blocked(Vector3 pos,Quaternion rot){
        Vector3 p=pos+rot*Vector3.forward*Warehouse.Reach;p.y=.55f;
        return Physics.CheckBox(p,Warehouse.CartHalf,rot,1,QueryTriggerInteraction.Ignore);
    }
    void Drive(Vector3 delta){
        var actor=world.actor;var t=actor.transform;
        var old=t.position;
        if(s.cart && delta.sqrMagnitude>0){
            world.Follow();
            if(Physics.BoxCast(world.cart.position+Vector3.up*.55f,Warehouse.CartHalf,delta.normalized,
                 out var hit,t.rotation,delta.magnitude+.01f,1,QueryTriggerInteraction.Ignore))
                delta=Vector3.ClampMagnitude(delta,Mathf.Max(0,hit.distance-.01f));
        }
        actor.Move(delta-Vector3.up*3*Time.deltaTime);
        if(!s.cart)return;
        if(Blocked(t.position,t.rotation)){
            actor.enabled=false;t.position=old;actor.enabled=true;
        }
        world.Follow();
        if((world.cart.position-new Vector3(s.cartX,0,s.cartZ)).sqrMagnitude>.36f)game.Rolled();
    }
    void Move(){
        float turn=Input.GetAxisRaw("Mouse X")*2.7f*settings.sensitivity;
        if(s.cart){
            int steps=Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(turn)/3f),1,60);
            turn=Mathf.Clamp(turn,-180,180)/steps;
            for(int j=0;j<steps;j++){
                if(Blocked(world.actor.transform.position,Quaternion.Euler(0,yaw+turn,0)))break;
                yaw+=turn;
            }
        }else yaw+=turn;
        pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2.3f*settings.sensitivity,-32,58);
        var orientation=Quaternion.Euler(0,yaw,0);
        Vector3 input=new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")).normalized;
        MoveBody(orientation,input,Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
        MoveCamera();
    }
    void MoveBody(Quaternion orientation,Vector3 input,bool sprint){
        var t=world.actor.transform;
        var dir=orientation*input;
        if(s.cart)t.rotation=orientation;
        else if(dir.sqrMagnitude>.01f)t.rotation=Quaternion.RotateTowards(t.rotation,Quaternion.LookRotation(dir),840*Time.deltaTime);
        float speed=sprint?(s.cart?3.2f:5.2f):2.2f;
        Vector3 before=t.position;
        Drive(dir*speed*Time.deltaTime);
        bool walk=Vector3.ProjectOnPlane(t.position-before,Vector3.up).magnitude>.15f*Time.deltaTime && input.sqrMagnitude>.1f;
        anim.SetFloat("Speed",walk?(sprint&&!s.cart?6:2):0,.07f,Time.deltaTime);
        if(walk){
            stepTime-=Time.deltaTime;
            if(stepTime<=0){fx.PlayOneShot(sounds["step"],.21f);stepTime=sprint?.43f:.63f;}
            if(s.cart&&!roll.isPlaying)roll.Play();
        }else roll.Stop();
    }
    float shoulder=.56f;
    void MoveCamera(){
        var t=world.actor.transform;
        var look=Quaternion.Euler(pitch,yaw,0);
        world.actor.GetComponent<Footsteps>().sight=look;
        Vector3 origin=t.position+Vector3.up*1.53f;
        float target=s.cart||game.Hand!=null||nearCart?1.19f:.56f;
        shoulder=Mathf.Lerp(shoulder,target,1-Mathf.Exp(-9f*Time.deltaTime));
        Vector3 offset=look*new Vector3(shoulder,0,-Mathf.Sqrt(9-shoulder*shoulder));
        var framing=Quaternion.Euler(0,-(shoulder-.56f)*10,0)*look;
        float dist=3;
        if(Physics.SphereCast(origin,.15f,offset.normalized,out var hit,3,1,QueryTriggerInteraction.Ignore))dist=Mathf.Max(.08f,hit.distance-.055f);
        world.eye.transform.SetPositionAndRotation(origin+offset.normalized*dist,framing);
        foreach(var r in world.actor.GetComponentsInChildren<SkinnedMeshRenderer>())r.enabled=dist>.68f;
    }
    void ToggleGrip(){
        if(s.cart){
            game.Grip(false);world.Park();roll.Stop();
        }else{
            if(!game.Free){Say("Сначала освободите руки. F — на тележку, Q — на пол.",true);return;}
            if(!nearGrip){Say("Подойдите к жёлтой ручке сзади.",true);return;}
            var t=world.actor.transform;
            var stand=world.Stand;stand.y=t.position.y;
            var delta=stand-t.position;
            if(Vector3.Dot(t.position-world.cart.position,world.cart.forward)>-.37f ||
                Physics.CheckCapsule(stand+Vector3.up*.36f,stand+Vector3.up*1.48f,.205f,1)||
                (delta.sqrMagnitude>.001f && Physics.CapsuleCast(t.position+Vector3.up*.36f,t.position+Vector3.up*1.48f,.25f,delta.normalized,delta.magnitude,1))){
                Say("Встаньте за ручкой тележки.",true);return;
            }
            world.body.enabled=false;
            world.actor.enabled=false;t.SetPositionAndRotation(stand,world.cart.rotation);world.actor.enabled=true;
            yaw=world.cart.eulerAngles.y;
            game.Grip(true);
            MoveCamera();
        }
        Say(game.notice);Sound("click");Locate();
    }
    void Transfer(){
        if(s.cart){Say("Сначала отпустите ручку клавишей C.");return;}
        if(!nearCart){Say("Подойдите ближе к тележке.");return;}
        if(game.Hand!=null)game.LoadCart();
        else if(SelectedBox!=null)game.Lift(SelectedBox,true);
        else {Say("На тележке нет коробок.");return;}
        After("box");
    }
    void FloorAction(){
        if(s.cart){Say("Сначала отпустите ручку тележки.");return;}
        if(game.Hand!=null){
            var t=world.actor.transform;
            var p=t.position+t.forward*.8f;p.y=.23f;
            if(Physics.CheckBox(p,new Vector3(.22f,.21f,.22f),t.rotation,1)||
               Physics.Linecast(p-t.forward*.8f,p,1)){
                Say("Здесь нет места. Повернитесь к свободному участку пола.",true);return;
            }
            game.PutDown(p.x,p.z,yaw);
        }else if(groundBox!=null)game.Lift(groundBox,false);
        else {Say("Подойдите к коробке на полу.");return;}
        After("box");
    }
    float Range(Target a){
        var v=a.point-world.actor.transform.position;v.y=0;
        if(a.kind==Kind.Desk){
            v.x=Mathf.Max(0,Mathf.Abs(v.x)-1.21f);
            v.z=Mathf.Max(0,Mathf.Abs(v.z-.63f)-.6f);
        }
        return v.magnitude;
    }
    Target Find(Kind kind,int i=0)=>world.targets.Find(x=>x.kind==kind&&x.i==i);
    void Locate(){
        var t=world.actor.transform;
        if(focus!=null)focus.stripe.sharedMaterial=focus.original;
        goal=null;
        world.grip.point=world.cart.TransformPoint(0,1.055f,-.53f);
        nearGrip=!s.cart&&Range(world.grip)<=1.5f;
        nearCart=!s.cart&&Distance(world.cart.position)<=1.5f;
        world.grip.stripe.sharedMaterial=nearGrip?world.focus:world.grip.original;
        slot=Mathf.Clamp(slot,0,Mathf.Max(0,game.OnCart.Count()-1));
        var hand=game.Hand;var loaded=SelectedBox;
        var floor=game.OnFloor.OrderBy(x=>Distance(Warehouse.Ground(x))).FirstOrDefault();
        groundBox=floor!=null && Distance(Warehouse.Ground(floor))<=1.5f?floor:null;
        var cargo=hand??loaded??floor;
        if(s.phase==Phase.Receipt){
            goal=Find(Kind.Terminal);
            if(!s.arrived&&Range(goal)<=1.5f)s.arrived=true;
            if(s.invoice&&game.Remaining>0)goal=Find(Kind.Pallet,s.items.First(x=>x.place==Place.Pending).lot);
        }else if(s.phase==Phase.Storage){
            if(cargo!=null)goal=NeedsRide&&!cargo.deliveredByCart&&!s.cart?world.grip:Find(Kind.Cell,cargo.cell);
            else if(game.Waiting>0)goal=Find(Kind.Pallet,s.items.First(x=>x.place==Place.Accepted).lot);
        }else if(s.phase==Phase.Pick && game.Pack.opened){
            var extra=s.items.FirstOrDefault(u=>u.order==s.index&&game.Extra(u));
            var l=game.Job.lines.FirstOrDefault(x=>game.Count(s.index,x)<x.qty);
            if(cargo!=null&&game.Extra(cargo))goal=Find(Kind.Cell,cargo.cell);
            else if(hand!=null||extra!=null||l==null||game.CartLoad==Shift.CartCapacity)
                goal=Find(Kind.Desk,game.Pack.desk<0?s.index%m.tables:game.Pack.desk);
            else goal=Find(Kind.Cell,l.cell);
        }else if(s.phase==Phase.Dispatch)goal=s.carryingParcel?Find(Kind.Gate,game.Job.gate):Find(Kind.Desk,game.Pack.desk);
        if(hand==null&&!s.cart){
            if(loaded!=null&&!nearCart && !(s.phase==Phase.Pick && goal!=null && goal.kind==Kind.Cell && !game.Extra(loaded)))goal=world.grip;
            else if(loaded==null && floor!=null)goal=new Target{kind=Kind.Ground,point=Warehouse.Ground(floor)};
        }
        if(m.id!=0)goal=null;
        float best=999;Target next=null;
        foreach(var a in world.targets){
            float r=Range(a);if(r>1.5f)continue;
            var v=a.point-t.position;v.y=0;
            if(a.kind==Kind.Desk)v.z-=.63f;
            float turn=Vector3.Dot(Quaternion.Euler(0,yaw,0)*Vector3.forward,v.normalized);
            if(a.kind==Kind.Cell && (a.i%6>=3)!=(pitch<6))continue;
            float cost=r-.48f*turn;
            if(cost<best){best=cost;next=a;}
        }

        focus=next;
        if(focus!=null)focus.stripe.sharedMaterial=world.focus;
    }
    void Interact(){
        bool e=Input.GetKeyDown(KeyCode.E);
        bool c=Input.GetKeyDown(KeyCode.C);
        bool f=Input.GetKeyDown(KeyCode.F);
        bool q=Input.GetKeyDown(KeyCode.Q);
        bool r=Input.GetKeyDown(KeyCode.R);
        if(c||f||q||r||s.cart){holding=null;progress=0;}
        if(c||e&&(s.cart||focus==null&&nearGrip&&game.Free&&groundBox==null)){ToggleGrip();return;}
        if(s.cart)return;
        if(q||e&&focus==null&&groundBox!=null&&game.Free){FloorAction();return;}
        float scroll=Input.mouseScrollDelta.y;
        if(scroll!=0&&focus!=null&&focus.kind==Kind.Cell&&!(nearCart&&game.Free&&SelectedBox!=null)){
            pitch=scroll>0?-10:18;Locate();MoveCamera();
        }else if(nearCart&&game.Free&&scroll!=0){
            int count=game.OnCart.Count();
            if(count>0)slot=(slot+(scroll>0?1:-1)+count)%count;
            Locate();
        }
        if(f){Transfer();return;}
        if(focus==null){holding=null;progress=0;return;}
        var a=focus;int i=a.i;
        if(r&&s.phase==Phase.Pick&&!game.Pack.verified){
            if(a.kind==Kind.Cell)game.Return(i);
            else if(a.kind==Kind.Desk)game.FromTable(i);
            else return;
            After("box");return;
        }
        bool longAction=a.kind==Kind.Pallet&&s.phase==Phase.Receipt ||a.kind==Kind.Cell&&s.phase==Phase.Storage||a.kind==Kind.Gate&&s.phase==Phase.Dispatch;
        if(Input.GetKeyDown(KeyCode.E)){holding=a;progress=0;}
        if(!Input.GetKey(KeyCode.E)||holding!=a){holding=null;progress=0;return;}
        progress+=Time.deltaTime;
        if(longAction&&progress<1)return;
        progress=0;holding=null;
        switch(a.kind){
            case Kind.Terminal:
                if(s.phase==Phase.Receipt)game.Invoice();
                tab=s.phase>=Phase.Pick?1:0;page=0;view=View.Terminal;Sound("click");return;
            case Kind.Pallet:
                if(s.phase==Phase.Receipt)game.Scan(i);
                else if(s.phase==Phase.Storage)game.Take(i);
                else {Say("На этом этапе паллет не используется.");return;}
                break;
            case Kind.Cell:
                if(s.phase==Phase.Storage)game.Store(i);
                else if(s.phase==Phase.Pick&&game.Shelf(i).Any())game.Pick(i,game.Shelf(i).First().sku);
                else {Say(s.phase==Phase.Pick?"Ячейка пуста.":"Сначала завершите приёмку.");return;}
                break;
            case Kind.Desk:
                if(s.phase==Phase.Dispatch){game.Collect(i);break;}
                if(s.phase!=Phase.Pick){game.Early("Упаковка","Сначала завершите предыдущий этап.");break;}
                if(game.Pack.desk>=0&&game.Pack.desk!=i){Say("Используйте стол № "+(game.Pack.desk+1),true);return;}
                if(game.Hand!=null){
                    bool ok=game.Unload(i);After("box");
                    if(!ok||game.Cargo.Any()||!game.Exact(s.index))return;
                }
                desk=i;view=View.Packing;large=false;return;
            case Kind.Gate:
                gate=i;if(game.Gate(i,false))view=View.Handover;break;
        }
        After(a.kind==Kind.Pallet&&s.phase==Phase.Storage?"box":"scan");
    }
}
}
