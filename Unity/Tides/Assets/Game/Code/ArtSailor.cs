#pragma warning disable
using System;
using System.Collections.Generic;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>A person: pieces from ArtFigure, moved by recorded motions that are blended, with hands and feet set to their places and cloth that swings after.</summary>
public sealed class ArtSailor : Node3D
{
	// The first names are used by others: head for the eyes, wrists for held things.
	public static readonly Var LABELS=A("Hips","Ribs","Head","Right arm","Right wrist","Left arm","Left wrist","Right leg","Right boot","Left leg","Left boot","Blink","Cutlass","Glove","Hat","Northstar","Right coat","Right hem","Left coat","Left hem","Hair","Hair tips","Sash","Plume");
	/// <summary>Bone that carries loads and the lute in front of the body.</summary>
	public static readonly Var CHEST="Belly";
	// Gesamtgröße, damit Augenhöhe und Türen passen.
	public const double STATURE=0.97;
	const float TURN=6.2831853f;
	public Var rig=(Var)new Skeleton3D();
	public Var mesh_instance;
	public Var phase=0.0;
	public Var play_time=0.0;
	public Var stride=0.0;
	public Var gait=0.0;
	public Var detail=0;
	public Var model_key="";
	// Schwimmen: Körperlage (Hüftneigung), Zugphase und Mischung Wassertreten ↔ Schwimmzug.
	public Var swim_pitch=0.0;
	public Var stroke=0.0;
	public Var paddle=0.0;
	// Ego-Perspektive: Kopf und Hut ausgeblendet.
	public Var ego=false;
	public Var handgun=false;
	// Inselbewohner: Last in beiden Armen, Winken und Blickrichtung über jeder Tätigkeit.
	public Var carrying=false;
	public Var hail=0.0;
	public Var watch=0.0;
	public Var gaze=0.0;
	// Tempo über Grund in m/s, unter 0 aus dem Zustand geschätzt. Die Schritte folgen dem Tempo.
	public Var pace=-1.0;
	// Schankraum: Krug zum Mund führen (0..1), Tablett auf der linken Hand, was die Figur hält ("mug", "cloth").
	public Var sip=0.0;
	// Armdrücken: 1 = der eigene Arm drückt den anderen ganz hinunter, -1 = verloren.
	public Var strain=0.0;
	public Var serving=false;
	public Var holding="";
	public Var young=false;

	public static ArtSailor New()=>new ArtSailor();

	static int Bone(string n)=>Array.IndexOf(ArtFigure.bones,n);
	const int HIPS=0,RIBS=1,HEAD=2,R_ARM=3,L_ARM=5,R_LEG=7,R_BOOT=8,L_LEG=9,L_BOOT=10,BLINK=11,CUTLASS=12,GLOVE=13,HAT=14,GUN=15,R_COAT=16,R_HEM=17,L_COAT=18,L_HEM=19,HAIR=20,TIPS=21,SASH=22,PLUME=23;
	static int BELLY,SPINE,NECK,R_FORE,R_HAND,L_FORE,L_HAND,R_SHIN,L_SHIN,R_BACK,R_BACK_HEM,L_BACK,L_BACK_HEM,JAW;
	static bool[] upper;
	static int[] order,trunk;
	static F3 DOWN=new F3(0,-1,0),TOP=new F3(0,1,0),FORE=new F3(0,0,-1),EAST=new F3(1,0,0),WEST=new F3(-1,0,0);

	ArtFigure.Body body;
	Skeleton3D bones;
	F3[] off,at;
	F4[] turn,whole;
	readonly F4[] sum=new F4[64];

	sealed class Track { public ArtFigure.Clip clip; public float low,high,time,wish_low,wish_high; }
	readonly Dictionary<string,Track> tracks=new Dictionary<string,Track>();
	// One motion that runs over all others once: a blow, a roll, a landing.
	ArtFigure.Clip shot,next;
	float shot_time,shot_speed=1,shot_low,shot_high,shot_fade,shot_end;
	bool shot_legs;
	float clock,quarrel,last_act,fell,squash,squash_speed,whirl,heading,walk_mix,sprint_mix,talk;
	int last_state,last_swing=-1;
	bool started;
	F3 motion;
	F3 spot=new F3(float.NaN,0,0);
	readonly float[] sway=new float[14],speed=new float[14];

	static void Learn()
	{
		ArtFigure.Ready();
		if(upper!=null)return;
		BELLY=Bone("Belly");SPINE=Bone("Spine");NECK=Bone("Neck");R_FORE=Bone("Right forearm");R_HAND=Bone("Right hand");L_FORE=Bone("Left forearm");L_HAND=Bone("Left hand");
		R_SHIN=Bone("Right shin");L_SHIN=Bone("Left shin");R_BACK=Bone("Right back");R_BACK_HEM=Bone("Right back hem");L_BACK=Bone("Left back");L_BACK_HEM=Bone("Left back hem");JAW=Bone("Jaw");
		trunk=new[]{BELLY,SPINE,RIBS,NECK};
		int n=ArtFigure.bones.Length;
		// Parents before children.
		var l=new List<int>();
		while(l.Count<n)for(int i=0;i<n;i++)if(!l.Contains(i)&&(ArtFigure.parents[i]<0||l.Contains(ArtFigure.parents[i])))l.Add(i);
		order=l.ToArray();
		var u=new bool[ArtFigure.moved.Length];
		for(int i=0;i<u.Length;i++){
			string s=ArtFigure.bones[ArtFigure.moved[i]];
			u[i]=!(s=="Hips"||s.EndsWith("leg")||s.EndsWith("shin")||s.EndsWith("boot")||s.EndsWith("toes"));
		}
		upper=u;
	}

