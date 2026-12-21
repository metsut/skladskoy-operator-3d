using System;
using System.Collections.Generic;
using System.Linq;

namespace Depot {
[Serializable] public class Campaign {
    public Product[] products;
    public Mission[] missions;
}
[Serializable] public class Product {
    public int id,category,places;
    public float kg;
    public string sku,name,dimensions;
    public bool fragile;
    public string Group => new[]{"Продукты","Напитки","Бытовая химия"}[category];
}
[Serializable] public class Line { public int sku,qty,cell; }
[Serializable] public class Lot : Line { public string id; public int wrong,damage; }
[Serializable] public class Bin {
    public string address;
    public int capacity;
    public int[] allowed;
    public bool safe;
}
[Serializable] public class Order {
    public string id;
    public int gate;
    public Line[] lines;
    public int Total => lines.Sum(x=>x.qty);
}
public enum Phase { Receipt, Storage, Pick, Dispatch }
[Serializable] public class Mission {
    public int id,width,depth,limit,tables,gates,small,large;
    public Phase start,finish;
    public string title,goal;
    public Lot[] lots;
    public Line[] stock;
    public Bin[] bins;
    public Order[] orders;
}
public enum Place { Pending, Checked, Issue, Rejected, Accepted, Transit, Shelf, Picked, Table, Packed, Shipped }
public enum Support { Hands, Trolley, Floor }
[Serializable] public class Unit {
    public Support support;
    public float x,z,yaw;
    public bool deliveredByCart;
    public int id,sku,lot,cell,order=-1;
    public bool damaged;
    public Place place;
}
[Serializable] public class Entry {
    public string type,target,result,error;
    public float time;
}
[Serializable] public class Parcel {
    public bool opened,verified,large,scanned,sent;
    public int desk=-1;
    public string label="";
}
[Serializable] public class Snapshot {
    public int mission,index,errors,sequence,storage,receipt,processed,stage;
    public float elapsed;
    public Phase phase;
    public bool invoice,carryingParcel,cart,arrived,parked,cartUsed;
    public bool hasPose; public float px,pz,heading,tilt;
    public float cartX,cartZ,cartYaw;
    public Unit parcelCargo=new Unit{id=-1,sku=-1};
    public bool[] approved;
    public Parcel[] parcels;
    public List<Entry> events=new List<Entry>();
    public List<Unit> items=new List<Unit>();
}
[Serializable] public class Profile {
    public int unlocked;
    public bool launched;
    public int[] best=new int[5],stars=new int[5];
    public Snapshot checkpoint;
    public void ValidateCheckpoint(Campaign data){
        var cp=checkpoint;
        if(cp==null)return;
        if(cp.stage<=0 || cp.mission<0 || !CanPlay(cp.mission) || cp.mission>=data.missions.Length){
            checkpoint=null;return;
        }
        var mission=data.missions[cp.mission];
        int expected=mission.stock.Sum(l=>l.qty)+mission.lots.Sum(l=>l.qty);
        if(cp.items==null || cp.items.Count!=expected || cp.items.Any(u=>u==null) ||
           cp.items.Select(u=>u.id).Distinct().Count()!=expected || cp.approved==null ||
           cp.approved.Length!=mission.lots.Length || cp.parcels==null ||
           cp.parcels.Length!=mission.orders.Length || cp.index<0 ||
           cp.index>=Math.Max(1,mission.orders.Length) || cp.phase<mission.start ||
           cp.phase>mission.finish || cp.elapsed<0 || mission.limit>0 && cp.elapsed>=mission.limit)
            checkpoint=null;
    }
    public bool CanPlay(int id) => id>=0 && id<=unlocked && id<best.Length;
    public void Win(Shift game){
        int i=game.m.id;
        if(!game.won || !CanPlay(i))return;
        best[i]=Math.Max(best[i],game.Score);
        stars[i]=Math.Max(stars[i],game.Stars);
        unlocked=Math.Max(unlocked,Math.Min(best.Length-1,i+1));
        if(checkpoint!=null && checkpoint.mission==i)checkpoint=null;
    }
}
}
