#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class NetWire : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public const long MAGIC=213;
	public const long HEADER=58;
	public const long PLAYER=24;
	public static readonly Var FIELDS=A("omega","roll","pitch","height","depth","load","rudder","order","line_length","tension","secure","broken","water","swell","wave_hit","hold","workload");
	public static readonly Var ARRAYS=A("trim","area","pressure","orders","wanted","damage");
	public static readonly Var VECTORS=A("vel","air","current");
	public const long SHIP=126;
	// Entfernte fremde Schiffe (> FAR m, nicht Crew) nur mit Darstellungsdaten: Pose, Segelbild, Bewegung.
	// Die Darstellung nutzt dieselben Felder wie nah, daher kein Sprung beim Wechsel. Byte j+28 Bit 2 = fern.
	public const double FAR=90.0;
	public static readonly Var FAR_FIELDS=A("omega","roll","pitch","height","rudder","wave_hit");
	public static readonly Var FAR_ARRAYS=A("trim","area","pressure");
	public const long SHIP_FAR=80;
	public const long MOB=24;
	public const long BALL=12;
	public const long MARK=9;
	public const long ESCORT=22;

	public NetWire()
	{
	}
	public static NetWire New()=>new NetWire();

	// Eingabepaket, 11 Byte: Kennung, Richtung, Blickwinkel, Tasten, Folgenummer, Blick-Flag (Ego-Perspektive, Bit 0)
	// und Rohrerhöhung am Geschütz (Bits 1..7, 1..127 = 0..1, 0 = keine Angabe).
	public static Var controls(Var dir,Var aim,Var mask)=>controls(dir,aim,mask,((Var)0),((Var)false),((Var)(-1.0)));
	public static Var controls(Var dir,Var aim,Var mask,Var seq)=>controls(dir,aim,mask,seq,((Var)false),((Var)(-1.0)));
	public static Var controls(Var dir,Var aim,Var mask,Var seq,Var look)=>controls(dir,aim,mask,seq,look,((Var)(-1.0)));
	public static Var controls(Var dir,Var aim,Var mask,Var seq,Var look,Var pitch)
	{
		aim=tofloat(aim);mask=toint(mask);seq=toint(seq);look=tobool(look);pitch=tofloat(pitch);
		Var pkt=PackB();
		pkt.resize(11);
		pkt.encode_u32(6,seq);
		pkt[0]=77;
		pkt.encode_s8(1,clampi(roundi(dir.x*127),-127,127));
		pkt.encode_s8(2,clampi(roundi(dir.y*127),-127,127));
		pkt.encode_s16(3,roundi(wrapf(aim,-PI,PI)*10000.0));
		pkt[5]=mask&255;
		// Bits 1..7: Rohrerhöhung am Geschütz, 0 = keine Angabe, 1..127 = 0..1.
		Var elev=(pitch<0.0||!T(is_finite(pitch))?((Var)0):1+clampi(roundi(pitch*126.0),0,126));
		pkt[10]=(T(look)?((Var)1):((Var)0))|(Shl(elev,1));
		return PackB(pkt);
	}

	public static Var pitch_of(Var pkt)
	{
		pkt=PackB(pkt);
		Var elev=Shr(pkt[10],1);
		return tofloat((elev==0?((Var)(-1.0)):(elev-1)/126.0));
	}

	public static Var public_data(Var sea)
	{
		Var @out=D();
		foreach(Var u in Iter(sea.players.values())){
			Var d=u.d;
			@out[u.id]=D("name",d.name_,"look",d.look_,"hull",d.hull_,"style",d.style,"boat",d.boat,"guild",d.guild,"max_hp",SimBook.max_hp(d),"max_life",SimBook.vitality(d),"level",SimBook.level(d.xp),"gear",d.gear,"parts",d.parts,"crew",u.crew_,"build",d.get("build",SimBook.BUILT),"order",_order(d),"village",d.get("village",A()),"towns",d.get("towns",A()),"quarter",u.get("quarter",0),"wharf",d.get("wharf",0),"staff",d.get("staff",A()));
		}
		return @out;
	}

	// Neubau auf der Helling: [Klasse, Hafen, Liegeplatz, Phase], sonst leer.
	// Deckmannschaft im Snapshot: Bits 0-3 lebende Matrosen, 4-5 wer gerade ausholt, 6 holt aus, 7 Flagge gestrichen.
	public static Var crew_bits(Var n)
	{
		Var @out=0;
		Var crew=n.get("crew",A());
		if(!((crew.K_==K.TYPE_ARRAY)))return toint(0);
		foreach(Var i in Iter(mini(crew.size(),4))){
			Var h=crew[i];
			if(h.hp<=0)continue;
			@out|=Shl(1,i);
			if(h.act>0.25)@out=(@out&~48)|64|(Shl(i,4));
		}
		// Duell: keine Matrosen mehr, Bit 6 gesetzt, Bits 4-5 die Haltung des Kapitäns.
		if(T(n.has("duel")))@out=64|(Shl(n["duel"]["mode"],4));
		if(T(n.get("struck",false)))@out|=128;
		return toint(@out);
	}

	/// <summary>Haltung des Kapitäns im Duell aus dem Mannschaftsbyte, sonst -1.</summary>
	public static int stance(Var bits)=>(bits.I&(15|64|128))==64?(int)(bits.I>>4&3):-1;

	public static Var _order(Var d)
	{
		Var o=d.get("order",D());
		if(T(o.is_empty()))return A();
		return A(o.hull_,o.port,o.slot,o.stage);
	}

	public static Var local_state(Var sea,Var u)
	{
		Var ps=D();
		Var ships=D();
		Var enemies=D();
		Var balls=D();
		Var here=u.p;
		foreach(Var p in Iter(sea.players.values())){
			if(p.p.distance_squared_to(here)>175.0*175.0&&p.crew_!=u.crew_)continue;
			ps[p.id]=D("id",p.id,"p",p.p,"y",p.y,"yaw",p.yaw,"state",p.state_,"life",p.life,"act",p.act,"deck",p.deck,"helm",p.helm_,"swing",p.swing,"handgun",T(p.get("handgun",false))&&p.deck==0,"v",p.v,"gun",p.get("gun",0),"elev",p.get("elev",0.45));
		}
		foreach(Var f in Iter(sea.fleet.values())){
			if(f.p.distance_squared_to(here)>235.0*235.0&&!T(sea.friendly(f.id,u.id)))continue;
			ships[f.id]=D("id",f.id,"p",f.p,"yaw",f.yaw,"speed",f.speed,"sail",f.sail_,"pilot",f.pilot,"hp",(sea.players[f.id].d).hp,"rig",f.body.snapshot(),"fire",f.fire_,"reload",f.get("reload",A(0.0,0.0)),"line",f.line_,"winch",signf(f.winch),"anchor",f.anchor,"steer",f.steer_,"far",f.p.distance_squared_to(here)>FAR*FAR&&!T(sea.friendly(f.id,u.id)));
		}
		foreach(Var n in Iter(sea.mobs.values())){
			if(n.life<=0||n.p.distance_squared_to(here)>(In(n.kind,A(1,2,3,6))?((Var)(215.0*215.0)):((Var)(95.0*95.0))))continue;
			// Im Duell zeigt der Balken das Leben des Kapitäns statt des Rumpfs.
			Var duel=n.get("duel",D());
			bool fencing=!T(duel.is_empty());
			enemies[n.id]=D("cap",n.get("cap",SimBook.CAPTAIN_SPOT),"id",n.id,"p",n.p,"y",n.y,"yaw",n.yaw,"kind",n.kind,"hull",n.hull_,"speed",n.speed,"life",(fencing?duel["hp"]:n.life),"max_life",(fencing?duel["max"]:n.max_life),"action",n.action_,"hit",n.hit,"rank",n.rank,"boarded",(n.boarded!=0||n.get("grab",0)!=0||n.get("guard_t",0.0)>0?((Var)1):((Var)0)),"boss",T(n.get("boss",false))||T(n.has("captain")),"crew",crew_bits(n));
		}
		Var consorts=D();
		foreach(Var e in Iter(sea.escorts.values())){
			if(e.p.distance_squared_to(here)>215.0*215.0||consorts.size()>=40)continue;
			consorts[e.id]=D("id",e.id,"p",e.p,"y",0.0,"yaw",e.yaw,"kind",1,"hull",e.hull_,"speed",e.speed,"life",e.life,"max_life",e.max_life,"owner",e.owner_,"unit",e["unit"],"rank",1,"hit",e.hit,"action",0.0,"boarded",0);
		}
		foreach(Var ball in Iter(sea.rounds)){
			if(ball.p.distance_squared_to(here)>130.0*130.0)continue;
			balls[ball.id]=D("id",ball.id,"p",ball.p,"y",ball.y);
		}
		Var omens=A();
		foreach(Var m in Iter(sea.marks)){
			if(omens.size()<24&&m.p.distance_squared_to(here)<140.0*140.0)omens.append(D("p",m.p,"r",m.r,"t",m.t,"kind",m.kind));
		}
		Var ev=D();
		if(!T(sea.@event.is_empty())){
			Var pos=sea.@event.p;
			foreach(Var i in Iter(sea.@event.ids)){
				if(In(i,sea.mobs)&&sea.mobs[i].life>0){
					pos=sea.mobs[i].p;
					break;
				}
			}
			ev=D("p",pos,"kind",sea.@event.kind,"until",sea.@event.until_,"claimed",In(u.uid,sea.@event.claimed));
		}
		return D("tick",sea.tick_,"age",sea.age,"clock",sea.clock,"weather",sea.weather,"wind",sea.wind,"event",ev,"players",ps,"ships",ships,"mobs",enemies,"escorts",consorts,"balls",balls,"marks",omens,"downed",u.downed,"air",u.air,"stamina",u.stamina,"hunger",u.d.get("hunger",100.0),"safe",sea.world.safe(here),"port",sea.world.port_at(here),"respawn",u.respawn,"powder",u.powder,"dodge",u.dodge,"eat",u.eat,"repair",u.repair,"gust",(In(u.deck,sea.fleet)&&T((sea.fleet[u.deck].body).tailwind)?maxf(0.0,u.get("gust_until",0.0)-sea.age):((Var)0.0)),"gust_wait",(T(sea.relaxed)?maxf(0.0,u.get("gust_ready",0.0)-sea.age):((Var)0.0)),"gust_ready",sea.can_catch_wind(u),"attack",u.attack_,"focus",sea.find_focus(u),"me",ps[u.id]);
	}

	public static Var _pos(Var b,Var k,Var p)
	{
		b=PackB(b);k=toint(k);
		Var x=roundi(p.x*128.0);
		Var y=roundi(p.y*128.0);
		b.encode_s16(k,Shr(x,8));
		b[k+2]=x&255;
		b.encode_s16(k+3,Shr(y,8));
		b[k+5]=y&255;
		return default;
	}

	public static Var _move(Var b,Var k,Var v)
	{
		b=PackB(b);k=toint(k);
		b.encode_s32(k,v.id);
		_pos(b,k+4,v.p);
		b.encode_u16(k+10,roundi(fposmod(v.yaw,TAU)*10430.218)&65535);
		return default;
	}

	public static Var _read_pos(Var b,Var k)
	{
		b=PackB(b);k=toint(k);
		return Vec2((Shl(b.decode_s16(k),8))+b[k+2],(Shl(b.decode_s16(k+3),8))+b[k+5])/128.0;
	}

	public static Var _read_move(Var b,Var k)
	{
		b=PackB(b);k=toint(k);
		return D("id",b.decode_s32(k),"p",_read_pos(b,k+4),"yaw",b.decode_u16(k+10)/10430.218);
	}

	public static Var pack(Var st)
	{
		Var b=PackB();
		Var np=st.players.size();
		Var ns=st.ships.size();
		Var nm=st.mobs.size();
		Var nb=st.balls.size();
		Var nk=st.marks.size();
		Var nf=0;
		foreach(Var f in Iter(st.ships.values()))nf+=toint(f.get("far",false));
		Var consorts=st.get("escorts",D());
		Var ne=consorts.size();
		b.resize(HEADER+np*PLAYER+(ns-nf)*SHIP+nf*SHIP_FAR+nm*MOB+ne*ESCORT+nb*BALL+nk*MARK);
		b[56]=ne;
		b[50]=nf;
		b[0]=MAGIC;
		b[1]=np;
		b[2]=ns;
		b.encode_u16(3,nm);
		b.encode_u16(5,nb);
		b.encode_u32(7,st.tick_);
		// Ganze Sekunden und Bruchteil getrennt: bleibt auch nach Wochen auf Mikrosekunden genau.
		b.encode_u32(11,toint(st.age));
		b.encode_u16(54,toint(fposmod(st.age,1.0)*65535.0));
		b.encode_float(15,st.clock);
		b[19]=st.weather;
		b.encode_u16(20,roundi(fposmod(st.wind,TAU)*10430.218)&65535);
		b[22]=clampi(roundi(st.air),0,100);
		b[23]=clampi(roundi(st.stamina),0,100);
		b[51]=clampi(roundi(st.get("hunger",100.0)),0,100);
		b[24]=toint(st.safe_)+toint(st.powder)*2+toint(st.downed)*4;
		b.encode_s16(25,st.port);
		// Die Crew hat 15 s Zeit. Ein einzelnes Byte lief bereits bei 8,53 s über.
		b.encode_u16(52,clampi(ceili(st.respawn*30),0,65535));
		b[28]=roundi(st.dodge*40);
		b[29]=roundi(st.eat*40);
		b[30]=roundi(st.repair*40);
		b[31]=roundi(st.attack_*40);
		b[32]=255;
		if(!T(st.@event.is_empty())){
			b[32]=st.@event.kind;
			b[33]=toint(st.@event.claimed);
			_pos(b,34,st.@event.p);
			b.encode_float(40,st.@event.until_);
		}
		Var ctx=PackB();
		if(!T(st.focus.is_empty())){
			ctx=((st.focus[0]+"|"+st.focus[1])).to_utf8_buffer();
			b.encode_s32(44,st.focus[2]);
		}
		b[48]=ctx.size();
		b[49]=nk;
		Var j=HEADER;
		foreach(Var p in Iter(st.players.values())){
			_move(b,j,p);
			b.encode_s16(j+12,roundi(p.y*64.0));
			b[j+14]=p.state_+16*toint(p.helm_)+32*p.swing+128*toint(p.get("handgun",false));
			b[j+15]=p.life;
			b[j+16]=roundi(p.act*120.0);
			b.encode_s32(j+17,p.deck);
			b[j+21]=roundi(minf(15.9,p.v.length())*16);
			b[j+22]=clampi(p.gun,0,255);
			b[j+23]=clampi(roundi(p.elev*255.0),0,255);
			j+=PLAYER;
		}
		foreach(Var f2 in Iter(st.ships.values())){
			_move(b,j,f2);
			b.encode_s16(j+12,roundi(f2.speed*128.0));
			b[j+14]=f2.sail_+1+toint(f2.anchor)*8+toint(f2.line_)*16+toint(f2.winch>0)*32+toint(f2.winch<0)*64;
			b.encode_u16(j+15,f2.pilot);
			b.encode_u16(j+17,f2.hp);
			b[j+19]=roundi(f2.fire_*100.0);
			b.encode_s8(j+20,roundi(f2.steer_*125.0));
			b[j+21]=mini(15,ceili(f2.reload[0]*10.0))|(Shl(mini(15,ceili(f2.reload[1]*10.0)),4));
			Var r=f2.rig;
			_pos(b,j+22,r.bottom);
			Var far=f2.get("far",false);
			b[j+28]=toint(r.auto)+2*toint(r.dragging)+4*toint(far)+8*toint(r.get("rowing",false));
			b[j+29]=r.group;
			b[j+30]=r.task;
			b[j+31]=r.phase;
			Var ix=j+32;
			foreach(Var field in Iter((T(far)?FAR_FIELDS:FIELDS))){
				b.encode_half(ix,clampf(r[field],-65504.0,65504.0));
				ix+=2;
			}
			foreach(Var field2 in Iter((T(far)?FAR_ARRAYS:ARRAYS))){
				foreach(Var value in Iter(r[field2])){
					b.encode_half(ix,value);
					ix+=2;
				}
			}
			foreach(Var field3 in Iter(VECTORS)){
				b.encode_half(ix,r[field3].x);
				b.encode_half(ix+2,r[field3].y);
				ix+=4;
			}
			j+=(T(far)?((Var)SHIP_FAR):((Var)SHIP));
		}
		foreach(Var n in Iter(st.mobs.values())){
			_move(b,j,n);
			// Schiffe liegen immer auf dem Wasser. Ihre Höhe trägt den Platz des Kapitäns an Deck (1/12 m).
			if(In(n.kind,SimBattle.SAILING)){
				Var cap=n.get("cap",SimBook.CAPTAIN_SPOT);
				b.encode_s8(j+12,clampi(roundi(cap.x*12.0),-127,127));
				b.encode_s8(j+13,clampi(roundi(cap.y*12.0),-127,127));
			}
			else b.encode_s16(j+12,roundi(n.y*64.0));
			b[j+14]=n.kind+8*n.hull_+(n.boarded!=0?((Var)64):((Var)0))+(T(n.boss)?((Var)128):((Var)0));
			b[j+15]=roundi(n.speed*16.0);
			b.encode_u16(j+16,n.life);
			b.encode_u16(j+18,n.max_life);
			b[j+20]=roundi(n.action_*100);
			b[j+21]=roundi(n.hit*100);
			b[j+22]=n.rank;
			b[j+23]=n.get("crew",0);
			j+=MOB;
		}
		foreach(Var e in Iter(consorts.values())){
			_move(b,j,e);
			b[j+12]=e.hull_;
			b[j+13]=roundi(e.speed*16.0);
			b[j+14]=clampi(ceili(255.0*e.life/e.max_life),0,255);
			b.encode_s32(j+15,e.owner_);
			b.encode_u16(j+19,e["unit"]);
			b[j+21]=roundi(e.hit*100);
			j+=ESCORT;
		}
		foreach(Var ball in Iter(st.balls.values())){
			b.encode_s32(j,ball.id);
			_pos(b,j+4,ball.p);
			b.encode_s16(j+10,roundi(ball.y*64.0));
			j+=BALL;
		}
		foreach(Var m in Iter(st.marks)){
			_pos(b,j,m.p);
			b[j+6]=clampi(roundi(m.r*8.0),0,255);
			b[j+7]=clampi(roundi(m.t*20.0),0,255);
			b[j+8]=m.kind;
			j+=MARK;
		}
		b.append_array(ctx);
		return PackB(b);
	}

	public static Var unpack(Var b,Var own)
	{
		b=PackB(b);own=toint(own);
		if(b.size()<HEADER||b[0]!=MAGIC||b.size()>32768)return D();
		Var np=b[1];
		Var ns=b[2];
		Var nm=b.decode_u16(3);
		Var nb=b.decode_u16(5);
		Var nk=b[49];
		Var nf=b[50];
		if(nf>ns||b.size()!=HEADER+np*PLAYER+(ns-nf)*SHIP+nf*SHIP_FAR+nm*MOB+b[56]*ESCORT+nb*BALL+nk*MARK+b[48]||np>SimBook.LIMIT||ns>SimBook.LIMIT)return D();
		Var st=D("players",D(),"ships",D(),"mobs",D(),"escorts",D(),"balls",D(),"marks",A(),"event",D(),"focus",A(),"tick",b.decode_u32(7),"downed",tobool(b[24]&4),"age",b.decode_u32(11)+b.decode_u16(54)/65535.0,"clock",b.decode_float(15),"weather",b[19],"wind",b.decode_u16(20)/10430.218,"air",tofloat(b[22]),"stamina",tofloat(b[23]),"hunger",tofloat(b[51]),"safe",tobool(b[24]&1),"powder",tobool(b[24]&2),"port",b.decode_s16(25),"respawn",b.decode_u16(52)/30.0,"dodge",b[28]/40.0,"eat",b[29]/40.0,"repair",b[30]/40.0,"attack",b[31]/40.0);
		if(b[32]!=255)st.@event=D("kind",b[32],"claimed",tobool(b[33]),"p",_read_pos(b,34),"until",b.decode_float(40));
		Var j=HEADER;
		foreach(Var i in Iter(np)){
			Var p=_read_move(b,j);
			p.y=b.decode_s16(j+12)/64.0;
			p.state_=b[j+14]&15;
			p.helm_=tobool(b[j+14]&16);
			p.swing=(Shr(b[j+14],5))&3;
			p.handgun=tobool(b[j+14]&128);
			p.life=b[j+15];
			p.act=b[j+16]/120.0;
			p.deck=b.decode_s32(j+17);
			p.v=SimBook.fwd(p.yaw)*(b[j+21]/16.0);
			p.gun=b[j+22];
			p.elev=b[j+23]/255.0;
			{Var t1_=st.players;t1_[p.id]=p;}
			j+=PLAYER;
		}
		foreach(Var i2 in Iter(ns)){
			Var f=_read_move(b,j);
			f.speed=b.decode_s16(j+12)/128.0;
			f.sail_=(b[j+14]&7)-1;
			f.line_=tobool(b[j+14]&16);
			f.winch=toint(tobool(b[j+14]&32))-toint(tobool(b[j+14]&64));
			f.anchor=tobool(b[j+14]&8);
			f.pilot=b.decode_u16(j+15);
			f.hp=b.decode_u16(j+17);
			f.fire_=b[j+19]/100.0;
			f.steer_=b.decode_s8(j+20)/125.0;
			f.reload=A((b[j+21]&15)/10.0,(Shr(b[j+21],4))/10.0);
			Var far=tobool(b[j+28]&4);
			Var r=D("rowing",tobool(b[j+28]&8),"bottom",_read_pos(b,j+22),"auto",tobool(b[j+28]&1),"dragging",tobool(b[j+28]&2),"group",b[j+29],"task",b[j+30],"phase",b[j+31],"far",far);
			Var ix=j+32;
			foreach(Var field in Iter(FIELDS)){
				r[field]=0.0;
				if(T(far)&&!In(field,FAR_FIELDS))continue;
				r[field]=b.decode_half(ix);
				ix+=2;
			}
			foreach(Var field2 in Iter(ARRAYS)){
				r[field2]=A(0.0,0.0,0.0,0.0);
				if(T(far)&&!In(field2,FAR_ARRAYS))continue;
				for(long _k=0,_ke=4;_k<_ke;_k++){
					Var k=_k;
					{Var t2_=r[field2];t2_[k]=b.decode_half(ix);}
					ix+=2;
				}
			}
			foreach(Var field3 in Iter(VECTORS)){
				r[field3]=Vec2(b.decode_half(ix),b.decode_half(ix+2));
				ix+=4;
			}
			f.rig=r;
			f.far=far;
			{Var t3_=st.ships;t3_[f.id]=f;}
			j+=(T(far)?((Var)SHIP_FAR):((Var)SHIP));
		}
		foreach(Var i3 in Iter(nm)){
			Var n=_read_move(b,j);
			n.kind=b[j+14]&7;
			if(In(n.kind,SimBattle.SAILING)){
				n.y=0.0;
				n["cap"]=Vec2(b.decode_s8(j+12)/12.0,b.decode_s8(j+13)/12.0);
			}
			else n.y=b.decode_s16(j+12)/64.0;
			n.hull_=(Shr(b[j+14],3))&7;
			n.boarded=b[j+14]&64;
			n.boss=tobool(b[j+14]&128);
			n.speed=b[j+15]/16.0;
			n.life=b.decode_u16(j+16);
			n.max_life=b.decode_u16(j+18);
			n.action_=b[j+20]/100.0;
			n.hit=b[j+21]/100.0;
			n.rank=b[j+22];
			n.crew_=b[j+23];
			{Var t4_=st.mobs;t4_[n.id]=n;}
			j+=MOB;
		}
		foreach(Var ie in Iter(b[56])){
			Var e=_read_move(b,j);
			e.y=0.0;
			e.kind=1;
			e.hull_=b[j+12]&7;
			e.speed=b[j+13]/16.0;
			e.life=b[j+14];
			e.max_life=255;
			e.owner_=b.decode_s32(j+15);
			e["unit"]=b.decode_u16(j+19);
			e.hit=b[j+21]/100.0;
			e.rank=1;
			e.action_=0.0;
			e.boarded=0;
			{Var t6_=st["escorts"];t6_[e.id]=e;}
			j+=ESCORT;
		}
		foreach(Var i4 in Iter(nb)){
			Var id=b.decode_s32(j);
			{Var t5_=st.balls;t5_[id]=D("id",id,"p",_read_pos(b,j+4),"y",b.decode_s16(j+10)/64.0);}
			j+=BALL;
		}
		foreach(Var i5 in Iter(nk)){
			st.marks.append(D("p",_read_pos(b,j),"r",b[j+6]/8.0,"t",b[j+7]/20.0,"kind",b[j+8]));
			j+=MARK;
		}
		if(b[48]>0){
			Var ctx=b.slice(j).get_string_from_utf8().split("|",false,1);
			if(ctx.size()==2)st.focus=A(ctx[0],ctx[1],b.decode_s32(44));
		}
		if(!T(st.players.has(own))||!T(st.ships.has(own)))return D();
		st.me_=st.players[own];
		return st;
	}
}
}