	public Var setup(Var studio,Var look)=>setup(studio,look,A(-1,-1,-1),((Var)0));
	public Var setup(Var studio,Var look,Var gear)=>setup(studio,look,gear,((Var)0));
	public Var setup(Var studio,Var look,Var gear,Var lod)
	{
		lod=toint(lod);
		Learn();
		detail=lod;
		name="Mariner";
		body=look.size()>8&&look[8].I==1?ArtFigure.woman:ArtFigure.man;
		model_key="hero/"+str(look)+str(gear)+str(lod);
		rig.name_="Rig";
		rig.scale_=Vector3.ONE*STATURE;
		add_child(rig);
		bones=(Skeleton3D)rig.O_;
		int n=ArtFigure.bones.Length;
		off=new F3[n];at=new F3[n];turn=new F4[n];whole=new F4[n];
		for(int i=0;i<n;i++){
			int up=ArtFigure.parents[i];
			F3 p=body.at[i];
			off[i]=up<0?p:Q.Sub(p,body.at[up]);
			bones.add_bone(ArtFigure.bones[i]);
			if(up>=0)bones.set_bone_parent(i,up);
			F4 t=body.turn[i];
			turn[i]=t;
			bones.Rest(i,off[i],t);
		}
		bones.Posed();
		if(!T(studio.cache.has(model_key))){
			{Var t1_=studio.cache;t1_[model_key]=Model(studio,look,gear,(int)lod.I);}
			studio.touches.append(model_key);
			if(studio.touches.size()>52)studio.cache.erase(studio.touches.pop_front());
		}
		mesh_instance=ArtForge.render(rig,studio.cache[model_key],"Costume",lod==0);
		mesh_instance.skin=rig.create_skin_from_rest_transforms();
		mesh_instance.skeleton=str("..");
		mesh_instance.custom_aabb=Box3(Vec3(-1.85,-0.8,-1.74),Vec3(3.7,3.8,3.48));
		phase=fmod(get_instance_id()%2141*0.037,TAU);
		play_time=phase;
		clock=phase.S;
		pose(0.001,0,0,0,false);
		return default;
	}

	static F4 Dye(Var c)=>new F4(c.X_,c.Y_,c.Z_,1);

	Var Model(Var studio,Var l,Var gear,int lod)
	{
		int skin=(int)l[0].I,hair=(int)l[1].I,hat=(int)l[2].I,outfit=(int)l[3].I,cloth=(int)l[4].I,accent=(int)l[5].I,beard=(int)l[6].I,hairdo=(int)l[7].I;
		var d=new F4[ArtFigure.SLOTS];
		Var coat=Col(SimBook.COLORS[cloth]),sash=Col(SimBook.COLORS[accent]);
		d[ArtFigure.FIXED]=new F4(1,1,1,1);
		d[ArtFigure.SKIN]=Dye(Col(SimBook.SKINS[skin]));
		d[ArtFigure.HAIRY]=Dye(Col(SimBook.HAIR[hair]));
		d[ArtFigure.COAT]=Dye(coat);
		d[ArtFigure.ACCENT]=Dye(sash);
		// Light coats over a slightly darker shirt, so that both stay apart.
		d[ArtFigure.SHIRT]=Dye(cloth==6?Col("cdb896"):Col("f1e6cf"));
		d[ArtFigure.TROUSERS]=Dye(A(Col("4a3a32"),Col("5b5248"),Col("3a3f4c"),Col("6b5a44"))[(cloth+accent*3+skin)%4]);
		d[ArtFigure.LEATHER]=Dye(Col("6a4028"));
		d[ArtFigure.GOLD]=Dye(Col("f0b04a"));
		d[ArtFigure.STEEL]=Dye(gear[0]==13?Col("7fe3df"):Col("c8d4d8"));
		d[ArtFigure.FELT]=Dye(cloth==5?Col("4b2f28"):Col("2c2a33"));
		d[ArtFigure.LINING]=Dye(sash.darkened(0.12));
		d[ArtFigure.WOOD]=Dye(hat==5?Col("d9b566"):Col("6b4226"));
		if(gear[1]==11)d[ArtFigure.STEEL]=Dye(Col("7fb7a6"));
		var p=new List<string>{"bust","hands","eyes","brows","lids","trousers","boots"};
		bool coated=outfit==0||outfit==3;
		if(outfit==1){p.Add("jersey");p.Add("jersey_sleeves");p.Add("belt");if(accent%2==0)p.Add("sash");}
		else{
			p.Add("shirt");p.Add("sash");p.Add("belt");
			if(coated)p.Add(outfit==0?"coat":"admiral");
			else{p.Add("vest");p.Add("rolled");p.Add("forearms");}
			if(outfit!=3)p.Add("baldric_coat");
		}
		bool covered=hat!=2;
		p.Add("hair"+hairdo+(covered?"_hat":""));
		if(covered)p.Add("hat"+hat);
		if(hat==1||hairdo==2)p.Add("ring");
		if(beard>0)p.Add("beard"+beard);
		if(gear[1]==11){p.Add(outfit==1?"plate":"plate_coat");p.Add("pauldron");}
		if(gear[2]>=0)p.Add("charm");
		long blade=gear[0].I;
		p.Add(blade==13?"cutlass_star":blade==10?"cutlass_fine":"cutlass");
		if(blade>=0||outfit==0||outfit==2){p.Add("sheath");p.Add("hilt");}
		p.Add("pistol");
		Var m=ArtFigure.Join(body,p,d,lod);
		m.surface_set_material(0,studio.figure_mat);
		return m;
	}

	// ------------------------------------------------ motions
	Track Get(string name)
	{
		if(tracks.TryGetValue(name,out var t))return t;
		t=new Track{clip=ArtFigure.clips[name],time=clock%ArtFigure.clips[name].end};
		return tracks[name]=t;
	}
	void Want(string name,float low,float high){var t=Get(name);t.wish_low+=low;t.wish_high+=high;}
	void Want(string name,float w)=>Want(name,w,w);

