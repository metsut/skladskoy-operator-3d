using UnityEngine;
using System.Collections.Generic;
using B=UnityEngine.HumanBodyBones;
namespace Depot {
public class Footsteps:MonoBehaviour {
    public Warehouse site;
    Animator body;
    sealed class Grip {
        readonly Transform wrist;
        readonly Transform[] joints=new Transform[15];
        readonly Quaternion[] parcel=new Quaternion[15],bar=new Quaternion[15];
        readonly Quaternion barPalm,parcelPalm;
        public Grip(Animator animator,Dictionary<Transform,Matrix4x4> rest,int side){
            wrist=animator.GetBoneTransform(side<0?B.LeftHand:B.RightHand);
            B start=side<0?B.LeftThumbProximal:B.RightThumbProximal;
            for(int i=0;i<15;i++)joints[i]=animator.GetBoneTransform((B)((int)start+i));
            Vector3 Position(Transform t)=>rest[t].MultiplyPoint3x4(Vector3.zero);
            var knuckles=(Position(joints[3])+Position(joints[6])+Position(joints[9])+Position(joints[12]))*.25f;
            var width=Position(joints[3])-Position(joints[12]);
            var neutral=Quaternion.LookRotation(knuckles-Position(wrist),width);

            var reach=Quaternion.LookRotation(new Vector3(-side*.126f,.04f,1),Vector3.up)*Quaternion.Inverse(neutral);
            var wrap=Quaternion.LookRotation(new Vector3(0,-.17f,1),Vector3.left*side)*Quaternion.Inverse(neutral);
            parcelPalm=reach*rest[wrist].rotation;
            barPalm=wrap*rest[wrist].rotation;
            for(int i=0;i<15;i++){
                var bind=rest[joints[i]].rotation;
                var line=i%3==2 ? Position(joints[i])-Position(joints[i-1]) : Position(joints[i+1])-Position(joints[i]);
                float spread=(2.5f-i/3)*.10f;
                Vector3 onBox=i<3 ? new Vector3(side*.04f,1.2f,1) : new Vector3(side*(i%3==2 ? -.07f : -.035f),spread,1);
                Vector3 onHandle=i<3 ? new Vector3(-side*.21f,-1,i==0?-.44f:i==1?-.06f:.65f) :
                    i%3==0 ? new Vector3(0,-1,.47f) : i%3==1 ? new Vector3(0,-1,-.38f) : new Vector3(0,-.15f,-1);
                parcel[i]=Quaternion.FromToRotation(reach*line,onBox)*reach*bind;
                bar[i]=Quaternion.FromToRotation(wrap*line,onHandle)*wrap*bind;
            }
        }
        public void Pose(Quaternion frame,bool cart){
            wrist.rotation=frame*(cart?barPalm:parcelPalm);
            var target=cart?bar:parcel;
            for(int i=0;i<15;i++)joints[i].rotation=frame*target[i];
        }
    }
    Grip left,right;
    SkinnedMeshRenderer skin;
    int blink=-1;
    float blinkTime=-2.9f,lookYaw,lookPitch;
    public Quaternion sight;
    public bool HasHandPoses=>left!=null&&right!=null;
    void Awake(){
        body=GetComponent<Animator>();
        if(!body || !body.isHuman)return;
        skin=GetComponentInChildren<SkinnedMeshRenderer>(true);
        if(!skin || !skin.sharedMesh)return;
        blink=skin.sharedMesh.GetBlendShapeIndex("Blink");
        var bones=skin.bones;
        var bind=skin.sharedMesh.bindposes;
        var map=new Dictionary<Transform,Matrix4x4>();
        for(int i=0;i<bones.Length;i++)map[bones[i]]=bind[i].inverse;
        if(!map.ContainsKey(body.GetBoneTransform(B.RightMiddleProximal)))return;
        left=new Grip(body,map,-1);
        right=new Grip(body,map,1);
    }
    void OnAnimatorIK(int layer){
        if(!site || !body.isHuman)return;
        bool pushing=site.Pushing;
        float weight=pushing||site.Carrying?1:0;
        if(body.speed>0){

            Vector3 local=transform.InverseTransformDirection(sight*Vector3.forward);
            float yaw=local.z<-.30f?0:Mathf.Clamp(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg,-42,42);
            float pitch=Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(local.y,-1,1))*Mathf.Rad2Deg,-24,36);
            float rate=1-Mathf.Exp(-7*Time.deltaTime);
            lookYaw=Mathf.Lerp(lookYaw,yaw,rate);
            lookPitch=Mathf.Lerp(lookPitch,pitch+(site.Carrying?8:0),rate);
        }
        body.SetLookAtWeight(.68f,.03f,.71f,0,.62f);
        body.SetLookAtPosition(transform.TransformPoint(Vector3.up*1.63f+
            Quaternion.Euler(lookPitch,lookYaw,0)*Vector3.forward*3));
        for(int side=-1;side<=1;side+=2){
            var hand=side<0?AvatarIKGoal.LeftHand:AvatarIKGoal.RightHand;
            Vector3 point=pushing?site.cart.TransformPoint(side*.218f,1.109f,-.595f)
                                 :site.hand.TransformPoint(side*.222f,-.070f,-.115f);
            body.SetIKPositionWeight(hand,weight);
            body.SetIKPosition(hand,point);
            var hint=side<0?AvatarIKHint.LeftElbow:AvatarIKHint.RightElbow;
            body.SetIKHintPositionWeight(hint,weight*.58f);
            body.SetIKHintPosition(hint,transform.TransformPoint(side*.38f,1.12f,-.08f));
        }
    }
    void LateUpdate(){
        if(blink>=0&&body.speed>0){
            blinkTime+=Time.deltaTime;
            if(blinkTime>0){
                float t=blinkTime<.082f?blinkTime/.082f:(.208f-blinkTime)/.126f;
                skin.SetBlendShapeWeight(blink,Mathf.SmoothStep(0,100,t));
                if(blinkTime>=.208f)blinkTime=-3.28f-.94f*Mathf.Sin(Time.time*.93f);
            }
        }
        if(!site || left==null || (!site.Pushing && !site.Carrying))return;
        var frame=site.Pushing ? site.cart.rotation : site.hand.rotation;
        left.Pose(frame,site.Pushing);
        right.Pose(frame,site.Pushing);
    }
    public void OnFootstep(AnimationEvent e) {}
    public void OnLand(AnimationEvent e) {}
}
}
