using System.Linq;
using UnityEngine;
namespace Depot {
public partial class ShiftApp {
    string Operation(){
        switch(s.phase){
            case Phase.Receipt:return !s.invoice?"Открыть накладную":game.Remaining>0?"Сканирование   "+(m.lots.Sum(x=>x.qty)-game.Remaining)+" / "+m.lots.Sum(x=>x.qty):"Подтвердить приёмку";
            case Phase.Storage:int total=s.items.Count(x=>x.lot>=0&&x.place!=Place.Rejected);return "Размещение   "+(total-game.Waiting)+" / "+total;
            case Phase.Pick:return "Заказ № "+game.Job.id+"    "+game.Correct(s.index)+" / "+game.Job.Total;
            default:return "Отгрузка   "+s.index+" / "+m.orders.Length;
        }
    }
    string NameOf(Target a){
        switch(a.kind){
            case Kind.Handle:return "Тележка";
            case Kind.Ground:return "Коробка";
            case Kind.Terminal:return "Терминал";
            case Kind.Pallet:return "Паллет "+m.lots[a.i].id;
            case Kind.Cell:return m.bins[a.i].address;
            case Kind.Desk:return "Стол 0"+(a.i+1);
            default:return "Ворота 0"+a.i;
        }
    }
    string Hint(Target a){
        int i=a.i;
        if(a.kind==Kind.Terminal)return "E   Открыть терминал";
        if(a.kind==Kind.Pallet){
            var l=m.lots[i];var units=game.LotUnits(i);
            if(s.phase==Phase.Receipt){
                var next=units.FirstOrDefault(u=>u.place==Place.Pending);
                if(next==null)return l.id+"   /   Проверено   "+l.qty+" из "+l.qty;
                return "Удерживайте E   /   Сканировать   "+data.products[next.sku].sku+"    ·    "+units.Count(x=>x.place!=Place.Pending)+" / "+l.qty;
            }
            if(s.phase!=Phase.Storage||!units.Any(x=>x.place==Place.Accepted))return l.id+"   /   Нет груза для размещения";
            if(game.Hand!=null)return "Руки заняты    /    F у тележки — погрузить    ·    Q — поставить на пол";
            return "E   Взять   "+data.products[l.sku].sku+"    /    "+m.bins[l.cell].address;
        }
        if(a.kind==Kind.Cell){
            var b=m.bins[i];int n=game.Used(i);
            string state=n==0?"Свободна":n>=b.capacity?"Заполнена":"Частично занята";
            string title=b.address+"    "+n+"/"+b.capacity+"   ·   ";
            if(s.phase==Phase.Storage && game.Hand!=null){
                string err=m.id==0?game.Problem(i,new[]{game.Hand}):"";
                return title+(err!=""?"Несовместима   /   E — проверить":"Удерживайте E   /   Разместить");
            }
            if(s.phase==Phase.Pick&&game.Hand!=null)return title+(i==game.Hand.cell?"R   Вернуть "+game.Label(game.Hand):"Руки заняты    /    Вернуть в "+m.bins[game.Hand.cell].address);
            var item=game.Shelf(i).FirstOrDefault();
            return title+(item==null||s.phase!=Phase.Pick?state:"E   Взять   "+data.products[item.sku].sku);
        }
        if(a.kind==Kind.Desk){
            if(s.phase==Phase.Dispatch)return s.carryingParcel?"Заказ снят со стола    /    Ворота № "+game.Job.gate:"E   Забрать упаковку   /   "+NameOf(a);
            return NameOf(a)+(game.Hand!=null?"   /   E   Положить коробку":"   /   E   Проверить заказ     R   Забрать товар");
        }
        return "Удерживайте E   /   Сканировать этикетку   ·   "+NameOf(a);
    }
    string Lesson(){
        if(s.cart)return SelectedBox==null?"Оставьте тележку рядом с грузом  ·  C":"Подвезите груз к отметке и отпустите ручку  ·  C";
        if(goal!=null&&goal.kind==Kind.Ground)return "Поднимите оставленную коробку  ·  Q";
        if(s.phase==Phase.Receipt){
            if(!s.arrived&&!s.invoice)return "Подойдите к терминалу под вывеской «Приёмка»";
            if(!s.invoice)return "Откройте накладную  ·  E";
            if(game.Remaining>0)return "Считайте этикетку на паллете  ·  удерживайте E";
            return "В накладной подтвердите каждую строку, затем приёмку  ·  Tab";
        }
        if(s.phase==Phase.Storage){
            if(goal==world.grip&&SelectedBox!=null&&game.Hand==null&&SelectedBox.deliveredByCart)return "Вернитесь к тележке и снимите коробку  ·  F";
            if(goal==world.grip)return game.Hand!=null?"Положите коробку на тележку  ·  F":"Встаньте за ручкой и возьмите тележку  ·  C";
            if(game.Hand!=null)return "Разместите коробку в "+m.bins[game.Hand.cell].address+"  ·  удерживайте E";
            if(SelectedBox!=null)return "Снимите коробку с тележки  ·  F";
            return "Возьмите одну коробку с паллета  ·  E";
        }
        if(s.phase==Phase.Pick){
            if(!game.Pack.opened)return "Откройте лист отбора во вкладке «Заказы»  ·  Tab";
            if(game.Hand!=null&&game.Extra(game.Hand))return "Верните лишнюю коробку в "+m.bins[game.Hand.cell].address+"  ·  R";
            if(game.Hand!=null)return "Положите коробку на упаковочный стол  ·  E";
            if(SelectedBox!=null)return nearCart?"Снимите коробку  ·  F":"Вернитесь за грузом на тележке";
            if(goal!=null&&goal.kind==Kind.Cell)return "E   Взять товар из "+NameOf(goal)+(goal.i%6>=3?"  ·  верхний ярус":"  ·  нижний ярус");
            if(!game.Exact(s.index))return "Заберите лишнюю коробку со стола  ·  R";
            return "Проверьте заказ и упакуйте его на столе  ·  E";
        }
        return !s.carryingParcel?"Заберите заказ с упаковочного стола  ·  E":SelectedBox!=null?"Снимите заказ с тележки  ·  F":"Считайте этикетку у ворот и подтвердите передачу  ·  удерживайте E";
    }
    void Hud(){
        var held=game.Hand;var selectedBox=SelectedBox;
        Text(37,22,450,28,(dev?"ТЕСТ    ":"")+(m.id==0?"ОБУЧЕНИЕ":"МИССИЯ 0"+m.id),15,amber,true);
        Text(36,49,500,40,Operation(),24,white,true);
        float remain=m.limit-s.elapsed;
        if(m.limit>0)Center(560,23,246,50,Clock(remain),32,remain>60?white:remain>15?amber:red);
        Text(895,26,374,34,"Ошибки  "+s.errors+"      Тележка  "+game.CartLoad+" / 8",18,white,true,2);
        if(Btn(1279,22,62,43,"II",muted,true,22))view=View.Pause;
        if(held!=null||s.cart)Text(955,65,371,34,s.cart?"За ручкой тележки":"В руках   "+game.Label(held),18,amber,true,2);
        if(m.id==0)Center(185,100,996,65,Lesson(),23,white,true);
        if(m.id==0&&goal!=null){
            var relative=Quaternion.Inverse(Quaternion.Euler(0,yaw,0))*(goal.point-world.actor.transform.position);
            float angle=Mathf.Atan2(relative.x,relative.z)*Mathf.Rad2Deg;
            var p=world.eye.WorldToScreenPoint(goal.point+Vector3.up*.83f);
            float x=Mathf.Clamp((p.x-ox)/scale,131,1235);
            float y=Mathf.Clamp((Screen.height-p.y-oy)/scale,218,495);
            if(p.z<=0)x=angle<0?131:1235;
            if(Range(goal)<1.6f){x=683;y=187;}
            string dir=angle<-38?"<   ":angle>38?">   ":"";

            Center(x-112,y-17,224,36,dir+NameOf(goal)+"   "+Range(goal).ToString("0.0")+" м",17,mint);
            RectFill(x-12,y+19,24,4,"99E578");
        }
        RectFill(680,381,6,6,"202824CC");RectFill(681,382,4,4,white);
        string action=s.cart?"E   Отпустить тележку":focus!=null?Hint(focus):
            groundBox!=null&&held==null?"E   Поднять "+game.Label(groundBox):
            nearGrip&&held==null?"E   Взяться за ручку":"";
        string nearby="";
        if(!s.cart){
            if(nearCart&&held!=null)nearby="F   Положить "+game.Label(held)+" на тележку";
            else if(nearCart&&selectedBox!=null)nearby="F   Снять "+game.Label(selectedBox)+(game.OnCart.Count()>1?"    ·    Колесо   Выбор":"");
            if(nearGrip&&held==null&&(focus!=null||selectedBox!=null||groundBox!=null))nearby+="     C   Взять тележку";
            if(groundBox!=null&&held==null)nearby+="     Q   Поднять "+game.Label(groundBox);
        }
        if(action!="" && (m.id!=0||focus!=null&&focus.kind==Kind.Cell&&!s.cart||nearGrip&&focus==null&&!s.cart))Center(110,621,1146,45,action,21);
        if(nearby!=""&&m.id!=0)Center(110,668,1146,39,nearby,18,amber);
        if(progress>0){RectFill(553,607,260,5,"151D23AA");RectFill(553,607,260*Mathf.Clamp01(progress),5,amber);}
        Text(36,710,256,33,"F1   Управление",16,white,true);
    }
    void Terminal(){
        Frame(122,40,1122,651,"Терминал оператора",m.title.ToUpper());
        Text(926,68,286,50,m.limit>0?Clock(m.limit-s.elapsed):"Без лимита",22,mint,true,2);
        for(int i=0;i<4;i++)if(Btn(153+268*i,145,257,46,new[]{"Документы","Заказы","Адреса","Показатели"}[i],tab==i?green:muted)){tab=i;page=0;}
        if(tab==0)Documents();
        if(tab==1)Orders();
        if(tab==2)Addresses();
        if(tab==3)Metrics(170,223);
        if(Btn(153,625,219,45,"Закрыть   /   Tab"))view=View.Play;
    }
    void Documents(){
        if(!s.invoice){Text(165,219,936,61,"Откройте накладную у терминала в зоне приёмки клавишей E.");return;}
        if(m.lots.Length==0){Text(165,219,936,61,"Поставка уже принята. Перейдите к листу отбора на вкладке «Заказы».");return;}
        bool receipt=s.phase==Phase.Receipt;
        Text(161,202,1050,38,receipt?"Накладная   /   "+m.lots.Length+" SKU   ·   "+m.lots.Sum(l=>l.qty)+" коробок":"Задание на размещение   /   Сверьте адреса перед погрузкой",20,white,true);
        int start=page*6;
        for(int i=start;i<Mathf.Min(m.lots.Length,start+6);i++){
            int y=249+(i-start)*59;
            var l=m.lots[i];var p=data.products[l.sku];var units=game.LotUnits(i);var issue=units.FirstOrDefault(x=>x.place==Place.Issue||x.place==Place.Rejected);
            bool ready=units.All(u=>u.place!=Place.Pending);
            RectFill(154,y,1059,55,i%2==0?"293731":"222D29");
            Text(165,y,81,55,l.id,18,mint,true);
            Text(227,y,208,55,p.sku+"\n"+p.name,17);
            if(receipt){
                Text(428,y,182,55,"По документу   "+l.qty+"\nПроверено   "+units.Count(u=>u.place!=Place.Pending),16,dim);
                Text(615,y,246,55,issue==null?ready?"В норме":"Идёт проверка":(issue.damaged?"Повреждение":"Чужой SKU "+data.products[issue.sku].sku)+"\nГодных   "+units.Count(u=>u.place==Place.Checked),16,issue==null?dim:amber,true);
                if(s.approved[i])Text(882,y,311,55,issue==null?"Подтверждено":"Акт составлен",17,mint,true);
                else {
                    if(Btn(857,y+7,176,40,"Подтвердить",muted,ready,16)){game.Approve(i,false);After();}
                    if(Btn(1041,y+7,161,40,"Внести в акт","7C5734",ready,16)){game.Approve(i,true);After();}
                }
            }else{
                Text(440,y,232,55,p.Group+(p.fragile?"  /  Хрупкое":""),17);
                Text(669,y,166,55,m.bins[l.cell].address,20,mint,true);
                Text(837,y,363,55,"На паллете   "+units.Count(u=>u.place==Place.Accepted)+"    /    В пути   "+units.Count(u=>u.place==Place.Transit)+"    /    Акт   "+units.Count(u=>u.place==Place.Rejected),16);
            }
        }
        Pager(m.lots.Length,6,627);
        if(receipt&&Btn(849,625,363,45,"Подтвердить приёмку",green,game.Remaining==0)){
            if(s.items.Any(u=>u.place==Place.Issue))Ask("Есть расхождение без акта. Подтверждение приведёт к провалу миссии. Продолжить?",()=>{game.Accept();After();});
            else {game.Accept();if(!game.bad)view=View.Play;After();}
        }
    }
    void Orders(){
        if(s.phase<Phase.Pick){Text(162,226,930,55,"Комплектация начнётся после размещения товара.");return;}
        for(int i=0;i<m.orders.Length;i++){
            int y=223+i*68;
            RectFill(154,y,322,62,i==s.index?"385240":"27322E");
            Text(167,y,292,62,"№ "+m.orders[i].id+"    /    "+game.Status(i)+"\n"+game.Correct(i)+" из "+m.orders[i].Total+" ед.    "+s.parcels[i].label,18);
        }
        Text(509,213,686,54,"Лист отбора   /   № "+game.Job.id+(m.gates>0?"      Ворота 0"+game.Job.gate:""),22,mint,true);
        int row=0;
        foreach(var l in game.Job.lines){
            int y=274+row++*41;var p=data.products[l.sku];
            Text(510,y,145,40,m.bins[l.cell].address,18,white,true);
            Text(655,y,395,40,p.sku+"   "+p.name,17);Text(1060,y,114,40,game.Count(s.index,l)+" / "+l.qty,19,dim,true);
        }
        if(s.phase==Phase.Pick&&Btn(860,625,351,45,game.Pack.opened?"К отбору":"Открыть заказ",green)){game.OpenOrder();view=View.Play;After();}
    }
    void Addresses(){
        if(m.bins.Length==0){Text(161,220,900,60,"В этой миссии нет адресного хранения.");return;}
        for(int i=page*12;i<Mathf.Min(m.bins.Length,page*12+12);i++){
            var b=m.bins[i];int k=i%12,x=154+k/6*536,y=210+(k%6)*66;
            RectFill(x,y,523,62,"26332E");
            Text(x+12,y,115,62,b.address,18,mint,true);
            int n=game.Used(i);
            string cat=b.allowed.Contains(2)?"Химия":"Продукты, напитки";
            string status=n==0?"Свободна":n==b.capacity?"Заполнена":"Частично занята";
            Text(x+124,y,208,62,cat+"\n"+(b.safe?"Хрупкое разрешено":"Не для хрупкого"),16,dim);
            Text(x+336,y,182,62,n+" / "+b.capacity+"   "+status+"\n"+string.Join(", ",game.Shelf(i).Select(u=>data.products[u.sku].sku).Distinct()),15);
        }
        Pager(m.bins.Length,12,630);
    }
    void Packaging(){
        Frame(283,108,800,550,"Заказ № "+game.Job.id+"   /   "+game.Status(s.index),"УПАКОВКА   /   СТОЛ 0"+(desk+1));
        int onTable=s.items.Count(u=>u.order==s.index&&u.place==Place.Table);
        Text(314,215,735,49,"На столе   "+onTable+" из "+game.Job.Total+" ед.     ·     Верно отобрано   "+game.Correct(s.index),22);
        Text(314,266,733,75,string.Join("     ",game.Job.lines.Select(l=>data.products[l.sku].sku+"   "+game.Count(s.index,l)+"/"+l.qty)),18,dim);
        if(Btn(315,361,735,52,game.Pack.verified?"Комплектность подтверждена":"Проверить",green,!game.Pack.verified)){game.Verify();After();}
        if(Btn(315,437,360,51,"Малая   /   "+m.small+" места",!large?green:muted,game.Pack.verified))large=false;
        if(Btn(689,437,361,51,"Большая   /   "+m.large+" мест",large?green:muted,game.Pack.verified))large=true;
        if(Btn(315,560,213,55,"Назад"))view=View.Play;
        if(Btn(545,560,505,55,"Упаковать и напечатать этикетку",green)){
            if(game.Seal(large))view=View.Play;After("seal");
        }
    }
    void Metrics(int x,int y){
        string[] names={"Время","Точность комплектации","Ошибки приёмки","Ошибки размещения","Ошибок всего","Заказы упакованы / отгружены","Вместимость занята","Скорость, ед/мин"};
        string[] values={Clock(s.elapsed),game.Accuracy,s.receipt.ToString(),s.storage.ToString(),s.errors.ToString(),s.parcels.Count(o=>o.label!="")+" / "+s.parcels.Count(o=>o.sent),game.Occupancy,(60*s.processed/Mathf.Max(.01f,s.elapsed)).ToString("0.0")};
        for(int i=0;i<8;i++){
            int xx=x+(i/4)*521,yy=y+i%4*51;
            RectFill(xx,yy,498,46,"293630");
            Text(xx+14,yy,342,46,names[i],17,dim);
            Text(xx+310,yy,175,46,values[i],18,white,true,2);
        }
        string[] criteria={"Точность операций","Порядок операций","Условия хранения","Скорость"};
        int[] scores={game.Precision,game.Sequence,game.Storage,game.Speed};
        for(int i=0;i<4;i++){
            int xx=x+i*260;
            Text(xx,y+227,238,34,criteria[i],18);
            Text(xx,y+263,234,44,scores[i]+" / "+(i==0?40:20),25,mint,true);
        }
    }
    void Results(){
        Frame(144,67,1078,630,game.won?"Смена завершена":"Миссия не выполнена",m.title.ToUpper());
        if(game.won)Stars(game.Stars,967,86,56);
        Text(173,164,1014,63,game.won?"Итоговый балл    "+game.Score+" / 100":game.reason,game.won?29:22,game.won?mint:red,true);
        Metrics(173,245);
        if(Btn(174,602,268,58,"Главное меню"))Menu();
        if(Btn(459,602,270,58,"Повторить"))Launch(m.id,false,dev);
        if(game.won&&m.id+1<data.missions.Length && Btn(750,602,441,58,"Следующая миссия",green))Launch(m.id+1,false,dev);
        if(!game.won&&(dev?sandbox:profile.checkpoint)?.mission==m.id&&Btn(750,602,441,58,"С контрольной точки",green))Launch(m.id,true,dev);
    }
}
}