	/// <summary>Starts a motion that runs once. legs: feet take part.</summary>
	void Play(string name,float from,float to,float fast,bool legs,string then=null)
	{
		shot=ArtFigure.clips[name];
		next=then==null?null:ArtFigure.clips[then];
		shot_time=from;shot_end=Math.Min(to,shot.end);shot_speed=fast;shot_legs=legs;shot_fade=0;
	}

	static float Toward(float a,float b,float s)=>a<b?Math.Min(a+s,b):Math.Max(a-s,b);
	static float Ease(float a,float b,float x){x=Math.Clamp((x-a)/(b-a),0,1);return x*x*(3-2*x);}
	static float Mix(float a,float b,float t)=>a+(b-a)*t;
	static float Sin(float x)=>MathF.Sin(x);

	// flow: x = Geschwindigkeit über Grund (m/s), y = Steig-/Sinkrate (m/s).
	public Var pose(Var dt,Var state,Var act,Var swing,Var armed)=>pose(dt,state,act,swing,armed,((Var)false),Vector2.ZERO);
	public Var pose(Var dt,Var state,Var act,Var swing,Var armed,Var preview)=>pose(dt,state,act,swing,armed,preview,Vector2.ZERO);
	public Var pose(Var dt,Var state,Var act,Var swing,Var armed,Var preview,Var flow)
	{
		Move((float)dt.R,(int)state.I,(float)act.R,(int)swing.I,armed.Ok,preview.Ok,flow.X_,flow.Y_);
		return default;
	}

