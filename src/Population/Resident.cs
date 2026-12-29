namespace ArkaAndCitra.Population;

public enum Hair { Bun, Wave, Pony, Crop, Curl, Peci, Hijab, Bob, Bald, Bowl, Long, Cap, Pixie, Braids, Buzz, Braid, Spikes, Fringe }
public enum Shirt { Blouse, Jacket, Polo, Work, Batik, Tee, Daster }
public enum Lower { Jeans, Shorts, Trousers, Sarong }
public enum Kit { Everyday, Satchel, Raincoat, WorkGloves }
public enum Condition { Well, Worn, Bandaged, Bruised, Underfed, Detached }
public enum Mood { Neutral, Happy, Exhausted, Anxious, Angry, Grieving, Frightened }
public enum Activity { Stand, Walk, Run, Sit, Crouch, Carry, Sweep, Fold }

// Sheet slots are stable asset IDs. Never derive identity from a translated name.
public sealed record Resident(int Id, string Name, int Age, string Home, string Role, string Note,
    int Cm, float Build, float Jaw, int Tone, Hair Hair, Shirt Top, Lower Bottom, string Dye,
    bool Sandals = true, bool Moustache = false, bool Beard = false)
{
    // Set for generated neighbours. The authored cast leaves it empty.
    public Rupa? Rupa { get; init; }
    public bool Wanita { get; init; } = Id is 0 or 2 or 6 or 7 or 9 or 11 or 13 or 15 or 18 or 19 or 20 or 24 or 26 or 29 or 31;
    public float Height => Cm * .01f;
    public string Sheet => $"res://assets/population/group{Id / 4}.webp";
    public static readonly Resident[] All =
    [
        new(0,"Kulsum",0,"Family","Mother · Protagonist","Arka and Citra call her Ma. Even when exhausted, she weighs what each choice teaches them.",168,1.02f,.96f,2,Hair.Bun,Shirt.Jacket,Lower.Trousers,"875848",false),
        new(1,"Arka",16,"Family","Son · Scout and co-driver","He remembers life before the outbreak. He wants more say in family decisions, but the weight of adult duties wears on him.",176,.89f,.91f,2,Hair.Wave,Shirt.Jacket,Lower.Jeans,"35686a",false),
        new(2,"Citra",7,"Family","Daughter · Spotter and tool runner","She can pick out useful scraps that adults miss. Familiar routines and a hug from Mom help her feel safe.",115,.94f,1.04f,1,Hair.Pony,Shirt.Jacket,Lower.Trousers,"cd9137",false),
        new(3,"Hendra",0,"Family","Father · Kulsum’s husband","The children call him Pa. His L300 doubles as the family van and his work vehicle. His notes fill the road atlas.",172,1.09f,1.05f,3,Hair.Crop,Shirt.Jacket,Lower.Trousers,"a44832",true,true),
        new(4,"Danang",0,"On the road","Mechanic · Optional companion","A former militia member skilled in engine repair and emergency care. His blunt advice can unsettle the family.",174,.93f,.84f,3,Hair.Curl,Shirt.Work,Lower.Jeans,"34455a",false,false,true),

        new(5,"Sutrisno",58,"Melati 01","Neighbourhood head","Keeps the water rota legible. Finds it hard to ask for a turn off.",165,1.18f,1.14f,3,Hair.Peci,Shirt.Batik,Lower.Sarong,"85563a",true,true),
        new(6,"Nuraini",47,"Melati 02","Corner shop owner","Extends credit quietly. Insists every jar goes back on its own shelf.",154,1.21f,1.12f,1,Hair.Hijab,Shirt.Blouse,Lower.Trousers,"854365"),
        new(7,"Lastri",72,"Melati 02","Retired midwife","Loves company over tea but needs a silent hour after lunch.",149,.87f,.85f,2,Hair.Bun,Shirt.Daster,Lower.Trousers,"257576"),
        new(8,"Bagus",35,"Bambu 03","Tyre repairer","Patches inner tubes by feel. Gives long answers to short questions.",171,.88f,.89f,4,Hair.Crop,Shirt.Tee,Lower.Shorts,"ae3f33",false),
        new(9,"Yuni",32,"Bambu 03","Laundry worker and mother","Trades children's clothes by size. Hates people folding her orders.",157,1.15f,1.09f,1,Hair.Bob,Shirt.Polo,Lower.Jeans,"629788"),
        new(10,"Marwan",68,"Kenanga 04","Former bus driver","Remembers every diversion. Refuses to ride with someone who rushes.",166,.89f,.92f,3,Hair.Bald,Shirt.Polo,Lower.Sarong,"727844",true,true,true),
        new(11,"Salma",15,"Kenanga 04","Student and tutor","Invents arithmetic games for neighbours. Freezes when adults watch.",155,.91f,.95f,2,Hair.Hijab,Shirt.Blouse,Lower.Trousers,"364876",false),
        new(12,"Bayu",8,"Bambu 03","Pupil","Draws maps on cartons. Wants his own route home even in company.",124,.96f,1.08f,2,Hair.Bowl,Shirt.Tee,Lower.Shorts,"b84035"),
        new(13,"Marta",39,"Jati 05","Porter and mother","Negotiates shared loads well. Keeps her own worries to herself.",164,1.13f,1.05f,4,Hair.Curl,Shirt.Blouse,Lower.Trousers,"764778",false),
        new(14,"Rudi",43,"Jati 05","Minibus mechanic","Teaches apprentices patiently. Borrows tools without remembering whose.",169,1.22f,1.16f,3,Hair.Crop,Shirt.Polo,Lower.Jeans,"c49537",false,true),
        new(15,"Rokayah",65,"Melati 01","Community health volunteer","Knows who needs a visit. Dislikes having visitors arrive unannounced.",151,1.2f,1.08f,1,Hair.Hijab,Shirt.Daster,Lower.Trousers,"547960"),
        new(16,"Fajar",19,"Bambu 06","Print shop apprentice","Letters signs on scrap boards. Redoes good work when nervous.",175,.85f,.88f,2,Hair.Long,Shirt.Tee,Lower.Jeans,"31745a"),
        new(17,"Ujang",51,"Bambu 06","Drainage crew foreman","Settles disputes with jokes. Won't take a shortcut on a wet roof.",163,1.07f,1.15f,3,Hair.Cap,Shirt.Work,Lower.Trousers,"3e6481",false),
        new(18,"Lilis",27,"Kenanga 07","Tailor","Cuts tiny patches from expensive offcuts. Avoids discussing prices.",153,.9f,.84f,0,Hair.Pixie,Shirt.Blouse,Lower.Jeans,"b1453c"),
        new(19,"Ika",10,"Jati 05","Pupil","Runs elaborate skipping tournaments. Changes the rules when bored.",134,.91f,.98f,4,Hair.Braids,Shirt.Tee,Lower.Shorts,"599dbe"),
        new(20,"Ratih",42,"Kenanga 07","Cooperative treasurer","Reads every receipt twice. Sings loudly while balancing the books.",158,1.05f,1.02f,2,Hair.Hijab,Shirt.Batik,Lower.Trousers,"c38b34",false),
        new(21,"Kusnadi",76,"Bambu 06","Retired schoolteacher","Repairs old readers. Wants children to tell him when he is wrong.",160,.83f,.82f,2,Hair.Crop,Shirt.Batik,Lower.Trousers,"334662"),
        new(22,"Dimas",14,"Melati 02","Student and stall helper","Can count change in a crowd. Will not call out to passing customers.",156,1.16f,1.14f,1,Hair.Buzz,Shirt.Tee,Lower.Shorts,"da7538"),
        new(23,"Wahyu",30,"Jati 08","Contract electrician","Labels every cable. Saves his easiest jobs for days he misses home.",178,.88f,.9f,3,Hair.Wave,Shirt.Polo,Lower.Trousers,"696d71",false,true),
        new(24,"Elis",54,"Jati 09","Rice stall cook","Stretches a pot of soto to feed late arrivals. Guards her recipe.",159,1.12f,1.1f,4,Hair.Braid,Shirt.Daster,Lower.Trousers,"a23e3a"),
        new(25,"Yos",25,"Jati 09","Day labourer","Makes up songs while hauling sand. Prefers to eat alone.",173,.95f,.93f,4,Hair.Curl,Shirt.Tee,Lower.Jeans,"364679",false),
        new(26,"Dewi",33,"Jati 08","Home seamstress and mother","Keeps a drawer of donated buttons. Finds bargaining exhausting.",155,1.04f,.99f,1,Hair.Hijab,Shirt.Blouse,Lower.Trousers,"b76175"),
        new(27,"Ilham",6,"Jati 08","Young learner","Names every gecko. Hides behind the door when guests first arrive.",111,.99f,1.12f,2,Hair.Spikes,Shirt.Polo,Lower.Shorts,"498252"),
        new(28,"Hamid",70,"Kenanga 10","Prayer room caretaker","Repairs sandal straps for neighbours. Grows impatient with committees.",162,1.14f,1.13f,2,Hair.Peci,Shirt.Work,Lower.Sarong,"457259",true,true),
        new(29,"Putri",23,"Kenanga 10","Pharmacy assistant","Draws clear labels for older readers. Takes corrections personally.",161,.9f,.87f,1,Hair.Fringe,Shirt.Blouse,Lower.Jeans,"447492",false),
        new(30,"Joko",49,"Melati 11","Mobile food vendor and father","Saves a seat for solitary diners. Keeps the radio too loud.",167,.84f,.85f,3,Hair.Bald,Shirt.Work,Lower.Trousers,"aa553c",true,false,true),
        new(31,"Tari",12,"Melati 11","Pupil and choir member","Memorises songs after one hearing. Never volunteers for solos.",144,.95f,1.03f,1,Hair.Bob,Shirt.Tee,Lower.Jeans,"c77c87")
    ];
}
