using UnityEngine;
using System;
using System.Linq;
namespace Depot {
public partial class ShiftApp {
    const string white="FFFFFF",green="16665D",mint="FFDA83",dim="C4CDC9",amber="FFCA70",red="FF9A84",panel="18221FEF",muted="35434A",dark="14201A";
    GUIStyle textStyle;
    Texture2D star;
    float scale,ox,oy;
    static Color ColorOf(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    static string Clock(float seconds){int t=Mathf.Max(0,Mathf.CeilToInt(seconds));return (t/60).ToString("00")+":"+(t%60).ToString("00");}
    void RectFill(float x,float y,float w,float h,string color){
        GUI.color=ColorOf(color);GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Text(float x,float y,float w,float h,string value,int size=20,string color=white,bool bold=false,int align=0){
        textStyle.fontSize=size;textStyle.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        textStyle.normal.textColor=ColorOf(color);textStyle.alignment=(TextAnchor)(3+align);
        if(view==View.Play||view==View.Menu||view==View.Loading){
            textStyle.normal.textColor=new Color(0,0,0,.76f);
            GUI.Label(new Rect(x+1.5f,y+2,w,h),value,textStyle);
            GUI.Label(new Rect(x-1,y-.6f,w,h),value,textStyle);
            textStyle.normal.textColor=ColorOf(color);
        }
        GUI.Label(new Rect(x,y,w,h),value,textStyle);
    }
    void Center(float x,float y,float w,float h,string t,int size=20,string col=white,bool bold=true)=>Text(x,y,w,h,t,size,col,bold,1);
    bool Btn(float x,float y,float w,float h,string title,string bg=muted,bool enabled=true,int size=19,string color=white){
        Rect r=new Rect(x,y,w,h);
        bool hot=enabled&&r.Contains(Event.current.mousePosition);
        if(view!=View.Play)RectFill(x,y,w,h,enabled?bg:"3A413FCF");
        if(hot)RectFill(x,y,w,h,"FFFFFF20");
        Center(x+4,y,w-8,h,title,size,enabled?color:"A2AAA5");
        if(enabled&&GUI.Button(r,GUIContent.none,GUIStyle.none)){Sound("click");return true;}
        return false;
    }
    void Frame(float x,float y,float w,float h,string title,string caption){
        RectFill(x+5,y+7,w,h,"080F0C66");RectFill(x,y,w,h,"18211FFA");
        RectFill(x,y,6,78,"66BF51");
        Text(x+30,y+10,w-60,24,caption,15,mint,true);
        Text(x+30,y+30,w-60,44,title,31,white,true);
        RectFill(x+30,y+87,w-60,1,"44504B");
    }
    void Stars(int count,float x,float y,int size){
        if(!star){
            star=new Texture2D(72,72,TextureFormat.RGBA32,false);
            for(int j=0;j<72;j++)for(int i=0;i<72;i++){
                var v=new Vector2(i-35.5f,j-35.5f);
                float a=Mathf.Abs(Mathf.Repeat(Mathf.Atan2(v.x,v.y)+Mathf.PI/5,2*Mathf.PI/5)-Mathf.PI/5);
                star.SetPixel(i,j,v.magnitude*(Mathf.Cos(a)+2.1f*Mathf.Sin(a))<35?Color.white:Color.clear);
            }
            star.Apply();
        }
        for(int i=0;i<3;i++){GUI.color=ColorOf(i<count?amber:"556058");GUI.DrawTexture(new Rect(x+i*size*1.14f,y,size,size),star);}
        GUI.color=Color.white;
    }
    void OnGUI(){
        if(changing||data==null)return;
        if(textStyle==null)textStyle=new GUIStyle{font=type,wordWrap=true,clipping=TextClipping.Clip};
        scale=Mathf.Min(Screen.width/1366f,Screen.height/768f);ox=(Screen.width-1366*scale)/2;oy=(Screen.height-768*scale)/2;
        if(background)GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),background,ScaleMode.ScaleAndCrop);
        if(view!=View.Play)RectFill(0,0,Screen.width,Screen.height,view==View.Menu?"08162277":"080F0C89");
        GUI.matrix=Matrix4x4.TRS(new Vector3(ox,oy,0),Quaternion.identity,Vector3.one*scale);
        switch(view){
            case View.Loading:
                Center(20,265,1326,82,"СКЛАДСКОЙ ОПЕРАТОР 3Д",56);
                Center(100,385,1166,48,tip,24,white,false);
                RectFill(368,461,630,9,"313832");RectFill(368,461,630*Mathf.Min(loading/2.3f,operation==null?.12f:.12f+.88f*operation.progress/.9f),9,"83D365");break;
            case View.Menu:Main();break;
            case View.Select:SelectPage();break;
            case View.Settings:Settings();break;
            case View.Confirm:
                Frame(364,240,638,282,"Подтверждение","СКЛАДСКОЙ ОПЕРАТОР 3Д");
                Text(395,340,577,78,prompt,21);
                if(Btn(395,440,275,51,"Отмена"))view=back;
                if(Btn(691,440,279,51,"Подтвердить","9D4A37"))onYes();break;
            case View.Pause:
                Frame(466,148,434,470,"Пауза","СМЕНА ПРИОСТАНОВЛЕНА");
                if(Btn(496,260,374,57,"Продолжить",green))view=View.Play;
                if(Btn(496,330,374,57,"Настройки"))OptionsPage();
                if(Btn(496,400,374,57,"Начать заново"))Ask("Начать эту миссию сначала?",()=>Launch(m.id,false,dev));
                if(Btn(496,470,374,57,"Главное меню"))Ask("Выйти из миссии? Текущая позиция и груз сохранятся.",Menu);
                Center(480,545,406,50,m.title,18,dim,false);break;
            case View.Terminal:Terminal();break;
            case View.Play:Hud();break;
            case View.Help:
                Frame(300,62,766,644,"Управление","СПРАВКА     /     ВРЕМЯ ОСТАНОВЛЕНО");
                string[] keys={"W A S D","Мышь","Shift","E","Колесо","C","F","Q","R","Tab","Alt","Esc"};
                string[] actions={"Идти в выбранном направлении","Осмотреться, поднять взгляд на верхнюю полку","Бежать или ускорить шаг с тележкой","Действие у объекта. Для сканирования удерживайте","Ярус стеллажа или выбор груза на тележке","Взять за ручку или оставить тележку","Переложить коробку между руками и тележкой","Поставить на пол или поднять","Забрать со стола или вернуть в исходную ячейку","Открыть или закрыть терминал","Показать курсор","Пауза или закрытие окна"};
                for(int k=0;k<keys.Length;k++){
                    Text(338,159+39*k,112,38,keys[k],19,mint,true);
                    Text(460,159+39*k,580,38,actions[k],18);
                }
                if(Btn(335,642,695,44,"Вернуться в игру    F1"))view=View.Play;break;
            case View.Result:Results();break;
            case View.Developer:Developer();break;
            case View.Packing:Packaging();break;
            case View.Handover:
                Frame(351,200,664,350,"Передача заказа № "+game.Job.id,"ОТГРУЗКА   /   ВОРОТА 0"+gate);
                Text(382,303,595,62,"Этикетка "+game.Pack.label+" зарегистрирована.\nВ заказе "+game.Job.Total+" ед. товара.",22);
                if(Btn(382,387,602,48,"Сканировать ещё раз")){game.Gate(gate,false);After();}
                if(Btn(382,457,602,54,"Подтвердить передачу",green)){view=View.Play;game.Gate(gate,true);After();}
                break;
        }
        if(toast>0&&(view==View.Play||view==View.Terminal||view==View.Packing||view==View.Handover)){
            float y=view==View.Play?555:706;
            if(view!=View.Play)RectFill(300,y,766,48,negative?"852F22F9":"173B2CF9");
            Center(308,y,750,48,message,18,negative?red:white);
        }
        GUI.matrix=Matrix4x4.identity;
    }
    bool Link(int y,string label,bool enabled=true){
        var r=new Rect(98,y,430,54);
        bool over=enabled&&r.Contains(Event.current.mousePosition);
        if(over)RectFill(98,y+12,4,30,amber);
        Text(over?118:100,y,404,54,label,27,enabled?(over?amber:white):"B4B8BC",true);
        return enabled&&GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void Main(){
        Text(96,83,835,83,"СКЛАДСКОЙ",65,white,true);
        Text(96,151,836,88,"ОПЕРАТОР  3Д",65,amber,true);
        int id=Array.FindIndex(profile.stars,n=>n==0);
        if(Link(297,id==0?"Играть   /   Обучение":"Играть")){if(id<0)view=View.Select;else Launch(id);}
        var cp=profile.checkpoint;
        if(Link(357,"Продолжить",cp!=null))Launch(cp.mission,true);
        Text(101,408,685,30,cp==null?"Пока нет сохранения":data.missions[cp.mission].title+"    "+Clock(cp.elapsed),17,white);
        if(Link(465,"Выбор миссии"))view=View.Select;
        if(Link(525,"Настройки"))OptionsPage();
        if(Link(585,"Выход"))Ask("Закрыть игру?",()=>{
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#endif
        });
    }
    void SelectPage(){
        Frame(155,43,1056,682,"Выбор миссии","КАМПАНИЯ");
        foreach(var mission in data.missions){
            int i=mission.id,y=146+i*99;bool ready=profile.CanPlay(i),done=profile.stars[i]>0;
            RectFill(184,y,998,89,ready?"2B3832":"222E2A");
            Center(189,y,70,89,i.ToString("00"),28,ready?mint:dim);
            Text(268,y+6,500,35,mission.title,23,white,true);
            Text(268,y+40,505,39,mission.goal,17,dim);
            Center(770,y+5,95,36,i==0?"Без лимита":Clock(mission.limit),16);
            Center(764,y+41,108,36,done?profile.best[i]+" / 100":"—",17,dim);
            Stars(profile.stars[i],881,y+31,26);
            if(Btn(993,y+19,170,51,done?"Повторить":ready?"Начать":"Закрыто",done?muted:green,ready))Launch(i);
        }
        if(Btn(185,652,185,48,"Назад"))view=View.Menu;
        Text(393,652,780,48,"Следующая миссия откроется после успешного завершения предыдущей.",17,dim);
    }
    float Slider(int y,string name,float value,float max=1,float min=0){
        Text(387,y,240,50,name,20);
        float next=GUI.HorizontalSlider(new Rect(625,y+19,253,23),value,min,max);
        Text(888,y,88,50,Mathf.RoundToInt(next*100)+"%",19,mint,true,2);return next;
    }
    void Settings(){
        Frame(353,83,660,602,"Настройки","ИГРА   /   ЗВУК И ИЗОБРАЖЕНИЕ");
        settings.music=Slider(194,"Музыка",settings.music);
        settings.effects=Slider(247,"Звуки склада",settings.effects);
        settings.sensitivity=Slider(300,"Чувствительность",settings.sensitivity,2,.15f);
        Text(387,367,200,46,"Графика");
        for(int i=0;i<3;i++)if(Btn(602+i*128,367,119,44,new[]{"Низкая","Средняя","Высокая"}[i],settings.quality==i?green:muted,true,17))settings.quality=i;
        Text(387,425,285,45,"Полный экран");
        if(Btn(858,425,119,43,settings.fullscreen?"Вкл.":"Выкл."))settings.fullscreen=!settings.fullscreen;
        if(previous==View.Menu && Btn(387,504,590,46,"Сбросить прогресс","753D32"))
            Ask("Удалить результаты и контрольную точку? Настройки останутся.",()=>{profile=new Profile();Save();view=View.Menu;});
        if(Btn(387,595,590,56,"Сохранить и вернуться",green)){Apply();Save();view=previous;}
        if(GUI.changed||Event.current.type==EventType.MouseUp)Apply();
        fx.volume=settings.effects;ambience.volume=world?settings.effects:settings.music;
    }
    void Developer(){
        Frame(123,44,1120,680,"Быстрый запуск и журнал","РАЗРАБОТЧИК   /   ТЕСТОВЫЙ ЗАПУСК НЕ МЕНЯЕТ ПРОГРЕСС");
        for(int i=0;i<5;i++)if(Btn(154+i*214,150,201,47,i==0?"Обучение":"Миссия "+i,green))Launch(i,false,true);
        if(game!=null){
            int y=215;
            foreach(var e in s.events.AsEnumerable().Reverse().Skip(page*10).Take(10)){
                Text(155,y,145,35,Clock(e.time),17,dim);Text(235,y,195,35,e.type,17,white,true);
                Text(430,y,216,35,e.target,16,dim);Text(640,y,565,35,e.error!=""?e.error:e.result,16,e.error!=""?red:mint);y+=39;
            }
            Pager(s.events.Count,10,635);
        }
        if(Btn(155,639,180,49,"Назад"))view=previous;
        if(sandbox!=null&&Btn(914,639,300,49,"Тестовая точка"))Launch(sandbox.mission,true,true);
    }
    void Pager(int count,int per,int y){
        int last=Mathf.Max(0,(count-1)/per);page=Mathf.Clamp(page,0,last);
        if(last==0)return;
        if(Btn(548,y,62,42,"<",muted,page>0))page--;
        Center(611,y,144,42,(page+1)+" / "+(last+1),18);
        if(Btn(756,y,62,42,">",muted,page<last))page++;
    }
}
}