	void Move(float dt,int state,float act,int swing,bool armed,bool preview,float across,float climb)
	{
		clock+=dt;
		play_time=clock;
		float w=clock,ph=(float)phase.R;
		bool far=detail.I>0,first=!started,mine=ego.Ok;
		bool moving=state==1||state==2,water=state==5||state==6,jump=state==3;
		bool gun=handgun.Ok&&!water&&state!=4&&state!=7&&state!=9&&state!=10;
		bool full=carrying.Ok||serving.Ok||holding.Str!="";
		if(act>0||state==7)quarrel=3.5f;else quarrel=Math.Max(0,quarrel-dt);
		bool sword=!gun&&!water&&state!=4&&state!=9&&state<10&&!serving.Ok&&(armed||act>0||shot!=null&&quarrel>0||preview);

		// Pace.
		float rate=(float)pace.R;
		if(rate<0)rate=state==2?8.7f:5.0f;
		rate/=(float)STATURE;
		gait=Toward((float)gait.R,moving?1:0,dt*(moving?8:5.5f));
		float go=(float)gait.R;
		walk_mix=first?Math.Clamp((rate-1.5f)/4.2f,0,1):Mix(walk_mix,Math.Clamp((rate-1.5f)/4.2f,0,1),1-MathF.Exp(-dt*7));
		sprint_mix=first?0:Mix(sprint_mix,Math.Clamp((rate-6.3f)/2.2f,0,1),1-MathF.Exp(-dt*6));
		var walk=ArtFigure.clips["Walk_Loop"];
		var trot=ArtFigure.clips["Jog_Fwd_Loop"];
		var dart=ArtFigure.clips["Sprint_Loop"];
		float leg=body.at[HIPS].y;
		float reach=Mix(Mix(walk.pace*walk.end,trot.pace*trot.end,walk_mix),dart.pace*dart.end,sprint_mix)*leg;
		float step=(float)stride.R;
		if(go>0)step+=dt*MathF.Min(MathF.Max(rate,0.6f)/reach,2.3f)*TURN;
		if(step>1000)step-=TURN*150;
		stride=step;
		float beat=step/TURN;

		// ------------------------------------------------ what the figure does
		foreach(var t in tracks.Values)t.wish_low=t.wish_high=0;
		float still=1-go;
		bool loaded=carrying.Ok;
		if(moving||go>0.01f&&!jump&&!water&&state<9){
			float a=(1-walk_mix)*(1-sprint_mix),b=walk_mix*(1-sprint_mix),c=sprint_mix;
			Want("Walk_Loop",a*go,a*go);
			Want("Jog_Fwd_Loop",b*go,b*go);
			Want("Sprint_Loop",c*go,c*go);
		}
		string rest="Idle_Loop";
		float quiet=0;
		if(moving){}
		else if(jump)rest="Jump_Loop";
		else if(water){}
		else if(state==7)rest="Sword_Idle";
		else if(state==10)rest="Crouch_Idle_Loop";
		else if(state==11)rest="TreeChopping_Loop";
		else if(state==19||state==20)rest="Sitting_Idle_Loop";
		else if(state==12)rest=Sin(w*0.37f+ph*2)>0.2f?"Sitting_Talking_Loop":"Sitting_Idle_Loop";
		else if(state==13)rest="Idle_Torch_Loop";
		else if(state==14)rest=Sin(w*0.21f+ph)>-0.2f?"Farm_Harvest":"Farm_PlantSeed";
		else if(state==15)rest=(int)(w/9+ph)%3==1?"Idle_TalkingPhone_Loop":"Idle_Talking_Loop";
		else if(state==16)rest="Dance_Loop";
		else if(state==0&&quarrel>0&&sword&&!preview)rest="Sword_Idle";
		else if(state==0&&!sword&&!gun&&!full&&hail.R<=0){
			// Now and then the arms are folded or the figure looks around.
			quiet=Ease(0.25f,0.55f,Sin(w*0.19f+ph*1.7f));
		}
		if(rest=="Idle_TalkingPhone_Loop")rest="Idle_Talking_Loop";
		if(water){
			paddle=Toward((float)paddle.R,Math.Clamp((across-0.25f)/1.2f,0,1),dt*2.4f);
			float p=(float)paddle.R;
			Want("Swim_Idle_Loop",1-p);
			Want("Swim_Fwd_Loop",p);
		}
		else{
			Want(rest,still*(1-quiet)+(moving?0:0.001f));
			if(quiet>0)Want("Idle_FoldArms_Loop",still*quiet);
		}
		// Arms that do something of their own while the legs walk.
		float hand=0;
		string upon=null;
		if(gun){upon="Pistol_Aim_Neutral";hand=moving&&!mine?0.85f:1;}
		else if(loaded){upon="Walk_Carry_Loop";hand=1;}
		else if(sword&&moving&&quarrel>0){upon="Sword_Idle";hand=0.35f*(1-sprint_mix);}
		float glide=1-MathF.Exp(-dt*(jump||water?9:moving?12:8));
		if(first)glide=1;
		float low=0,high=0;
		foreach(var t in tracks.Values){
			if(upon!=null)t.wish_high*=1-hand;
		}
		if(upon!=null)Want(upon,0,hand);
		foreach(var t in tracks.Values){
			t.low+=(t.wish_low-t.low)*glide;
			t.high+=(t.wish_high-t.high)*glide;
			if(t.low<0.004f&&t.wish_low<=0)t.low=0;
			if(t.high<0.004f&&t.wish_high<=0)t.high=0;
			low+=t.low;high+=t.high;
		}
		low=MathF.Max(low,1e-4f);high=MathF.Max(high,1e-4f);
		int wide=ArtFigure.moved.Length;
		Array.Clear(sum,0,wide);
		F3 hips=default;
		stroke=(float)stroke.R+dt*(water?Mix(1.9f,3.1f+0.9f*Math.Clamp(across/3.9f,0,1.6f),(float)paddle.R):0);
		foreach(var t in tracks.Values){
			var c=t.clip;
			bool pacing=c==walk||c==trot||c==dart;
			if(c.name=="Swim_Fwd_Loop")t.time=(float)stroke.R/TURN*c.end;
			else t.time+=dt*(c.name=="TreeChopping_Loop"?0.72f:1);
			if(t.time>4000)t.time-=c.end*MathF.Floor(t.time/c.end);
			if(t.low<=0&&t.high<=0)continue;
			ArtFigure.Add(c,pacing?(beat+c.front)*c.end:t.time,true,t.low/low,t.high/high,sum,upper,ref hips);
		}
		for(int m=0;m<wide;m++)turn[ArtFigure.moved[m]]=Q.Norm(sum[m]);

		// ------------------------------------------------ blows, rolls, landings
		if(act>last_act+0.04f&&act>0.05f&&!water){
			if(gun)Play("Pistol_Shoot",0.02f,0.5f,1.25f,false);
			else{
				int k=((swing%3)+3)%3;
				if(k==0)Play("Sword_Regular_A",0.05f,0.43f,1.25f,!moving,"Sword_Regular_A_Rec");
				else if(k==1)Play("Sword_Regular_B",0.05f,0.53f,1.45f,!moving,"Sword_Regular_B_Rec");
				else Play("Sword_Attack",0.22f,1.25f,1.75f,!moving);
			}
		}
		last_act=act;
		if(state==8&&last_state!=8&&!mine)Play("Roll",0.10f,1.12f,1.9f,true);
		if(jump)fell=MathF.Min(fell,climb);
		else if(fell<-0.5f){
			if(!water){
				squash_speed=Math.Clamp(fell,-10,-2)*0.22f;
				if(fell<-4&&!moving&&shot==null)Play("Jump_Land",0.05f,0.75f,1.2f,true);
			}
			fell=0;
		}
		if(shot!=null&&(water||jump&&shot_legs))shot_end=MathF.Min(shot_end,shot_time);
		if(shot!=null){
			shot_time+=dt*shot_speed;
			bool over=shot_time>=shot_end;
			if(over&&next!=null&&!water){shot=next;next=null;shot_time=0;shot_end=shot.end*0.8f;shot_speed=1.35f;over=false;}
			float left=(shot_end-shot_time)/shot_speed;
			shot_fade=over?Toward(shot_fade,0,dt*6):Toward(shot_fade,left<0.16f&&next==null?0.25f:1,dt*(left<0.16f&&next==null?5:16));
			if(over&&shot_fade<=0)shot=null;
			else{
				float legs=shot_legs&&!mine?shot_fade*(moving&&shot.name!="Roll"?1-go:1):0;
				Array.Clear(sum,0,wide);
				F3 h=default;
				ArtFigure.Add(shot,shot_time,false,1,1,sum,upper,ref h);
				float e=shot_fade*shot_fade*(3-2*shot_fade),g=legs*legs*(3-2*legs);
				for(int m=0;m<wide;m++){
					float k=upper[m]?e:g;
					if(k>0){int i=ArtFigure.moved[m];turn[i]=Q.Mix(turn[i],Q.Norm(sum[m]),k);}
				}
				hips.x=Mix(hips.x,h.x,g);hips.y=Mix(hips.y,h.y,g);
				hips.z=Mix(hips.z,0,g);
			}
		}
		if(mine&&!water){
			// The eye stays level in first person, so the chest must not bend into the view.
			foreach(int i in trunk)turn[i]=Q.Mix(turn[i],Q.ONE,0.65f);
			turn[HIPS]=Q.Mix(turn[HIPS],Q.ONE,0.5f);
		}
		for(int k=0;k<2;k++){
			squash_speed+=(-squash*150-squash_speed*15)*MathF.Min(dt,0.04f)*0.5f;
			squash=Math.Clamp(squash+squash_speed*MathF.Min(dt,0.04f)*0.5f,-0.26f,0.05f);
		}

		// ------------------------------------------------ hips
		F3 place=new F3(body.at[HIPS].x+hips.x*leg,body.at[HIPS].y+hips.y*leg,hips.z*leg*(moving?1:0.5f)+body.at[HIPS].z);
		bool plant=false;
		F3 sole_r=default,sole_l=default;
		if(water){
			float p=(float)paddle.R;
			bool under=state==6;
			float want=under?-Math.Clamp(climb/2.5f,-1,1)*0.8f*MathF.Max(p,0.5f):0;
			// Kept for the camera: the slope of the trunk, upright 0, flat -1.5.
			float lie=Mix(under?-0.55f:-0.18f,under?-1.5f:-1.28f,p)-want;
			swim_pitch=(float)swim_pitch.R+(lie-(float)swim_pitch.R)*(1-MathF.Exp(-dt*4));
			F3 up=Q.Turn(turn[HIPS],TOP);
			float now=MathF.Atan2(up.z,up.y);
			turn[HIPS]=Q.Mul(Q.X((float)swim_pitch.R-now),turn[HIPS]);
			place.y=(under?-0.455f:Mix(-0.915f,-0.455f,p))+0.94f+Sin((float)stroke.R*2)*0.03f*(1-p);
			place.x=body.at[HIPS].x;place.z=body.at[HIPS].z;
		}
		else if(state==12||state==19||state==20){
			// Seats are lower than the chair of the recording: hips go down, feet stay on the floor.
			Whole(place);
			sole_r=at[R_BOOT];sole_l=at[L_BOOT];
			F3 seat=new F3(body.at[HIPS].x,0.50f,0.02f);
			float back=place.z-seat.z;
			place=seat;sole_r.z-=back;sole_l.z-=back;
			if(state!=12){
				// Barrel or drum between the knees.
				sole_r.x+=0.13f;sole_l.x-=0.13f;
			}
			plant=true;
		}
		else if(!jump&&MathF.Abs(squash)>0.004f&&shot==null){
			Whole(place);
			sole_r=at[R_BOOT];sole_l=at[L_BOOT];
			place.y+=squash;
			plant=true;
		}

		// ------------------------------------------------ trunk and view
		float lean=0;
		if(moving&&!far)Tilt(HIPS,Q.Z(Math.Clamp(whirl*rate*0.010f,-0.22f,0.22f)*go));
		if(jump){
			float rise=Ease(-3,4,climb);
			lean=Mix(0.02f,-0.20f,rise);
			// The recording holds the arms out like wings.
			Tilt(R_ARM,Q.Z(Mix(-0.35f,-0.60f,rise)));Tilt(L_ARM,Q.Z(Mix(0.35f,0.80f,rise)));
			Lean(R_LEG,Mix(0.30f,0.95f,rise));Lean(R_SHIN,Mix(-0.35f,-1.15f,rise));
			Lean(L_LEG,Mix(-0.05f,-0.30f,rise));Lean(L_SHIN,Mix(-0.20f,-0.45f,rise));
		}
		if(state==18)lean=-0.22f;
		if(state==19)lean=-0.23f+0.03f*Sin(w*5.3f);
		if(state==20)lean=-0.12f+0.05f*Sin(w*7.2f);
		if(state==4)lean=-0.05f;
		if(lean!=0){Tilt(BELLY,Q.X(lean*0.5f));Tilt(SPINE,Q.X(lean*0.5f));}
		float view=(float)(watch.R*gaze.R);
		if(state==0&&watch.R<=0&&!mine)view+=(0.26f*Ease(0.6f,0.95f,Sin(w*0.31f+ph))-0.24f*Ease(0.6f,0.95f,Sin(w*0.27f+ph*2.3f)))*still;
		if(view!=0){Tilt(SPINE,Q.Y(view*0.16f));Tilt(NECK,Q.Y(view*0.34f));Tilt(HEAD,Q.Y(view*0.50f));}
		if(sip.R>0)Tilt(HEAD,Q.X(0.20f*(float)sip.R));
		talk=Toward(talk,state==15?1:0,dt*6);
		turn[JAW]=Q.X(-talk*0.13f*MathF.Abs(Sin(w*11.3f)*Sin(w*4.7f+1)+0.35f*Sin(w*17)));
		float lid=1-Ease(0.014f,0.10f,MathF.Abs((w+ph)%4.87f-0.10f));
		turn[BLINK]=Q.X(-0.95f*lid);

		// ------------------------------------------------ feet and hands to their places
		Whole(place);
		if(plant){float knee=state>18?0.9f:0.12f;Reach(R_LEG,R_SHIN,R_BOOT,sole_r,new F3(knee,0,-1),1,true);Reach(L_LEG,L_SHIN,L_BOOT,sole_l,new F3(-knee,0,-1),1,true);}
		Hands(state,w,ph,gun,sword,preview,dt);

		// ------------------------------------------------ cloth
		Swing(dt,water,state==12||state>18);

		started=true;
		last_state=state;
		bool hidden=mine;
		int n=turn.Length;
		for(int i=0;i<n;i++){
			float grow=1;
			if(i==HEAD)grow=hidden?0.001f:young.Ok?1.18f:1;
			else if(i==CUTLASS)grow=sword?1:0.001f;
			else if(i==GUN)grow=gun?1:0.001f;
			else if(i==GLOVE)grow=sword?0.001f:1;
			F4 t=turn[i];
			bones.Put(i,i==HIPS?place:off[i],t,grow);
		}
		bones.Posed();
	}

