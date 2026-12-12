using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace ElswordPixel {
 public sealed partial class DemoScene {
  int selectedDungeon,previewDungeon,mapSelected,mapPage;
  string mapRegion="ruben",candidateMapMessage="";
  bool candidateMapReviewStarted;
  readonly List<CandidateDungeonArt> mapDungeons=new List<CandidateDungeonArt>();
  readonly List<int> mapVisible=new List<int>();
  [Serializable] class DungeonPostcards {public int width,height;public DungeonPostcard[] entries;}
  [Serializable] class DungeonPostcard {public string id,boss;public int x,y;[NonSerialized] public Sprite sprite;}
  readonly Dictionary<string,DungeonPostcard> dungeonPostcards=new Dictionary<string,DungeonPostcard>(StringComparer.Ordinal);
  static readonly string[] MapRegions={"ruben","elder","bethma","altera"};
  static readonly string[] AlteraMapOrder={
   "altera-battle-airship","altera-plain-recycle","altera-below-tunnel",
   "altera-plain","altera-nasod-factory","altera-core-hard"
  };
  const int MapPageSize=6;
  int StageIndex {get{return (catalog.dungeons!=null&&catalog.dungeons.Length>selectedDungeon?catalog.dungeons[selectedDungeon].start:0)+game.room;}}
  DungeonArt Dungeon {get{
   if(BattleProductSessionActiveR1325)return battleProductDungeonR1325;
   if(CargoProductSessionActiveR1288)return cargoProductDungeonR1288;
   if(PlainProductSessionActiveR1320)return plainProductDungeonR1320;if(Mine2ProductSessionActiveR1233)return mine2ProductDungeonR1233;
   if(FactoryProductSessionActiveR1179)return factoryProductDungeonR1179;
   if(coreProductSessionR1147&&forestPreviewActive)return forestPreviewDungeon;
#if UNITY_EDITOR
   if(forestPreviewActive)return forestPreviewDungeon;
#endif
   return catalog.dungeons!=null&&catalog.dungeons.Length>selectedDungeon?catalog.dungeons[selectedDungeon]:new DungeonArt{id="tree",title="TREE OF EL",count=3};}}
  string DungeonRegion(DungeonArt dungeon){
   if(!string.IsNullOrEmpty(dungeon.region))return dungeon.region;
   if(dungeon.start>=0&&dungeon.start<catalog.stages.Length){string world=catalog.stages[dungeon.start].sourceWorldId??"";if(world.Contains("ELDER"))return "elder";if(world.Contains("BESMA"))return "bethma";}
   return "ruben";
  }
  int MatchAdmittedDungeon(CandidateDungeonArt candidate){
   return RegionCandidateCatalog.MatchAdmittedRoute(catalog,candidate);
  }
  void OpenStartupDungeonMap(){
   SetMenu("dungeons");
   var args=Environment.GetCommandLineArgs();
   int option=Array.IndexOf(args,"--region");
   if(option>=0&&option+1<args.Length&&Array.IndexOf(MapRegions,args[option+1])>=0)
    DungeonMapAction("region:"+args[option+1]);
   option=Array.IndexOf(args,"--route");
   if(option>=0&&option+1<args.Length)SelectDungeonRouteById(args[option+1]);
  }
  bool SelectDungeonRouteById(string id){
   int index=mapDungeons.FindIndex(row=>row.id==id);
   if(index<0)return false;
   DungeonMapAction("region:"+mapDungeons[index].region);
   SelectDungeonListRow(mapVisible.IndexOf(index));
   return true;
  }
  void InitializeDungeonMap(){
   mapDungeons.Clear();
   for(int i=0;i<catalog.dungeons.Length;i++){
    var d=catalog.dungeons[i];var rooms=new List<CandidateRoomArt>();int zones=0;
    for(int j=0;j<d.count;j++){var stage=catalog.stages[d.start+j];int count=stage.encounters==null?1:Math.Max(1,stage.encounters.Length);zones+=count;
     rooms.Add(new CandidateRoomArt{id=stage.sourceWorldId,width=stage.width,zones=count,spawnCount=stage.spawns==null?0:stage.spawns.Length,bgm=stage.bgm,bgmAvailable=!string.IsNullOrEmpty(stage.bgm)});}
    mapDungeons.Add(new CandidateDungeonArt{id=d.id,title=d.title,region=DungeonRegion(d),description=d.description,count=d.count,combatZones=zones,runtimeIndex=i,rooms=rooms.ToArray()});
   }
   var args=Environment.GetCommandLineArgs();string candidatePath="";
   for(int i=0;i+1<args.Length;i++)if(args[i]=="--candidate-regions")candidatePath=args[i+1];
   if(!string.IsNullOrEmpty(candidatePath)){
    try{
     var doc=JsonUtility.FromJson<RegionCandidateCatalog>(File.ReadAllText(candidatePath));
     if(doc==null||doc.schema!="normal-region-candidate-catalog-v1"||doc.runtimeAdmitted||doc.dungeons==null||doc.dungeons.Length==0)throw new InvalidDataException("Invalid candidate map schema/admission boundary");
     var candidates=new List<CandidateDungeonArt>();var ids=new HashSet<string>();
     foreach(var d in doc.dungeons){
      if(d==null||string.IsNullOrEmpty(d.id)||!ids.Add(d.id)||Array.IndexOf(MapRegions,d.region)<0||d.rooms==null||d.rooms.Length!=d.count||d.count==0||d.runtimeAdmitted)throw new InvalidDataException("Invalid candidate route entry");
      // Never trust the candidate index: only the complete admitted sequence
      // can enable entry. No candidate rooms or assets are copied into catalog.
      d.runtimeIndex=MatchAdmittedDungeon(d);candidates.Add(d);
     }
     mapDungeons.Clear();mapDungeons.AddRange(candidates);candidateMapMessage="ADDITIONAL DUNGEONS / AVAILABLE ROUTES CAN BE ENTERED";
     Debug.Log("REGION_CANDIDATE_MAP "+candidatePath+" routes="+candidates.Count);
    }catch(Exception ex){candidateMapMessage="MAP UNAVAILABLE / AVAILABLE DUNGEONS SHOWN";Debug.LogError("Candidate map rejected: "+ex.Message);}
   }
   if(string.IsNullOrEmpty(candidatePath))AddRegionalMapRoutes();
   if(UseMobileProductDirectory && string.IsNullOrEmpty(candidatePath)){
    AddMobileProductPreviews();
    SelectRuntimeDungeonOnMap(previewDungeon);
    return;
   }
   AppendBelowProductMapRouteR1130(candidatePath);
   AppendCoreProductMapRouteR1143(candidatePath);
   AppendFactoryProductMapRouteR1179(candidatePath);
   AppendMine2ProductMapRouteR1233(candidatePath);AppendPlainProductMapRoutesR1320(candidatePath);
   AppendCargoProductMapRouteR1288(candidatePath);AppendBattleProductMapRouteR1325(candidatePath);
   SelectRuntimeDungeonOnMap(previewDungeon);
  }
  void SelectRuntimeDungeonOnMap(int index){
   StopMapMusicPreview();
   previewDungeon=Mathf.Clamp(index,0,Math.Max(0,catalog.dungeons.Length-1));
   for(int i=0;i<mapDungeons.Count;i++)if(mapDungeons[i].runtimeIndex==previewDungeon){mapSelected=i;mapRegion=mapDungeons[i].region;break;}
   RefreshMapVisible();
   int visible=mapVisible.IndexOf(mapSelected);
   mapPage=Math.Max(0,visible)/MapPageSize;
   revealDungeonRow=Math.Max(0,visible);
  }
  void RefreshMapVisible(){
   mapVisible.Clear();
   for(int i=0;i<mapDungeons.Count;i++)if(mapDungeons[i].region==mapRegion)mapVisible.Add(i);
   if(mapRegion=="altera")mapVisible.Sort(CompareAlteraRows);
   mapPage=Mathf.Clamp(mapPage,0,Math.Max(0,(mapVisible.Count-1)/MapPageSize));
  }
  int CompareAlteraRows(int first,int second){
   int a=Array.IndexOf(AlteraMapOrder,mapDungeons[first].id);
   int b=Array.IndexOf(AlteraMapOrder,mapDungeons[second].id);
   if(a<0 && b<0)return first.CompareTo(second);
   if(a<0)return 1;
   if(b<0)return -1;
   return a.CompareTo(b);
  }
  void LoadDungeonPostcards(){
   if(dungeonPostcards.Count!=0)return;
   const string prefix="Pixel/ui/dungeon-preview/postcards";
   var index=Resources.Load<TextAsset>(prefix+"-index");
   var atlas=LoadDungeonPostcardAtlas(prefix);
   if(!index||!atlas){Debug.LogError("Dungeon postcard atlas is missing.");return;}
   var doc=JsonUtility.FromJson<DungeonPostcards>(index.text);
   atlas.filterMode=FilterMode.Point;
   foreach(var entry in doc.entries){
    entry.sprite=Sprite.Create(atlas,new Rect(entry.x,entry.y,doc.width,doc.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    dungeonPostcards.Add(entry.id,entry);
   }
   AddRegionalPostcards();
  }
  static Texture2D LoadDungeonPostcardAtlas(string resource){
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
   // Cached Windows previews carry newer art alongside the original Resources archive.
   var path=Path.Combine(Application.streamingAssetsPath,"ui","dungeon-preview","postcards.png");
   if(File.Exists(path)){
    var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
    if(texture.LoadImage(File.ReadAllBytes(path),true)){
     texture.wrapMode=TextureWrapMode.Clamp;
     return texture;
    }
    Destroy(texture);
   }
#endif
   return Resources.Load<Texture2D>(resource);
  }
  DungeonPostcard GetDungeonPostcard(CandidateDungeonArt row){
   if(row==null)return null;
   // External candidate documents can use different ids for an admitted route.
   string id=row.runtimeIndex>=0&&row.runtimeIndex<catalog.dungeons.Length?catalog.dungeons[row.runtimeIndex].id:row.id;
   dungeonPostcards.TryGetValue(id,out var card);return card;
  }
  void BuildDungeonMenu(){
   if(mapDungeons.Count==0)InitializeDungeonMap();
   var root=Panel("Dungeon Root",new Rect(0,0,960,540),C(0x17283c),null);root.raycastTarget=true;
   var parent=root.transform;
   Panel("Map Header",new Rect(14,468,932,60),C(0xc6dced),parent);
   HeaderInk(Label("Region Eyebrow","ADVENTURE MAP",new Rect(32,503,640,14),9,Color.white,TextAnchor.MiddleLeft,parent));
   HeaderInk(Label("Region Title","DUNGEON SELECT",new Rect(32,473,650,30),24,Color.white,TextAnchor.MiddleLeft,parent));
   Button("Dungeon Settings","SETTINGS",new Rect(805,476,122,40),"settings",11,parent);
   for(int i=0;i<MapRegions.Length;i++)
    Button("Region Tab "+i,MapRegions[i]=="peita"?"FEITA":MapRegions[i].ToUpperInvariant(),new Rect(24+i*172,423,164,36),"region:"+MapRegions[i],12,parent);
   Label("Region Note","",new Rect(723,425,208,32),10,C(0xb7ccdf),TextAnchor.MiddleRight,parent);
   BuildDungeonList(parent);
   Panel("Dungeon Detail",new Rect(521,65,415,348),C(0x23384f),parent);
   var illustration=Panel("Dungeon Illustration Preview",new Rect(531,225,395,177),Color.white,parent);
   illustration.preserveAspect=true;
   var heading=WrappedLabel("Dungeon Detail Title","",new Rect(536,184,385,36),22,C(0xffe8ae),parent,TextAnchor.MiddleLeft);
   heading.resizeTextForBestFit=true;heading.resizeTextMinSize=14;heading.resizeTextMaxSize=22;
   Label("Boss Identity","",new Rect(536,164,385,20),12,C(0xbddaf4),TextAnchor.MiddleLeft,parent);
   WrappedLabel("Dungeon Description","",new Rect(536,119,385,38),12,C(0xdce9f1),parent,TextAnchor.MiddleLeft);
   Label("Dungeon Route","",new Rect(536,102,385,17),9,C(0xabc6df),TextAnchor.MiddleLeft,parent);
   for(int i=0;i<5;i++)Button("Dungeon BGM "+i,"AREA "+(i+1),new Rect(536+i*77,72,71,27),"dungeon-bgm:"+i,10,parent);
   Button("Dungeon Skills","SKILL LOADOUT",new Rect(24,14,190,41),"loadout",12,parent);
   Label("Dungeon Status","",new Rect(521,14,166,41),10,C(0xb3e7da),TextAnchor.MiddleLeft,parent);
   Button("Dungeon Enter","ENTER DUNGEON",new Rect(686,14,250,41),"dungeon-enter",14,parent);
   root.gameObject.SetActive(false);
  }
  bool DungeonMapAction(string action){
   if(action.StartsWith("dungeon-bgm:")){int room;if(int.TryParse(action.Substring(12),out room)&&mapSelected>=0&&mapSelected<mapDungeons.Count){var rooms=mapDungeons[mapSelected].rooms;if(rooms!=null&&room>=0&&room<rooms.Length)StartMapMusicPreview(rooms[room]);}return true;}
   if(action.StartsWith("region:")){string region=action.Substring(7);if(Array.IndexOf(MapRegions,region)<0)return true;StopMapMusicPreview();mapRegion=region;mapPage=0;RefreshMapVisible();mapSelected=mapVisible.Count>0?mapVisible[0]:-1;revealDungeonRow=0;RenderMenus();return true;}
   if(action.StartsWith("dungeon-card:")||action.StartsWith("dungeon-row:")){
    RefreshMapVisible();bool legacy=action.StartsWith("dungeon-card:");int slot;
    if(int.TryParse(action.Substring(legacy?13:12),out slot)&&slot>=0&&(!legacy||slot<MapPageSize))
     SelectDungeonListRow(legacy?mapPage*MapPageSize+slot:slot);
    return true;
   }
   if(action.StartsWith("dungeon-page:")){RefreshMapVisible();int step;if(int.TryParse(action.Substring(13),out step)){mapPage=Mathf.Clamp(mapPage+step,0,Math.Max(0,(mapVisible.Count-1)/MapPageSize));if(dungeonList)ScrollDungeonListTo(dungeonList.content.anchoredPosition.y+step*dungeonList.viewport.rect.height);}RenderMenus();return true;}
   return false;
  }
  void RenderDungeonMenu(){
   EnsureBelowProductRegionTabR1130();
   // The shipped scene already contains baked UI objects. Its nonserialized
   // route list must also be initialized when BuildMenus is skipped in Awake.
   if(mapDungeons.Count==0)InitializeDungeonMap();
   if(!images.TryGetValue("Dungeon Root",out var root))return;root.gameObject.SetActive(openMenu=="dungeons");if(openMenu!="dungeons"){StopMapMusicPreview();return;}RefreshMapVisible();
   if(Application.isPlaying&&!candidateMapReviewStarted&&Array.IndexOf(Environment.GetCommandLineArgs(),"--candidate-map-review")>=0){candidateMapReviewStarted=true;StartCoroutine(ReviewCandidateMap());}
   LoadDungeonPostcards();
   for(int i=0;i<MapRegions.Length;i++){
    bool active=mapRegion==MapRegions[i];
    images["Region Tab "+i].color=C(active?0x47798eu:0x2c425cu);
    labels["Region Tab "+i+" Text"].color=active?C(0xffe3a3):C(0xd0e2f2);
   }
   TextValue("Region Note",string.IsNullOrEmpty(candidateMapMessage)?(mapRegion=="peita"?"FEITA":mapRegion.ToUpperInvariant())+"   /   "+mapVisible.Count+" DUNGEONS":candidateMapMessage);
   RenderDungeonList(root.transform);
#if UNITY_EDITOR || ROOT_REDRAW_CHECK_V32
   StartDungeonListCheckIfRequested();
#endif
   bool selected=mapSelected>=0&&mapSelected<mapDungeons.Count&&mapDungeons[mapSelected].region==mapRegion;
   var chosen=selected?mapDungeons[mapSelected]:null;bool belowProduct=IsBelowProductMapRowR1130(chosen);bool coreProduct=IsCoreProductMapRowR1143(chosen);bool ready=chosen!=null&&(chosen.runtimeIndex>=0||belowProduct&&belowProductAssetsPresentR1130||coreProduct&&CoreHardProductRuntimeBridgeReadyR1143);
   bool hardRoute=chosen!=null&&(coreProduct||chosen.id=="altera-core-hard"||chosen.sourceGraph=="Dungeon_Altera_Core_Hard");
   TextValue("Region Eyebrow",hardRoute?"ADVENTURE MAP / HARD":"ADVENTURE MAP / NORMAL");
   var selectedArt=GetDungeonPostcard(chosen);
   var hero=images["Dungeon Illustration Preview"];hero.sprite=selectedArt?.sprite;hero.enabled=hero.sprite;
   TextValue("Boss Identity",selectedArt!=null?"BOSS   /   "+DungeonBossLabel(selectedArt.boss):"");
   TextValue("Dungeon Detail Title",chosen==null?"NO DUNGEONS AVAILABLE":chosen.title);
   TextValue("Dungeon Description",chosen==null?"Select another region to choose a dungeon.":chosen.description);
   TextValue("Dungeon Status",coreProduct?(!string.IsNullOrEmpty(coreProductMenuMessageR1143)?coreProductMenuMessageR1143:CoreHardProductRuntimeBridgeReadyR1143?"HARD / READY TO ENTER":"HARD / CONTENT NOT READY"):belowProduct?(!string.IsNullOrEmpty(belowProductMenuMessageR1130)?belowProductMenuMessageR1130:belowProductAssetsPresentR1130?"READY TO ENTER":"CONTENT NOT INSTALLED"):ready?(chosen.runtimeIndex>=0&&chosen.runtimeIndex<catalog.dungeons.Length&&catalog.dungeons[chosen.runtimeIndex].iterationPreview?"PREVIEW":"READY TO ENTER"):chosen==null?"":"CONTENT NOT READY");
   TextValue("Dungeon Enter Text",ready?"ENTER DUNGEON":coreProduct?"CONTENT NOT READY":belowProduct?"CONTENT NOT INSTALLED":"CONTENT NOT READY");images["Dungeon Enter"].color=ready?C(0x476b61):C(0x293944);
   RenderFactoryProductMapSelectionR1179();
   RenderMine2ProductMapSelectionR1233();RenderPlainProductMapSelectionR1320();
   RenderCargoProductMapSelectionR1288();RenderBattleProductMapSelectionR1325();
   RenderMobileProductStatus(chosen);
   // Product route hooks supply their own admission and loading status. Use the
   // same graphic room strip for standard routes and separately packaged ones.
   TextValue("Dungeon Route",chosen==null?"":chosen.count+" ROOMS   /   "+chosen.combatZones+" COMBAT ZONES");
   for(int i=0;i<5;i++){
    bool present=chosen!=null&&i<chosen.count;
    string key="Dungeon BGM "+i;Visible(key,present);if(!present)continue;
    bool music=chosen.rooms!=null&&i<chosen.rooms.Length&&chosen.rooms[i]!=null&&chosen.rooms[i].bgmAvailable;
    images[key].raycastTarget=music;
    images[key].color=music?C(0x395875):C(0x273e56);
    TextValue(key+" Text",(music?"> ":"")+"AREA "+(i+1));
   }
  }
  void EnterSelectedDungeon(){
   if(professionMenuOpen||mobileProductEntryRunning||ReleaseUpdatePromptOpen)return;
   if(mapSelected<0||mapSelected>=mapDungeons.Count||mapDungeons[mapSelected].region!=mapRegion)return;
   CloseStartupReleaseUpdateWindow();
   if(TryStartMobileProductEntry())return;
   EnterSelectedDungeonNow();
  }
  void EnterSelectedDungeonNow(){
   if(mapSelected<0||mapSelected>=mapDungeons.Count||mapDungeons[mapSelected].region!=mapRegion)return;
   var priorGame=game;
   var priorLoadout=new string[GameModel.SkillSlotCount];
   for(int i=0;i<priorLoadout.Length;i++)priorLoadout[i]=game.GetEquippedSkill(i).id;
   try{
   CommitSelectedProfession();
   if(TryEnterRegionalDungeon())return;
   if(TryEnterBelowProductMapRouteR1130())return;
   if(TryEnterCoreProductMapRouteR1143())return;
   if(TryEnterFactoryProductMapRouteR1179())return;
   if(TryEnterBattleProductMapRouteR1325())return;if(TryEnterCargoProductMapRouteR1288())return;
   if(TryEnterPlainProductMapRouteR1320())return;if(TryEnterMine2ProductMapRouteR1233())return;
   if(mapSelected<0||mapSelected>=mapDungeons.Count||mapDungeons[mapSelected].region!=mapRegion||mapDungeons[mapSelected].runtimeIndex<0)return;
   StartSelectedCatalogDungeon();
   }finally{
    // A rejected or unavailable route must not replace a resumable character.
    if(openMenu=="dungeons"&&!belowPlayerSessionV21&&!belowPlayerLoadingV21&&!coreProductSessionR1147&&
       !factoryProductSessionR1179&&!mine2ProductSessionR1233&&!plainProductSessionR1320&&
       !cargoProductSessionR1288&&!battleProductSessionR1325){
     game=priorGame;game.RestoreLoadout(priorLoadout);
     RestoreSceneArt();ConfigureCombatHud();
    }
   }
  }
  void StartSelectedCatalogDungeon(){
   previewDungeon=mapDungeons[mapSelected].runtimeIndex;
   adventureStarted=true;selectedDungeon=previewDungeon;openMenu="";pausedBeforeMenu=false;ConfigureRooms();ApplyTimings();game.paused=false;shownRoom=-1;previousRoom=-1;cameraFollowRoom=-1;accumulator=0;ClearInput();RebuildRoom();ResetAudioTracking();RenderMenus();
  }
  [Serializable] sealed class CandidateMapReviewResult {public bool passed;public int routes,blockedCandidates,admittedRoutes;public string scope="Actual menu selection and admission boundary; source scene art/AI and route playthrough are not asserted.";}
  IEnumerator ReviewCandidateMap(){
   yield return null;Application.runInBackground=true;var result=new CandidateMapReviewResult{passed=mapDungeons.Count==14};SetMenu("dungeons");
   for(int i=0;i<mapDungeons.Count;i++){
    var route=mapDungeons[i];MenuAction("region:"+route.region);RefreshMapVisible();int slot=mapVisible.IndexOf(i);mapPage=slot/MapPageSize;MenuAction("dungeon-card:"+(slot%MapPageSize));
    result.routes++;result.passed&=mapSelected==i&&route.rooms.Length==route.count;
    if(route.runtimeIndex<0){bool before=adventureStarted;int selected=selectedDungeon;EnterSelectedDungeon();result.passed&=adventureStarted==before&&selectedDungeon==selected&&openMenu=="dungeons";result.blockedCandidates++;}else result.admittedRoutes++;
    yield return new WaitForSecondsRealtime(.08f);Capture("map-"+i.ToString("00")+"-"+route.id.ToLowerInvariant());yield return null;
   }
   result.passed&=result.admittedRoutes==catalog.dungeons.Length&&result.blockedCandidates==mapDungeons.Count-catalog.dungeons.Length;
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"--candidate-map-music-review")>=0)yield return ReviewCandidateMapMusic();
   Directory.CreateDirectory(captureDir);File.WriteAllText(Path.Combine(captureDir,"candidate-map-review.json"),JsonUtility.ToJson(result,true));Debug.Log("CANDIDATE_MAP_REVIEW passed="+result.passed+" routes="+result.routes);
   yield return new WaitForSecondsRealtime(.25f);Application.Quit();
  }
 }
}
