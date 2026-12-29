#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class WorldStream : Node3D
{
	public static Var B=>script(typeof(SimBook));
	public Var world;
	public Var studio;
	public Var grade=2;
	public Var live=D();
	public Var jobs=D();
	public Var desired=D();
	public Var timer=0.0;
	public Var node_timer=0.0;
	public Var lamps=A();
	public Var lights=A();
	public Var camera_p;
	public Var dark=0.0;
	public Var hidden=D();
	public Var main_id=-1;
	public Var is_showcase=false;
	public Var ready_near=false;
	public Var revision=0;

	public WorldStream()
	{
		camera_p=Vector3.ZERO;
	}
	public static WorldStream New()=>new WorldStream();

	public Var setup(Var chart,Var art)=>setup(chart,art,((Var)2),((Var)false));
	public Var setup(Var chart,Var art,Var q)=>setup(chart,art,q,((Var)false));
	public Var setup(Var chart,Var art,Var q,Var showcase)
	{
		q=toint(q);showcase=tobool(showcase);
		world=chart;
		studio=art;
		name="Archipelago";
		is_showcase=showcase;
		grade=q;
		world.threaded=true;
		for(long _i=0,_ie=5;_i<_ie;_i++){
			Var i=_i;
			Var light=(Var)new OmniLight3D();
			light.omni_range=7.6;
			light.light_color=Col("ffb64e");
			light.shadow_enabled=false;
			light.visible=false;
			light.light_cull_mask=1;
			add_child(light);
			lights.append(light);
		}
		return default;
	}

	public Var quality(Var q)
	{
		q=toint(q);
		grade=q;
		foreach(Var _ch in Iter(live.values())){
			Var ch=_ch;
			ch.lod=-1;
		}
		timer=0.0;
		return default;
	}

	public Var asset(Var key,Var lod)
	{
		lod=toint(lod);
		Var model=studio.works.part(key,lod);
		if(T(model))return model;
		Var id="prop/"+key+str(mini(1,lod));
		if(!T(studio.cache.has(id))){
			Var material=(In(key,A("palm","palm2","coconut","bush","orchid","grass","sisal","fig","cedar","yucca","banyan","fern","broadleaf","reed"))?studio.leaf:studio.wood);
			if(In(key,A("rock","rock2","basalt"))||T(key.begins_with("spire")))material=studio.shore_;
			if(In(key,A("barrel","crate","chest","wood")))material=studio.timber;
			Var mesh=(In(key,ArtBiomes.EXTRA)||T(key.begins_with("spire"))?ArtBiomes.form(key,mini(1,lod)):ArtGarden.mesh_for(key,mini(1,lod)));
			{Var t1_=studio.cache;t1_[id]=mesh.mesh(material);}
		}
		return studio.cache[id];
	}

	public Var _install(Var job)
	{
		Var id=job.island.id;
		if(T(live.has(id)))_remove(id);
		((ArtWorks)studio.works.O_).sight.Sweep();
		Var root=(Var)new Node3D();
		root.name_="Island_"+str(id);
		root.position_=SimBook.vec(job.island.p,0);
		add_child(root);
		Var chunk=D("id",id,"root",root,"lod",job.lod,"nodes",A(),"lamps",A(),"houses",A(),"villages",D());
		Var lod=job.lod;
		live[id]=chunk;
		revision+=1;
		Var land=ArtForge.render(root,ArtForge.mesh_from(job.ground_,studio.shore_),"Shoreline",lod==0&&grade>1);
		land.layers=4;
		Var structs=job.structures;
		for(long _i=0,_ie=3;_i<_ie;_i++){
			Var i=_i;
			if(T(structs[i][Mesh.ARRAY_VERTEX].is_empty()))continue;
			ArtForge.render(root,ArtForge.mesh_from(structs[i],A(studio.timber,studio.glass,studio.flag)[i]),A("Harbour","Amber","Signal")[i],lod==0&&i==0);
		}
		foreach(Var entry in Iter(structs[5])){
			if(entry.size()<=2&&!In(entry[0],ArtBiomes.LARGE))continue;
			Var holder=root;
			if(id==0&&lod<2&&T(entry[0].begins_with("House"))){
				// Im Heimathafen weicht ein Haus, sobald dort jemand baut.
				holder=(Var)new Node3D();
				root.add_child(holder);
				chunk["houses"].append(A(Vec2(entry[1].origin_.x,entry[1].origin_.z)+job.island.p,holder));
			}
			studio.works.place(holder,entry[0],entry[1],lod,grade,entry.slice(2));
		}
		foreach(Var id_cell in Iter(job.scatter))_batch(root,id_cell[0],job.scatter[id_cell],lod);
		if(lod==0){
			foreach(Var n in Iter(job.sites)){
				Var obj=default;
				if(n[1]=="chest"){
					obj=(Var)ArtTreasure.New();
					root.add_child(obj);
					obj.name_="Treasure_"+str(n[0]);
					obj.setup(studio);
				}
				else {obj=ArtForge.render(root,asset(n[1],0),"Site_"+str(n[0]));}
				obj.position_=n[2];
				{Var t2_=obj.rotation;t2_.y=n[3];obj.rotation=t2_;}
				if(n[1]=="pearl")obj.layers=4;
				chunk.nodes_.append(A(n[0],obj,n[1]));
			}
			foreach(Var loc in Iter(structs[3]))chunk.lamps.append(loc+root.position_);
		}
		if(lod<2&&job.island.kind==0){
			Var inn=SimChart.inn(job.island);
			if(!T(inn.is_empty())){
				Var house=(Var)ArtInn.New();
				house.name_="Inn";
				root.add_child(house);
				house.setup(studio,id);
				Var spot=inn.p-job.island.p;
				house.position_=Vec3(spot.x,SimChart.land(job.island,inn.p),spot.y);
				{Var t3_=house.rotation;t3_.y=inn.yaw;house.rotation=t3_;}
				if(lod==0){
					((ArtWorks)studio.works.O_).sight.Add((Var)house,studio.cache["inn/Inn"][0],house.global_transform);
					foreach(Var side in Iter(A(-1.0,1.0)))chunk.lamps.append(root.position_+house.position_+Vec3(side*1.0,2.35,2.54).rotated(Vector3.UP,inn.yaw));
				}
			}
		}
		if(lod<2){
			foreach(Var data in Iter(structs[4])){
				Var oc=(Var)new OccluderInstance3D();
				Var box=(Var)new BoxOccluder3D();
				box.size_=data[1];
				oc.occluder=box;
				oc.position_=data[0];
				root.add_child(oc);
			}
		}
		node_timer=0.0;
		return default;
	}

	// Multimeshes of one model in one cell: detailed close by, simple further away.
	public Var _batch(Var root,Var key,Var places,Var lod)
	{
		places=PackF(places);lod=toint(lod);
		Var low=In(key,ArtBiomes.LOW);
		Var works=studio.works;
		Var near=works.NEAR[grade];
		// Nah am Betrachter wirft das einfache Modell den Schatten. Im Schatten sieht man den Unterschied nicht.
		Var simple=lod==0&&!T(low)&&T(works.has(key+"_mid"));
		foreach(Var pass_id in Iter((T(simple)&&grade>0?A(0,1,2):(T(simple)?A(0,1):A(lod))))){
			Var silhouette=T(simple)&&pass_id==2;
			Var level=(T(silhouette)?((Var)1):pass_id);
			Var mm=(Var)new MultiMesh();
			mm.transform_format=MultiMesh.TRANSFORM_3D;
			mm.mesh_=asset(key,level);
			mm.instance_count=places.size()/12;
			mm.buffer_=places;
			Var batch=(Var)new MultiMeshInstance3D();
			batch.name_=key;
			batch.multimesh=mm;
			if(T(silhouette))batch.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY;
			else if(lod>0||T(low)||T(simple)&&level==0||level>0&&grade<2)batch.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
			if(T(low)){
				batch.layers=4;
				batch.visibility_range_end=(lod==0?near*1.5:((Var)0.0));
				batch.visibility_range_end_margin=4.0;
			}
			else if(lod==0){
				if((level==0||T(silhouette))&&T(works.has(key+"_mid")))batch.visibility_range_end=near*1.25;
				else if(level==1)batch.visibility_range_begin=near*1.25;
			}
			root.add_child(batch);
			// Große Felsen stehen der Außenkamera im Weg, Bäume nicht.
			if(lod==0&&level==0&&(T(key.begins_with("spire"))||In(key,A("rock","basalt")))){
				Var form=asset(key,1);
				for(int i=0;i+11<places.size().I;i+=12){
					Var turn=Frame3(Vec3(places[i],places[i+4],places[i+8]),Vec3(places[i+1],places[i+5],places[i+9]),Vec3(places[i+2],places[i+6],places[i+10]));
					((ArtWorks)works.O_).sight.Add(batch,form,root.global_transform*Xform(turn,Vec3(places[i+3],places[i+7],places[i+11])));
				}
			}
		}
		return default;
	}

	public Var _remove(Var id)
	{
		id=toint(id);
		if(!T(live.has(id)))return default;
		Var root=live[id].root_;
		root.visible=false;
		root.queue_free();
		live.erase(id);
		return default;
	}

	public Var _request(Var pos)
	{
		desired.clear();
		Var bound=A(221.0,325.0,462.0,558.0)[grade];
		Var list=A();
		main_id=world.at(pos);
		foreach(Var a in Iter(world.islands)){
			Var dist=pos.distance_to(a.p)-a.r;
			if(dist>bound+18)continue;
			Var lod=(dist<=64.0||a.id==main_id?((Var)0):(dist<=172?((Var)1):((Var)2)));
			if(T(is_showcase)&&dist>150)lod=2;
			if(T(live.has(a.id))){
				Var prev=live[a.id].lod;
				if(prev==0&&dist<84)lod=0;
				if(prev==1&&dist>65&&dist<195&&a.id!=main_id)lod=1;
			}
			desired[a.id]=lod;
			if(!T(jobs.has(a.id))&&(!T(live.has(a.id))||live[a.id].lod!=lod))list.append(A(dist,a.id,lod));
		}
		foreach(Var id in Iter(live.keys())){
			if(!T(desired.has(id)))_remove(id);
		}
		list.sort_custom(Lam(_q8=>{Var a2=Arg(_q8,0);Var b=Arg(_q8,1);return (Var)(a2[0]<b[0]);}));
		foreach(Var entry in Iter(list)){
			if(jobs.size()>=2)break;
			Var id2=entry[1];
			if(!T(world.ready(id2)))continue;
			Var job=(Var)WorldChunk.New(world.islands[id2],entry[2],grade);
			jobs[id2]=job;
			job.task=WorkerThreadPool.add_task(job.build_,false,"Island "+str(id2));
		}
		return default;
	}

	// Dörfer aller Mitspieler im Heimathafen. Nur was sich geändert hat, entsteht neu.
	void _villages(Var ch,Var isle,Var profile,Var folk,Var who)
	{
		Var owners=SimBook.residents(folk,who);
		foreach(Var q in Iter(SimChart.room(isle))){
			Var id=owners.get(q,0);
			bool mine=T(id==who)&&T(owners.has(q));
			Var owner=mine?profile:folk.get(id,D());
			Var key=T(owner.is_empty())?((Var)0):hash(A(owner.get("village",A()),owner.look_[4],mine));
			Var old=ch["villages"].get(q);
			if(old!=Nil&&old[0]==key)continue;
			if(old!=Nil)old[1].queue_free();
			var village=ArtSettlement.New();
			village.grade=grade;
			ch.root_.add_child((Var)village);
			village.village(isle,q,owner,mine,studio);
			{Var t=ch["villages"];t[q]=A(key,(Var)village);}
			if(q==0)continue;
			foreach(Var i in Iter(SimBook.DISTRICTS.size())){
				Var site=SimChart.district_site(isle,i,q);
				foreach(Var house in Iter(ch["houses"])){
					if(house[0].distance_squared_to(site)<0.04){Var t=house[1];t.visible=!mine&&SimBook.built(owner,i)==0;}
				}
			}
		}
	}

	// Werfthafen in Sonnenkai: die höchste Stufe aller Anwesenden, im Depot nur die eigene Ware.
	void _yard(Var ch,Var isle,Var profile,Var folk)
	{
		int level=SimStaff.shown(profile,folk);
		Var heaps=A();
		for(int i=0;i<SimStaff.BUILDER;i++)heaps.append(SimStaff.heap(profile,i));
		Var owner=profile;
		if(SimStaff.level(profile)<level)foreach(Var q in Iter(folk.values()))if(SimStaff.level(q)==level){owner=q;break;}
		Var key=hash(A(level,heaps,owner.look_[4]));
		Var old=ch.get("yard");
		if(old!=Nil&&old[0]==key)return;
		if(old!=Nil)old[1].queue_free();
		var yard=ArtSettlement.New();
		yard.grade=grade;
		ch.root_.add_child((Var)yard);
		ch["yard"]=A(key,(Var)yard,yard.yard(isle,level,heaps,Col(SimBook.COLORS[owner.look_[4]]),studio));
	}

	public Var _sites(Var profile,Var age,Var eye,Var folk,Var who)
	{
		age=tofloat(age);
		lamps.clear();
		Var loot=profile.get("looted",D());
		foreach(Var _ch in Iter(live.values())){
			Var ch=_ch;
			Var isle=world.islands[ch.id];
			if(isle.kind==0&&ch.lod<2&&T(profile.has("look"))){
				if(ch.id==0){
					_villages(ch,isle,profile,folk,who);
					_yard(ch,isle,profile,folk);
				}
				Var colors=SimBook.flags(ch.id,profile,folk,who);
				Var key=hash(A(colors,profile.get("beacons",D()).get(ch.id,0)==3));
				if(ch.get("district_key",-1)!=key){
					if(T(ch.has("district")))ch.district.queue_free();
					ch.district_key=key;
					var district=ArtSettlement.New();
					district.grade=grade;
					ch.district=(Var)district;
					ch.root_.add_child(ch.district);
					ch.district.build(isle,profile,studio,colors);
				}
			}
			foreach(Var _n in Iter(ch.nodes_)){
				Var n=_n;
				if(n[2]=="coconut")continue;
				if(n[2]=="chest")n[1].sync(loot.get(n[0],-1.0)-age);
				else {{Var t4_=n[1];t4_.visible=loot.get(n[0],-1)<=age;}}
			}
			if(dark>0.02&&grade>0){
				lamps.append_array(ch.lamps);
				if(T(ch.has("yard")))lamps.append_array(ch["yard"][2]);
			}
		}
		lamps.sort_custom(Lam(_q10=>{Var a=Arg(_q10,0);Var b=Arg(_q10,1);return (Var)(a.distance_squared_to(eye)<b.distance_squared_to(eye));}));
		foreach(Var i in Iter(lights.size())){
			Var light=lights[i];
			light.visible=i<lamps.size()&&i<grade+2&&lamps[i].distance_to(eye)<42;
			if(T(light.visible)){
				light.position_=lamps[i];
				light.light_energy=dark*2.6;
			}
		}
		return default;
	}

	public Var update(Var dt,Var center,Var cam,Var profile,Var age)=>update(dt,center,cam,profile,age,D(),((Var)0));
	// folk: öffentliche Daten aller Mitspieler (NetWire.public_data), who: eigene Nummer.
	public Var update(Var dt,Var center,Var cam,Var profile,Var age,Var folk,Var who)
	{
		dt=tofloat(dt);age=tofloat(age);
		timer-=dt;
		node_timer-=dt;
		if(timer<=0){
			_request(Vec2(center.x,center.z));
			timer=0.32;
		}
		foreach(Var id in Iter(jobs.keys())){
			Var job=jobs[id];
			if(T(WorkerThreadPool.is_task_completed(job.task))){
				WorkerThreadPool.wait_for_task_completion(job.task);
				jobs.erase(id);
				if(desired.get(id,-1)==job.lod&&job.quality_==grade)_install(job);
				timer=0.0;
				break;
			}
		}
		if(node_timer<=0.0){
			_sites(profile,age,center,folk,who);
			node_timer=0.21;
		}
		ready_near=main_id<0||(In(main_id,live)&&live[main_id].lod==0);
		return default;
	}

	public override Var _exit_tree()
	{
		foreach(Var job in Iter(jobs.values()))WorkerThreadPool.wait_for_task_completion(job.task);
		jobs.clear();
		return default;
	}
}
}