	// Turns a bone in the directions of the body (all bones stand upright at rest).
	void Tilt(int i,F4 q)=>turn[i]=Q.Mul(q,turn[i]);
	// Jump: the leg takes a given bend, half mixed with the recording.
	void Lean(int i,float a)=>turn[i]=Q.Mix(turn[i],Q.X(a),0.75f);

	/// <summary>Places and turns of all bones in the space of the figure.</summary>
	void Whole(F3 hips)
	{
		foreach(int i in order){
			int up=ArtFigure.parents[i];
			if(up<0){whole[i]=turn[i];at[i]=hips;}
			else{whole[i]=Q.Mul(whole[up],turn[i]);at[i]=Q.Add(at[up],Q.Turn(whole[up],off[i]));}
		}
	}
	void Below(int i,F4 q){turn[i]=Q.Norm(Q.Mul(Q.Back(whole[ArtFigure.parents[i]]),q));whole[i]=q;}

	/// <summary>Two bones bend so that their end comes to a place. pole: where the elbow or knee looks. The end keeps its turn when `level`.</summary>
	void Reach(int a,int b,int c,F3 goal,F3 pole,float share,bool level)
	{
		if(share<=0)return;
		F3 s=at[a],e0=at[b],h0=at[c];
		F4 end=whole[c];
		goal=Q.Mix(h0,goal,share);
		float l1=Q.Len(Q.Sub(e0,s)),l2=Q.Len(Q.Sub(h0,e0));
		F3 way=Q.Sub(goal,s);
		float d=Math.Clamp(Q.Len(way),MathF.Abs(l1-l2)+0.02f,(l1+l2)*0.996f);
		F3 dir=Q.Unit(way);
		// The bend looks towards the pole, or stays where it is.
		F3 now=Q.Sub(e0,s),side=share<1?Q.Mix(Q.Unit(Q.Sub(now,Q.Mul(dir,Q.Dot(now,dir)))),Q.Unit(pole),share):pole;
		side=Q.Unit(Q.Sub(side,Q.Mul(dir,Q.Dot(side,dir))));
		float k=(l1*l1+d*d-l2*l2)/(2*d),h=MathF.Sqrt(MathF.Max(0,l1*l1-k*k));
		F3 elbow=Q.Add(s,Q.Add(Q.Mul(dir,k),Q.Mul(side,h)));
		F3 tip=Q.Add(s,Q.Mul(dir,d));
		Below(a,Q.Mul(Q.Between(now,Q.Sub(elbow,s)),whole[a]));
		F4 fore=Q.Mul(whole[a],turn[b]);
		F3 was=Q.Turn(fore,off[c]);
		at[b]=elbow;
		Below(b,Q.Mul(Q.Between(was,Q.Sub(tip,elbow)),fore));
		at[c]=tip;
		if(level)Below(c,end);
		else whole[c]=Q.Mul(whole[b],turn[c]);
	}

