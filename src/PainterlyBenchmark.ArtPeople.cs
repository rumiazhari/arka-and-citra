using Godot;
using System;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void BuildArtPerson(string name,Vector3 pos,float h,string coat)
    {
        var p=Group(name,pos);p.RotationDegrees=new Vector3(0,-35,0);
        // Separate source-authored clothing shells, anatomically proportioned, static pose only.
        var cloth=new Sculpt();var skin=new Sculpt();var shoes=new Sculpt();var hair=new Sculpt();var details=new Sculpt();
        float child=name=="Citra"?1.13f:1f;
        Vector3 V(float x,float y,float z)=>new(x*h,y*h,z*h);
        foreach(float side in new[]{-1f,1f}){
            var hip=V(side*.071f,.47f,0);
            var knee=V(side*.082f,.25f,side*.011f);
            var ankle=V(side*.09f,.08f,.016f);
            cloth.Tube(new[]{hip,knee,ankle},new[]{h*.066f,h*.048f,h*.035f},new Color("#758078"),10,.10f);
            shoes.Tube(new[]{V(side*.09f,.075f,-.025f),V(side*.09f,.045f,.022f),V(side*.09f,.042f,.102f)},new[]{h*.045f,h*.052f,h*.033f},new Color("#5c5b52"),10,.03f);
            var shoulder=V(side*.135f,.755f,0);
            var elbow=V(side*.175f,.60f,-.015f);
            var wrist=V(side*.165f,.46f,.035f);
            cloth.Tube(new[]{shoulder,elbow,wrist},new[]{h*.050f,h*.037f,h*.030f},Colors.White,10,.10f);
            skin.Tube(new[]{wrist,V(side*.164f,.425f,.046f)},new[]{h*.024f,h*.019f},Colors.White,8,.03f);
        }
        cloth.Tube(new[]{V(0,.46f,0),V(0,.54f,-.01f),V(0,.67f,0),V(0,.755f,0),V(0,.785f,0)},new[]{h*.115f,h*.105f,h*.128f,h*.13f,h*.066f},Colors.White,12,.07f);
        skin.Tube(new[]{V(0,.78f,0),V(0,.84f,0)},new[]{h*.038f,h*.04f},Colors.White,10);
        skin.Tube(new[]{V(0,.835f,0),V(0,.873f,.01f),V(0,.925f,0),V(0,.962f,-.006f)},new[]{h*.044f*child,h*.066f*child,h*.073f*child,h*.045f*child},Colors.White,12,.035f);
        hair.Tube(new[]{V(0,.915f,-.018f),V(0,.958f,-.013f),V(0,.995f,-.013f)},new[]{h*.075f*child,h*.069f*child,h*.035f},Colors.White,12,.09f);
        if(name!="Arka")hair.Tube(new[]{V(0,.925f,-.054f),V(0,.86f,-.075f),V(0,.80f,-.07f)},new[]{h*.059f,h*.051f,h*.028f},Colors.White,10,.11f);
        // Backpack, shoulder straps and jacket closure.
        var bag=new Sculpt();
        bag.Tube(new[]{V(0,.52f,-.12f),V(0,.58f,-.15f),V(0,.69f,-.15f),V(0,.76f,-.10f)},new[]{h*.072f,h*.089f,h*.090f,h*.05f},Colors.White,10,.12f);
        foreach(float s in new[]{-1f,1f})details.Tube(new[]{V(s*.09f,.74f,.062f),V(s*.082f,.65f,.112f),V(s*.072f,.55f,.088f)},new[]{h*.009f,h*.009f,h*.008f},Colors.White,5);
        details.Tube(new[]{V(0,.76f,.071f),V(0,.60f,.13f),V(0,.48f,.10f)},new[]{h*.005f,h*.006f,h*.005f},Colors.White,5);
        Authored(cloth,Vector3.Zero,coat,p,.57f);Authored(skin,Vector3.Zero,"#c3a083",p,.16f);
        Authored(shoes,Vector3.Zero,"#41483f",p,.7f);Authored(hair,Vector3.Zero,"#514638",p,.26f);
        Authored(bag,Vector3.Zero,name=="Citra"?"#a58d65":"#646957",p,.68f);Authored(details,Vector3.Zero,"#8c846c",p,.55f);
    }
}
