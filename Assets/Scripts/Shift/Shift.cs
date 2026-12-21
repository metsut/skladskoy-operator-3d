using System;
using System.Collections.Generic;
using System.Linq;

namespace Depot {
public sealed class Shift {
    public readonly Mission m;
    public readonly Product[] products;
    public readonly Snapshot s;
    public bool won,ended,save,bad;
    public string notice="",reason="";
    public Shift(Campaign data,int id,Snapshot saved=null){
        products=data.products;
        m=data.missions[id];
        if(saved!=null){
            s=saved;
            if(!s.parked)s.cart=false;
            if(s.parcelCargo==null)s.parcelCargo=new Unit{id=-1,sku=-1};
            return;
        }
        s=new Snapshot { mission=id, phase=m.start, approved=new bool[m.lots.Length],
            parcels=m.orders.Select(o=>new Parcel()).ToArray(), invoice=m.start!=Phase.Receipt };
        for(int i=0;i<m.lots.Length;i++){
            Lot l=m.lots[i];
            for(int j=0;j<l.qty;j++) s.items.Add(new Unit{id=s.items.Count,sku=j==l.wrong?products.Length-1:l.sku,
                damaged=j==l.damage,lot=i,cell=l.cell,place=s.invoice?Place.Accepted:Place.Pending});
        }
        foreach(var l in m.stock)for(int j=0;j<l.qty;j++)
            s.items.Add(new Unit{id=s.items.Count,sku=l.sku,cell=l.cell,lot=-1,place=Place.Shelf});
    }
    public IEnumerable<Unit> LotUnits(int i)=>s.items.Where(u=>u.lot==i);
    public IEnumerable<Unit> Shelf(int c)=>s.items.Where(u=>u.place==Place.Shelf && u.cell==c);
    public IEnumerable<Unit> Cargo=>s.items.Where(u=>u.place==Place.Transit || u.place==Place.Picked);
    public int Used(int c)=>Shelf(c).Sum(u=>products[u.sku].places);
    public const int CartCapacity=8;
    public IEnumerable<Unit> Loose=>s.carryingParcel?Cargo.Concat(new[]{s.parcelCargo}):Cargo;
    public Unit Hand=>Loose.FirstOrDefault(u=>u.support==Support.Hands);
    public IEnumerable<Unit> OnCart=>Loose.Where(u=>u.support==Support.Trolley);
    public IEnumerable<Unit> OnFloor=>Loose.Where(u=>u.support==Support.Floor);
    public int Size(Unit u)=>u==s.parcelCargo?1:products[u.sku].places;
    public string Label(Unit u)=>u==s.parcelCargo?Pack.label:products[u.sku].sku;
    public int CartLoad=>OnCart.Sum(Size);
    public bool Free=>!s.cart && Hand==null;
    bool Refuse(string why){notice=why;bad=true;return false;}
    public bool Grip(bool push){
        if(push && Hand!=null)return Refuse("Сначала освободите руки.");
        s.cart=push;
        return Log("Тележка","Ручка",push?"Ведите тележку. E или C — отпустить.":"Тележка оставлена. Груз остаётся на платформе.");
    }
    public bool LoadCart(){
        var u=Hand;
        if(s.cart||u==null)return Refuse("Возьмите одну коробку в руки.");
        if(CartLoad+Size(u)>CartCapacity)return Refuse("Тележка заполнена. Коробка осталась в руках.");
        u.support=Support.Trolley;
        return Log("На тележку",Label(u),"На тележке "+CartLoad+" / "+CartCapacity+".");
    }
    public bool Lift(Unit u,bool fromCart){
        if(!Free || u==null || !(fromCart?OnCart:OnFloor).Contains(u))return Refuse("Освободите руки и подойдите к коробке.");
        u.support=Support.Hands;
        return Log(fromCart?"С тележки":"С пола",Label(u),"В руках "+Label(u));
    }
    public bool PutDown(float x,float z,float yaw){
        var u=Hand;
        if(s.cart||u==null)return Refuse("В руках нет коробки.");
        u.x=x;u.z=z;u.yaw=yaw;u.support=Support.Floor;
        return Log("На пол",Label(u),"Коробка оставлена. Q рядом с ней — поднять.");
    }
    public void Rolled(){
        if(!s.cart || s.phase!=Phase.Storage)return;
        foreach(var u in OnCart)u.deliveredByCart=true;
    }
    public int Remaining=>s.items.Count(x=>x.place==Place.Pending);
    public int Waiting=>s.items.Count(x=>x.place==Place.Accepted || x.place==Place.Transit);
    public Order Job=>m.orders[s.index];
    public Parcel Pack=>s.parcels[s.index];
    public int Count(int order,Line l)=>s.items.Count(x=>x.order==order && x.sku==l.sku && x.cell==l.cell);
    public int Correct(int i)=>m.orders[i].lines.Sum(l=>Math.Min(l.qty,Count(i,l)));
    public int Required=>m.orders.Sum(o=>o.Total);
    public int Accurate=>Enumerable.Range(0,m.orders.Length).Sum(Correct);
    public string Accuracy=>Required==0?"не применимо":(100f*Accurate/Required).ToString("0.#")+"%";
    public string Occupancy=>m.bins.Length==0?"не применимо":(100f*Enumerable.Range(0,m.bins.Length).Sum(Used)/m.bins.Sum(b=>b.capacity)).ToString("0.#")+"%";
    public int Precision=>Math.Max(0,40-s.errors*5);
    public int Sequence=>Math.Max(0,20-s.sequence*5);
    public int Storage=>Math.Max(0,20-s.storage*5);
    public int Speed=>m.limit==0 || s.elapsed<=m.limit*70/100f?20:s.elapsed<=m.limit*85/100f?15:s.elapsed<=m.limit?10:0;
    public int Score=>Precision+Sequence+Storage+Speed;
    public int Stars=>!won?0:Score>=90 && !s.items.Any(u=>u.place==Place.Issue)?3:Score>=75?2:1;
    public bool Exact(int i)=>Correct(i)==m.orders[i].Total && s.items.Count(u=>u.order==i)==m.orders[i].Total;
    public string Status(int i){
        var p=s.parcels[i];
        return p.sent?"Отгружен":p.label!=""?"Упакован":p.verified?"Проверен":Exact(i)?"Собран":p.opened?"В сборке":"Новый";
    }
    public void Tick(float dt){
        if(ended)return;
        s.elapsed+=dt;
        if(m.limit>0 && s.elapsed>=m.limit){
            s.elapsed=m.limit;
            Fail("Время истекло. "+new[]{"Поставка не подтверждена.","Осталось разместить коробок — "+Waiting+".","Не все заказы упакованы.","Не все заказы отгружены."}[(int)s.phase]);
        }
    }
    void Fail(string why){ended=true;reason=why;}
    bool Log(string type,string obj,string text,int penalty=0){
        notice=text;bad=penalty>0;
        if(bad){s.errors++;if(penalty==2)s.sequence++;if(penalty==3)s.storage++;if(s.phase==Phase.Receipt)s.receipt++;}
        s.events.Add(new Entry{time=s.elapsed,type=type,target=obj,result=bad?"Отказ":text,error=bad?text:""});
        return !bad;
    }
    public bool Early(string obj,string text)=>Log("Порядок",obj,text,2);
    void Step(){
        if(s.phase==m.finish){won=ended=true;return;}
        s.phase++;s.index=0;
        Checkpoint();
    }
    void Checkpoint(){if(m.limit>0){s.stage++;save=true;}}
    public void Invoice(){s.invoice=true;Log("Накладная","Поставка","Сверьте маркировку каждой коробки.");}
    public bool Scan(int i){
        if(!s.invoice || s.phase!=Phase.Receipt)return Early("Поставка","Сначала откройте накладную.");
        var l=m.lots[i];var u=LotUnits(i).FirstOrDefault(x=>x.place==Place.Pending);
        if(u==null)return Log("Скан",l.id,"Все этикетки уже считаны.");
        bool wrong=u.sku!=l.sku;
        u.place=wrong||u.damaged?Place.Issue:Place.Checked;
        string msg=wrong?"Артикул не совпадает. Внесите в акт.":u.damaged?"Повреждена упаковка. Внесите в акт.":"Маркировка совпадает. Упаковка цела.";
        if(Remaining==0)Checkpoint();
        return Log("Скан",l.id+" / "+products[u.sku].sku,msg);
    }
    public bool Approve(int i,bool act){
        var l=m.lots[i];var units=LotUnits(i);
        if(!s.invoice || units.Any(u=>u.place==Place.Pending))return Early(l.id,"Проверьте все коробки партии.");
        if(s.approved[i])return true;
        bool issue=units.Any(u=>u.place==Place.Issue);
        if(issue!=act)return Log("Сверка",l.id,issue?"Есть расхождение. Оформите акт.":"Расхождений нет. Подтвердите количество.",1);
        foreach(var u in units.Where(u=>u.place==Place.Issue))u.place=Place.Rejected;
        s.approved[i]=true;
        return Log("Сверка",l.id,issue?"Акт составлен. Брак исключён из приёмки.":"Количество подтверждено.");
    }
    public bool Accept(){
        if(s.phase!=Phase.Receipt || !s.invoice || Remaining>0)return Early("Приёмка","Сначала отсканируйте всю поставку.");
        if(s.items.Any(u=>u.place==Place.Issue)){
            Fail("Приёмка подтверждена без акта о критическом расхождении.");
            return Log("Приёмка","Акт",reason,1);
        }
        if(s.approved.Any(v=>!v))return Early("Приёмка","Подтвердите каждую строку накладной.");
        foreach(var u in s.items.Where(x=>x.place==Place.Checked)){u.place=Place.Accepted;s.processed++;}
        Step();
        return Log("Приёмка","Поставка","Принято коробок — "+s.processed+".");
    }
    public bool Take(int i){
        if(s.phase!=Phase.Storage)return Early("Груз","Размещение пока недоступно.");
        if(!Free)return Refuse("Сначала освободите руки.");
        var u=LotUnits(i).FirstOrDefault(x=>x.place==Place.Accepted);
        if(u==null)return Refuse("Паллет пуст.");
        u.place=Place.Transit;u.support=Support.Hands;
        return Log("В руки",m.lots[i].id,Label(u)+"   /   "+m.bins[u.cell].address);
    }
    public string Problem(int cell,Unit[] units){
        var bin=m.bins[cell];
        if(Used(cell)+units.Sum(u=>products[u.sku].places)>bin.capacity)return "Ячейка заполнена. Недостаточно мест.";
        var all=Shelf(cell).Concat(units).Select(x=>products[x.sku]).ToArray();
        if(all.Any(p=>!bin.allowed.Contains(p.category)) || all.Any(p=>p.category==2)&&all.Any(p=>p.category!=2))
            return "Нарушено условие хранения. Несовместимые категории.";
        if(!bin.safe && all.Any(p=>p.fragile))return "Ячейка не подходит для хрупкого груза.";
        if(units.Any(u=>u.cell!=cell))return "Неверный адрес. Проверьте задание на размещение.";
        return "";
    }
    public bool Store(int c){
        string addr=m.bins[c].address;
        var u=Hand;
        if(s.phase!=Phase.Storage || s.cart || u==null || u.place!=Place.Transit)return Refuse("Возьмите коробку в руки.");
        if(m.id==0&&!s.cartUsed&&!u.deliveredByCart)return Refuse("В обучении перевезите первую коробку на тележке.");
        string problem=Problem(c,new[]{u});
        if(problem!="")return Log("Размещение",addr,problem,3);
        u.place=Place.Shelf;
        if(u.deliveredByCart)s.cartUsed=true;
        s.processed++;
        if(Waiting==0)Step();
        else if(!Cargo.Any() && m.start==Phase.Storage && !LotUnits(u.lot).Any(x=>x.place==Place.Accepted))Checkpoint();
        return Log("Размещение",addr,Label(u)+"   /   "+addr);
    }
    public void OpenOrder(){if(s.phase==Phase.Pick){Pack.opened=true;Log("Лист отбора",Job.id,"Заказ № "+Job.id+" открыт.");}}
    public bool Pick(int c,int sku){
        var addr=m.bins[c].address;
        if(s.phase!=Phase.Pick||!Pack.opened||Pack.verified)return Early(addr,"Откройте лист отбора в терминале.");
        if(!Free)return Refuse("Сначала освободите руки.");
        var u=Shelf(c).FirstOrDefault(x=>x.sku==sku);
        if(u==null)return Refuse("Проверьте остаток товара.");
        u.order=s.index;u.place=Place.Picked;u.support=Support.Hands;
        bool extra=Extra(u);
        return Log("Отбор",addr+" / "+Label(u),extra?"Лишний товар. Верните его в исходную ячейку клавишей R.":"В руках "+Label(u),extra?1:0);
    }
    public bool Extra(Unit u)=>!Job.lines.Any(l=>u.cell==l.cell&&u.sku==l.sku&&Count(s.index,l)<=l.qty);
    public bool Return(int c){
        var u=Hand;
        if(s.phase!=Phase.Pick||Pack.verified||s.cart||u==null||u.cell!=c)return Refuse("Возьмите товар в руки и подойдите к его ячейке.");
        u.order=-1;u.place=Place.Shelf;
        return Log("Возврат",m.bins[c].address,"Возвращено — "+Label(u));
    }
    public bool FromTable(int desk){
        if(s.phase!=Phase.Pick||Pack.verified||Pack.desk!=desk||!Free)return Refuse("Для возврата освободите руки и подойдите к своему столу.");
        var u=s.items.Where(x=>x.place==Place.Table&&x.order==s.index).OrderByDescending(Extra).FirstOrDefault();
        if(u==null)return Refuse("На столе нет товара.");
        u.place=Place.Picked;u.support=Support.Hands;
        return Log("Со стола",Job.id,Label(u)+"   /   "+m.bins[u.cell].address);
    }
    public bool Unload(int desk){
        var u=Hand;
        if(s.phase!=Phase.Pick||!Pack.opened||s.cart||u==null||u.place!=Place.Picked)return Refuse("Возьмите товар в руки.");
        if(Pack.desk>=0 && Pack.desk!=desk)return Early("Стол","Товар уже на столе № "+(Pack.desk+1));
        Pack.desk=desk;
        u.place=Place.Table;
        return Log("Выкладка",Job.id,"На столе "+Label(u));
    }
    public bool Verify(){
        if(s.phase!=Phase.Pick||!Exact(s.index)||Pack.desk<0||Cargo.Any())return Early("Сверка","На столе неполный заказ или лишний товар.");
        Pack.verified=true;
        return Log("Проверка",Job.id,"Заказ проверен. Выберите размер упаковки.");
    }
    public bool Seal(bool large){
        if(s.phase!=Phase.Pick||!Pack.verified||!Exact(s.index))return Early("Упаковка","Комплектность не подтверждена.");
        if(Job.lines.Sum(l=>products[l.sku].places*l.qty)>(large?m.large:m.small))return Log("Упаковка",Job.id,"Коробка мала. Выберите другой размер.",1);
        Pack.large=large;Pack.label="W-"+Job.id;
        foreach(var u in s.items.Where(u=>u.order==s.index))u.place=Place.Packed;
        s.processed+=Job.Total;
        Log("Маркировка",Job.id,"Напечатана этикетка "+Pack.label);
        if(s.index==m.orders.Length-1)Step();
        else {s.index++;if(m.start==Phase.Pick)Checkpoint();}
        return true;
    }
    public bool Collect(int desk){
        if(s.phase!=Phase.Dispatch || Pack.desk!=desk || Pack.label=="")return Early("Отгрузка","Заберите упакованный заказ с нужного стола.");
        if(!Free||s.carryingParcel)return Refuse("Упаковка уже снята со стола.");
        s.parcelCargo.support=Support.Hands;
        s.carryingParcel=true;return Log("Перевозка",Pack.label,"Ворота № "+Job.gate);
    }
    public bool Gate(int gate,bool confirm){
        if(s.phase!=Phase.Dispatch||!s.carryingParcel||s.cart||Hand!=s.parcelCargo||Pack.label=="")return Early("Ворота","Отгрузка невозможна. Доставьте упакованный заказ.");
        if(gate!=Job.gate)return Log("Ворота",gate.ToString(),"Неверные ворота. Нужны ворота № "+Job.gate+".",1);
        if(!confirm){
            if(Pack.scanned)return Log("Повтор",Pack.label,"Этикетка уже учтена.");
            Pack.scanned=true;return Log("Регистрация",Pack.label,"Этикетка считана. Подтвердите передачу.");
        }
        if(!Pack.scanned)return Early("Ворота","Сначала считайте этикетку.");
        Pack.sent=true;s.carryingParcel=false;
        foreach(var u in s.items.Where(u=>u.order==s.index))u.place=Place.Shipped;
        Log("Передача",Pack.label,"Заказ отгружен.");
        if(s.index==m.orders.Length-1)Step();else s.index++;
        return true;
    }
}
}