	/// <summary>Turns a hand: where the fingers point and where the palm looks.</summary>
	void Palm(bool right,F3 fingers,F3 palm,float share)
	{
		if(share<=0)return;
		int i=right?R_HAND:L_HAND;
		F4 q=Q.Frame(right?EAST:WEST,DOWN,fingers,palm);
		Below(i,share<1?Q.Mix(whole[i],q,share):q);
	}
	void Arm(bool right,F3 goal,F3 pole,float share)
	{
		if(right)Reach(R_ARM,R_FORE,R_HAND,goal,pole,share,false);
		else Reach(L_ARM,L_FORE,L_HAND,goal,pole,share,false);
	}

	float grip_r,grip_l;
	void Hands(int state,float w,float ph,bool gun,bool sword,bool preview,float dt)
	{
		float y=(body.at[R_ARM].y-1.455f);
		string thing=holding.Str;
		F3 o=new F3(0,y+(at[RIBS].y-body.at[RIBS].y),0);
		if(state==4){
			// At the helm: hands on the spokes, the wheel moves a little.
			float s=0.05f*Sin(w*1.3f)+0.02f*Sin(w*3.1f);
			Arm(true,new F3(0.27f,1.24f+y+s,-0.47f),new F3(0.7f,-0.8f,0.2f),1);
			Arm(false,new F3(-0.27f,1.24f+y-s,-0.47f),new F3(-0.7f,-0.8f,0.2f),1);
			Palm(true,new F3(-0.25f,0.35f,-0.9f),new F3(-0.4f,-0.75f,-0.45f),0.9f);
			Palm(false,new F3(0.25f,0.35f,-0.9f),new F3(0.4f,-0.75f,-0.45f),0.9f);
			Curl(true,1);Curl(false,1);
			return;
		}
		if(carrying.Ok){
			Arm(true,Q.Add(o,new F3(0.235f,1.04f,-0.40f)),new F3(0.8f,-0.7f,0.3f),0.9f);
			Arm(false,Q.Add(o,new F3(-0.235f,1.04f,-0.40f)),new F3(-0.8f,-0.7f,0.3f),0.9f);
			Palm(true,new F3(-0.35f,0.1f,-0.95f),new F3(-0.6f,0.8f,-0.1f),0.9f);
			Palm(false,new F3(0.35f,0.1f,-0.95f),new F3(0.6f,0.8f,-0.1f),0.9f);
			return;
		}
		if(state==17){
			float s=Sin(w*9);
			Arm(true,Q.Add(o,new F3(0.13f,1.10f+0.045f*s,-0.335f)),new F3(0.9f,-0.35f,0.3f),1);
			Palm(true,new F3(-0.9f,-0.35f-0.25f*s,-0.1f),new F3(0.05f,0.15f,1),1);
			float f=0.03f*Sin(w*1.1f+ph);
			Arm(false,Q.Add(o,new F3(-0.36f-f,1.21f+f*0.3f,-0.33f)),new F3(-0.6f,-0.9f,0.1f),1);
			Palm(false,new F3(0.35f,0.75f,-0.45f),new F3(0.2f,0.3f,0.95f),1);
			Curl(false,0.55f);
			return;
		}
		if(state==19){
			// Both right hands meet over the middle of the barrel and tip over to one side.
			float p=Math.Clamp((float)strain.R,-1,1),far=0.68f/(float)STATURE;
			float shake=0.006f*Sin(w*31)+0.004f*Sin(w*23+ph);
			Arm(true,new F3(-0.27f*p+shake,1.035f-0.19f*p*p,-far),new F3(0.7f,-0.9f,0.25f),1);
			Palm(true,Q.Unit(new F3(-0.75f*p,1-0.8f*MathF.Abs(p),-0.30f)),new F3(-0.9f,-0.6f*p,0.15f),1);
			Curl(true,0.8f);
			Arm(false,new F3(-0.27f,0.80f,-0.42f),new F3(-0.9f,0.1f,0.4f),1);
			Palm(false,new F3(0.45f,0,-0.9f),DOWN,1);
			Open(false,0.8f);
			return;
		}
		if(state==20){
			float a=MathF.Max(0,Sin(w*7.2f)),b=MathF.Max(0,Sin(w*14.4f+2.2f));
			Arm(true,new F3(0.12f,0.62f+0.16f*a,-0.46f),new F3(0.9f,-0.2f,0.4f),1);
			Arm(false,new F3(-0.17f,0.63f+0.11f*b,-0.44f),new F3(-0.9f,-0.2f,0.4f),1);
			Palm(true,new F3(-0.2f,0.35f*a,-1),DOWN,1);
			Palm(false,new F3(0.2f,0.35f*b,-1),DOWN,1);
			Open(true,1);Open(false,1);
			return;
		}
		if(state==18){
			Arm(true,Q.Add(o,new F3(0.10f+0.17f*MathF.Cos(w*4.6f),1.02f,-0.44f+0.09f*Sin(w*4.6f))),new F3(0.9f,-0.2f,0.4f),1);
			Palm(true,new F3(-0.25f,0,-1),new F3(0,-1,0.05f),1);
			Arm(false,Q.Add(o,new F3(-0.27f,1.01f,-0.36f)),new F3(-0.9f,0.1f,0.4f),1);
			Palm(false,new F3(0.2f,0,-1),DOWN,1);
			Open(true,1);Open(false,1);
			return;
		}
		if(serving.Ok){
			Arm(false,Q.Add(o,new F3(-0.27f,1.33f+0.012f*Sin(w*3),-0.27f)),new F3(-0.5f,-1,0.1f),1);
			Palm(false,new F3(-0.45f,-0.15f,-0.85f),TOP,1);
			Open(false,1);
		}
		if(thing=="mug"||sip.R>0){
			float s=(float)sip.R;
			F3 keep=state==12?new F3(0.23f,1.05f,-0.34f):new F3(0.25f,1.16f,-0.31f);
			if(state==12)keep.y=0.88f+0.01f*Sin(w);
			else keep=Q.Add(o,keep);
			F3 mouth=Q.Add(at[HEAD],Q.Turn(whole[HEAD],new F3(0.055f,0.035f,-0.185f)));
			Arm(true,Q.Mix(keep,mouth,s),new F3(0.75f,-0.75f,0.15f),1);
			Palm(true,Q.Unit(new F3(-0.75f,0.05f,-0.65f)),new F3(-0.65f,0,0.75f),1);
			Curl(true,0.85f);
		}
		if(state==13)Curl(true,1);
		float call=MathF.Max(state==9?1:0,(float)hail.R);
		if(call>0){
			// Waving: upper arm out, forearm up, the hand swings.
			float s=Sin(w*9.4f);
			F3 a=at[L_ARM];
			Arm(false,Q.Add(a,new F3(-0.24f-0.10f*s,0.42f,-0.10f)),new F3(-1,-0.35f,-0.1f),call);
			Palm(false,new F3(-0.28f*s,1,-0.05f),new F3(0.1f,0.05f,-1),call);
			Open(false,call);
		}
		if(sword||gun||state==11)Curl(true,1);
		if(preview&&shot==null){
			// Portrait: left fist on the hip.
			F3 h=at[HIPS];
			Arm(false,Q.Add(h,new F3(-0.235f,0.12f,-0.02f)),new F3(-1,0.05f,0.45f),1);
			Palm(false,new F3(0.55f,-0.55f,-0.55f),new F3(0.75f,0.2f,0.6f),1);
			Curl(false,0.7f);
		}
	}

