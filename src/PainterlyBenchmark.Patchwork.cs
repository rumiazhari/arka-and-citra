using Godot;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // A front room and a later, narrower rear span interrupt the roof runs.
    private void RoofProfile(Lot lot)
    {
        void Bay(float begin,float length,string type,bool turn,float lift)
        {
            var n=Group("Span",new(turn?lot.W:0,lift,-begin),lot.Cap);
            if(turn)n.RotateY(Mathf.Pi/2);
            var section=lot with{W=turn?length:lot.W,D=turn?lot.W:length,Roof=type,Style=lot.Style+(turn?3:0)};
            section.Cap=n;
            Roof(section,turn,lift);
            if(lift>0)Box(new(lot.W/2,lift/2,-begin-length/2),new(lot.W,lift,length),lot.Paint,lot.Cap);
        }
        switch(lot.Id){
            case "Warung": case "TukangKayu": case "Paviliun": case "Teras": case "Jambu":
                // A lined box valley closes the gap beneath the old pitch and rear extension.
                var flashing=new Joinery();
                float joint=-lot.D*.61f;
                flashing.Plank(lot.W/2,.04f,joint-.131f,lot.W-.02f,.065f,.276f);
                flashing.Plank(lot.W/2,.141f,joint-.021f,lot.W-.02f,.185f,.039f);
                flashing.Plank(lot.W/2,.109f,joint-.235f,lot.W-.02f,.104f,.028f);
                Place(flashing,"#818786",lot.Cap,kind:FinishKind.Zinc);
                Bay(0,lot.D*.61f,lot.Roof,false,.22f);
                Bay(lot.D*.61f+.24f,lot.D*.39f-.24f,"seng",true,0);
                break;
            case "Kost": case "Anggrek": case "Biru": case "Jahit": case "Tiga": case "Lurik":
                Bay(0,lot.D,lot.Roof,true,0);break;
            default:Roof(lot);break;
        }
    }

    private MeshInstance3D paving=null!;
    private void CheckPaving()
    {
        using var arrays=paving.Mesh.SurfaceGetArrays(0);
        var normals=arrays[(int)Godot.Mesh.ArrayType.Normal].AsVector3Array();
        Expect(normals.Length>100 && System.Array.TrueForAll(normals,n=>n.Y>.999f),
            $"upward gang paving normals {normals.Length/3} triangles");
    }

    private void LivedIn()
    {
        var home=lots[0].Levels[0].fittings;
        Pantry(home);
        WaterStand(lots[1].Levels[0].fittings,4.54f,-4.8f);
        var cabinet=new Joinery();var trim=new Joinery();var kitchen=new Joinery();
        // Rear kitchen with a tiled splashback, double burner, and wash basin.
        cabinet.Plank(2.64f,.46f,-7.27f,3.24f,.92f,.72f);
        Solid(home,new(2.64f,.46f,-7.27f),new(3.24f,.92f,.72f));
        kitchen.Plank(2.64f,.96f,-7.27f,3.35f,.083f,.81f);
        for(int i=0;i<16;i++)for(int j=0;j<4;j++)
            kitchen.Plank(1.13f+i*.2f,1.14f+j*.2f,-7.71f,.193f,.193f,.056f,(i+j)%4==0?"#6d9991":"#f1ecda");
        for(int j=0;j<5;j++){
            cabinet.Plank(1.36f+j*.64f,.45f,-6.89f,.585f,.78f,.056f,"#b2b18d");
            trim.Plank(1.36f+j*.64f,.73f,-6.84f,.16f,.032f,.044f);
        }
        trim.Plank(1.68f,1.02f,-7.27f,.86f,.044f,.47f);
        kitchen.Beam(new(1.7f,1,-7.57f),new(1.7f,1.43f,-7.57f),.032f);
        kitchen.Beam(new(1.7f,1.43f,-7.57f),new(1.7f,1.43f,-7.26f),.028f);
        foreach(float x in new[]{3.31f,3.83f})trim.Beam(new(x,1,-7.27f),new(x,1.09f,-7.27f),.206f,"#c6bfab",16);
        kitchen.Beam(new(3.31f,1.09f,-7.27f),new(3.31f,1.31f,-7.27f),.159f,"#b7bbb1",16);
        trim.Plank(3.31f,1.34f,-7.27f,.085f,.061f,.085f);
        cabinet.Plank(2.69f,2.16f,-7.52f,3.35f,.48f,.33f);
        for(int j=0;j<5;j++)kitchen.Plank(1.36f+j*.66f,2.16f,-7.34f,.62f,.43f,.056f,"#a6b9a5");
        Place(cabinet,"#a46f45",home,kind:FinishKind.Wood);
        Place(trim,"#3e4443",home);
        Place(kitchen,"#e4d8ba",home);

        var shop=lots[1].Levels[0].fittings;
        var produce=new Joinery();var racks=new Joinery();
        for(int j=0;j<3;j++){
            float x=1.06f+j*.52f;
            racks.Plank(x,.42f,-.48f,.5f,.79f,.53f);
            for(int k=0;k<4;k++)racks.Plank(x,.27f+k*.156f,-.198f,.48f,.099f,.077f,"#d3bc84");
            for(int k=0;k<12;k++){
                var p=new Vector3(x+R(-.17f,.17f),.81f+R(0,.088f),R(-.66f,-.31f));
                produce.Shape.Tube(new[]{p,p+Vector3.Up*.066f,p+Vector3.Up*.126f},new[]{.036f,.083f,.045f},
                    Shade(new[]{"#f5b63e","#c55536","#aabb59"}[j]),7);
            }
        }
        Solid(shop,new(1.58f,.43f,-.48f),new(1.55f,.86f,.54f));
        Place(racks,"#855938",shop,kind:FinishKind.Wood);
        Place(produce,"#f9d290",shop);
        var lane=new Joinery();
        // Running bond with brick shoulders and clipped corners. Sample both
        // ends on the same centreline so paving wraps around the bends.
        var moss=new Sculpt();
        void Paver(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint){
            // The side alleys swap the along/across axes of the main lane.
            if((c-a).Cross(b-a).Y<0)lane.Shape.FlatQuad(d,c,b,a,tint);
            else lane.Shape.FlatQuad(a,b,c,d,tint);
        }
        void Path(float start,float end,System.Func<float,Vector3> centre,Vector3 across,int rows){
            for(int row=0;row<rows;row++){
                bool edge=row==0||row==rows-1;
                float step=edge?.22f:.36f;
                for(float t=start+(row%2)*step*.5f;t<end;t+=step){
                    float offset=(row-rows*.5f)*.185f;
                    var a=centre(t)+across*offset;
                    var b=centre(t+step-.014f)+across*offset;
                    var u=(b-a).Normalized()*.024f;
                    var v=across*.171f;
                    int lot=(int)System.MathF.Floor(t/2.7f), index=(int)System.MathF.Floor(t/step);
                    float batch=Fleck(lot,row/3,rows);
                    bool patch=batch>.81f;
                    var c=Shade(edge?(batch<.4f?"#96765a":"#ab8965"):
                        patch?"#887e69":batch<.32f?"#b6b39a":"#999e93",.11f);
                    // Inset cement repairs share the old brick bed.
                    if(patch)u*=.18f;
                    else u*=.55f+.65f*Fleck(index,row,rows);
                    if(!edge && Fleck(index,row,rows+2)<.035f)c=c.Darkened(.26f);
                    // Cull whole pavers crossing a surveyed wall or drain.
                    if(lots.Exists(l=>{
                        var local=l.Root.ToLocal((a+b+v)*.5f);
                        return local.X>-.21f && local.X<l.W+.21f && local.Z> -l.D-.21f && local.Z<.76f;
                    }))continue;
                    Paver(a+u,b-u,b+v-u,a+v+u,c);
                    Paver(a+v*.13f,a+u,a+v+u,a+v*.87f,c.Darkened(.13f));
                    Paver(b-u,b+v*.13f,b+v*.87f,b+v-u,c.Darkened(.09f));
                    if(edge&&Sin(t*2+row)>.46f){
                        var root=a+across*(row==0?-.025f:.2f);
                        for(int j=0;j<5;j++)
                            moss.Leaf(root,root+new Vector3(R(-.09f,.09f),R(.035f,.14f),R(-.09f,.09f)),.019f,Shade("#96a854"));
                    }
                }
            }
        }
        Path(-26,26,x=>new(x,.006f,x< -12?(x+12)*.205f+.19f:x<4?.53f:.53f-(x-4)*.045f),Vector3.Back,9);
        Path(-21,-.55f,z=>new(5.72f+.27f*Sin(z*.44f),.007f,z),Vector3.Right,8);
        Path(1.53f,11.72f,z=>new(5.59f+.18f*Sin(z*.7f),.007f,z),Vector3.Right,7);
        Path(1.62f,10,z=>new(-12.55f+.12f*Cos(z),.007f,z),Vector3.Right,6);
        Authored(moss,Vector3.Zero,"#78864f",world);
        paving=Authored(lane.Shape,Vector3.Zero,"#999887",world,.52f,FinishKind.Concrete);
        paving.Name="GangConcretePavers"; GroundSurface(paving,GroundKind.Concrete,"#9e9987",-.12f);
    }
}