	/// <summary>Fingers close around a grip.</summary>
	void Curl(bool right,float k)
	{
		float d=right?-1:1;
		for(int j=0;j<2;j++){
			int f=Finger(right,j,false),t=Finger(right,j,true);
			turn[f]=Q.Mix(turn[f],Q.Z(d*1.35f),k);
			turn[t]=Q.Mix(turn[t],Q.Z(d*1.55f),k);
		}
	}
	void Open(bool right,float k)
	{
		for(int j=0;j<2;j++)for(int t=0;t<2;t++){int f=Finger(right,j,t==1);turn[f]=Q.Mix(turn[f],Q.ONE,k);}
	}
	static int[] digits;
	static int Finger(bool right,int which,bool tip)
	{
		if(digits==null){
			var l=new int[8];
			int k=0;
			foreach(var s in new[]{"Right ","Left "})foreach(var f in new[]{"finger","grip"})foreach(var e in new[]{""," tip"})l[k++]=Bone(s+f+e);
			digits=l;
		}
		return digits[(right?0:4)+which*2+(tip?1:0)];
	}

	// ------------------------------------------------ coat, hair, sash, plume
	float Spring(int i,float goal,float h,float stiff,float damp)
	{
		speed[i]+=((goal-sway[i])*stiff-speed[i]*damp)*h;
		return sway[i]=Math.Clamp(sway[i]+speed[i]*h,-2,2);
	}
	float Bend(int leg)
	{
		// How far the thigh points ahead, seen from the hips.
		F3 d=Q.Turn(turn[leg],DOWN);
		return MathF.Atan2(-d.z,-d.y);
	}

	/// <summary>How far the thigh stands out to its side.</summary>
	float Side(int leg,float s)
	{
		F3 d=Q.Turn(turn[leg],DOWN);
		return MathF.Atan2(d.x*s,MathF.Max(0.25f,MathF.Sqrt(d.y*d.y+d.z*d.z)));
	}

	void Swing(float dt,bool water,bool sitting)
	{
		float wide_r=Math.Clamp(Side(R_LEG,1),0,0.8f),wide_l=Math.Clamp(Side(L_LEG,-1),0,0.8f);
		float right=Bend(R_LEG),left=Bend(L_LEG);
		if(is_inside_tree().Ok){
			F3 now=global_position.P3;
			float yaw=(float)global_rotation.y.R;
			if(!float.IsNaN(spot.x)&&dt>0){
				F3 way=Q.Mul(Q.Sub(now,spot),1/dt);
				if(Q.Len(Q.Sub(now,spot))>3)way=default;
				float s=MathF.Sin(yaw),c=MathF.Cos(yaw);
				way=new F3(way.x*c-way.z*s,way.y,way.x*s+way.z*c);
				float l=Q.Len(way);
				if(l>12)way=Q.Mul(way,12/l);
				float k=1-MathF.Exp(-dt*12),d=yaw-heading;
				d-=TURN*MathF.Round(d/TURN);
				motion=Q.Mix(motion,way,k);
				whirl=Mix(whirl,Math.Clamp(d/dt,-9,9),k);
			}
			spot=now;heading=yaw;
		}
		float t=clock,fast=MathF.Sqrt(motion.x*motion.x+motion.z*motion.z);
		float gust=Sin(t*7.3f)*0.5f+Sin(t*11.9f+1)*0.5f,flutter=gust*MathF.Min(0.012f*fast,0.07f)+0.012f*Sin(t*1.9f);
		float trail=motion.z*0.058f+flutter,flare=Math.Clamp(-motion.y*0.055f,-0.03f,0.55f);
		F3 up=Q.Turn(whole[HIPS],TOP),crown=Q.Turn(whole[HEAD],TOP);
		float trunk=MathF.Atan2(up.z,up.y),head=MathF.Atan2(crown.z,crown.y);
		if(water){trail=0.10f*Sin(t*2.1f);flare=0.10f+0.05f*Sin(t*1.6f);trunk=0;head=Math.Clamp(head,-0.3f,0.3f);}
		int steps=detail.I>0?1:Math.Clamp((int)MathF.Ceiling(dt/0.012f),1,4);
		float h=MathF.Min(dt,0.05f)/steps;
		// Ahead: right, left (0..3), behind: right, left (4..7), each with its hem.
		for(int k=0;k<steps;k++){
			for(int s=0;s<2;s++){
				float leg=(s==0?right:left)*1.04f;
				int f=s*2,b=4+s*2;
				float hang=Spring(f,trail-trunk*0.8f,h,120,11),edge=leg>0?leg*0.98f+0.05f:leg*0.55f+0.05f;
				if(hang<edge){sway[f]=edge;speed[f]*=0.6f;}
				Spring(f+1,leg>0.7f?-sway[f]*0.75f:-sway[f]*0.30f+motion.z*0.03f+flutter*1.4f,h,95,8);
				hang=Spring(b,trail*1.15f-trunk*0.8f,h,115,10);
				edge=leg<0?leg*0.98f-0.04f:MathF.Min(leg*0.35f,0.25f);
				if(hang>edge){sway[b]=edge;speed[b]*=0.6f;}
				Spring(b+1,-sway[b]*0.30f+motion.z*0.04f+flutter*1.6f,h,90,7.5f);
			}
			float poise=water?0.15f*Sin(t*1.7f):-head*0.85f+motion.z*0.05f+flutter;
			Spring(8,Math.Clamp(poise,-1,0.08f),h,105,8.5f);
			Spring(9,Math.Clamp(sway[8]*0.55f+flutter*1.6f,-0.7f,0.12f),h,80,6.5f);
			Spring(10,Math.Clamp(-motion.x*0.05f-whirl*0.05f,-0.45f,0.45f),h,90,7.5f);
			Spring(11,trail*1.25f-trunk*0.8f,h,85,6);
			Spring(12,motion.z*0.030f+MathF.Abs(motion.y)*0.02f+flutter*1.6f,h,140,7);
			Spring(13,Math.Clamp(-motion.x*0.045f-whirl*0.038f,-0.4f,0.4f),h,100,8.5f);
		}
		float roll=sway[13];
		turn[R_COAT]=Q.Mul(Q.Z(MathF.Max(roll+flare,wide_r)),Q.X(sway[0]));
		turn[R_HEM]=Q.X(sway[1]);
		turn[L_COAT]=Q.Mul(Q.Z(MathF.Min(roll-flare,-wide_l)),Q.X(sway[2]));
		turn[L_HEM]=Q.X(sway[3]);
		turn[R_BACK]=Q.Mul(Q.Z(MathF.Max(roll+flare*0.8f,wide_r*0.65f)),Q.X(sway[4]));
		turn[R_BACK_HEM]=Q.X(sway[5]);
		turn[L_BACK]=Q.Mul(Q.Z(MathF.Min(roll-flare*0.8f,-wide_l*0.65f)),Q.X(sway[6]));
		turn[L_BACK_HEM]=Q.X(sway[7]);
		turn[HAIR]=Q.Mul(Q.Z(sway[10]),Q.X(sway[8]));
		turn[TIPS]=Q.Mul(Q.Z(sway[10]*0.7f),Q.X(sway[9]));
		turn[SASH]=Q.Mul(Q.Z(roll*1.2f-flare*0.6f),Q.X(MathF.Max(sway[11],left>0?left*0.75f:-2)));
		turn[PLUME]=Q.Mul(Q.Z(sway[10]*0.35f),Q.X(sway[12]));
	}
}
}
