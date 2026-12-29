using System;
using System.Linq;
using Badminton.Battle;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class BattleParityChecks
{
    const PlayerType P1=PlayerType.PlayerOne,P2=PlayerType.PlayerTwo;
    static int assertions;
    static void Check(bool ok,string label)
    {
        assertions++;
        if(!ok) throw new InvalidOperationException("Gameplay check failed at "+label);
    }
    static void Equal(float actual,float expected,string label,float tolerance=.001f)
    {
        Check(Mathf.Abs(actual-expected)<=tolerance,label+" "+actual+" expected "+expected);
    }
    [MenuItem("Badminton/Test gameplay")]
    public static void Run()
    {
        var random=UnityEngine.Random.state;
        var root=new GameObject("Temporary battle checks"){hideFlags=HideFlags.HideAndDontSave};
        try
        {
            assertions=0;
            var cfg=AssetDatabase.LoadAssetAtPath<BattleConfig>("Assets/Badminton/Data/Configs/BattleConfig.asset");
            var p=root.AddComponent<PlayerController>();
            var shuttle=new GameObject("Test shuttle").AddComponent<ShuttlecockController>();
            shuttle.transform.SetParent(root.transform);
            shuttle.config=cfg;
            p.Initialize(P1,cfg,shuttle);
            Check(cfg.terrainDimensions.x==5.67f && cfg.serviceZoneDimensions.z==4.72f,"court");
            Check(cfg.serveMaxDuration==10 && cfg.scoreDuration==2f,"clock");
            Check(!SwipeInputController.TrySwipe(cfg,Vector2.one,.15f,960,out _),"reject jitter");
            Check(SwipeInputController.TrySwipe(cfg,new Vector2(36,245),.15f,960,out var flick),"flick");
            Check(flick.normalizedSpeed>=cfg.smashMinSpeed && flick.swipeDirection.z>0 && !flick.isDropSwipe,"upwards smash");
            foreach(float scale in new[]{.5f,1f,1.5f,2f,3f})
            {
                Check(SwipeInputController.TrySwipe(cfg,new Vector2(36,245)*scale,.15f,960*scale,out var shot),"scaled flick");
                Equal(shot.normalizedSpeed,flick.normalizedSpeed,"scaled power");
                Equal(shot.swipeDirection.x,flick.swipeDirection.x,"scaled x");
                Check(SwipeInputController.TrySwipe(cfg,new Vector2(-36,-245)*scale,.15f,960*scale,out var drop) &&
                    drop.swipeDirection.z>0 && drop.swipeDirection.x<0 && drop.isDropSwipe && drop.normalizedSpeed<=cfg.dropShotMaxSpeed,"downwards drop");
            }
            foreach (int sign in new[]{-1,1})
            {
                p.ResetForPoint(new Vector3(.6f*sign,0,-3),true);
                var service=cfg.GetServiceZoneBounds(P1,sign);
                service.size*=cfg.tapToMoveServeZoneReducer;
                var target=p.ClampTapTarget(new Vector3(-10*sign,0,4));
                Equal(target.x,service.center.x-sign*service.extents.x,"serve lateral clamp");
                Equal(target.z,service.max.z,"serve short line");
            }
            p.transform.position=Vector3.zero;
            p.transform.rotation=Quaternion.identity;
            p.SetState(PlayerStateKind.Idle);
            Check(cfg.playerAcceleration.length==2 && cfg.shortServeAngleReductionEasing.length==4,"curves");
            Check(cfg.energyCostPerSmash==3f && cfg.throwDuration==1.35f && cfg.exhaustedEnergySlowPercent==80f,"energy");
            Check(ShotZoneEvaluator.FindShotZone(p.transform,new Vector3(1.41f,1f,0),cfg,false)==ShotZone.None,"right edge");
            Check(ShotZoneEvaluator.FindShotZone(p.transform,new Vector3(.51f,1f,2),cfg,false)==ShotZone.None,"dive edge");
            Check(ShotZoneEvaluator.FindShotZone(p.transform,new Vector3(.5f,1f,2),cfg,false)==ShotZone.Front,"dive");
            Check(ShotZoneEvaluator.FindShotZone(p.transform,new Vector3(.49f,1f,3.2f),cfg,false)==ShotZone.FrontMiss,"early dive");
            Check(ShotZoneEvaluator.FindShotZone(p.transform,new Vector3(1.1f,2.1f,0),cfg,true)==ShotZone.Up,"super width");
            Check(ShotZoneEvaluator.FindShotZone(p.transform,new Vector3(1.1f,2.1f,0),cfg,false)==ShotZone.None,"smash width");
            TestModifiers(p);
            TestFlight(shuttle,cfg);
            TestScore();
            Debug.Log("[CoreTest] PASS assertions="+assertions+" 34 items, 49 effects, 16 triggers, reach, stats, shots, energy, scoring and AI");
        }
        finally { Object.DestroyImmediate(root);UnityEngine.Random.state=random; }
    }
    static GadgetLoadout Slots(string shoes="",string strings="",string drink="",int level=13)
        =>new GadgetLoadout{shoesId=shoes,stringsId=strings,drinkId=drink,level=level};
    static void TestModifiers(PlayerController p)
    {
        UnityEngine.Random.InitState(1129);
        var system=new GadgetRuntimeSystem();
        ComputedGadgetModifiers Own()=>system.GetModifiers(P1);
        ComputedGadgetModifiers Other()=>system.GetModifiers(P2);
        void Start(GadgetLoadout first,GadgetLoadout second=default)
        {
            p.ResetForPoint(new Vector3(0,0,-3),false);
            p.SetState(PlayerStateKind.Idle);
            p.ResetFullEnergy();
            system.SetLoadout(P1,first);
            system.SetLoadout(P2,second);
            system.OnMatchStart(p,null);
        }
        void Point(PlayerType winner,float z=4) => system.OnPointEnded(winner,p,null,z);
        void Dive() => system.OnPlayerHit(P1,new ShootDetails{shotType=ShotType.ThrowShot,shotZone=ShotZone.Front},p,null);
        void Smash(bool super) => system.OnPlayerHit(P1,new ShootDetails{shotType=ShotType.Smash,shotZone=ShotZone.Up,isSuper=super},p,null);
        foreach(var def in GadgetCatalog.All)
        {
            for(int lv=def.minLevel;lv<=13;lv++)
            {
                var l=Slots(level:lv);
                l.SetSlot(def.category,def.id);
                Start(l,Slots(strings:"strings_rookie"));
                system.OnNewPointStart(p,null);
                Dive();Smash(true);
                var before=Own();
                Check(!float.IsNaN(before.agilityLevelDelta)&& !float.IsNaN(Other().powerLevelDelta),def.id);
                Point(P1,1.5f);
                Point(P2);
                system.Tick(30,p,null,true);
            }
        }
        Start(Slots("shoes_acrobat","strings_sacred","drink_cosmopolitan"));
        Equal(Own().enduranceLevelDelta,8.5f,"passive endurance");
        Equal(Own().powerLevelDelta,11.5f,"passive power");
        Equal(Own().techniqueLevelDelta,12.5f,"technique");
        Smash(false);
        Equal(Other().agilityLevelDelta,0,"ordinary smash");
        for(int i=0;i<9;i++){Dive();Smash(true);}
        Equal(Other().agilityLevelDelta,-13.5f,"super sabotage capped and amplified");
        Equal(Own().agilityLevelDelta,15,"dive cap");
        Start(Slots("shoes_cosmic","strings_abyss","drink_soda"));
        for(int i=0;i<5;i++) Point(P2);
        Equal(Own().agilityLevelDelta,24.5f,"opponent point and independent fallback limit");
        Equal(Own().techniqueLevelDelta,0,"cosmic loss");
        for(int i=0;i<5;i++) Point(P1);
        Equal(Own().powerLevelDelta,24,"soda cap");
        Equal(Own().techniqueLevelDelta,20,"cosmic cap");
        Start(Slots("shoes_messenger","strings_wise","drink_coffee",3));
        float coffee=GadgetCatalog.Get("drink_coffee").Eval("all_stats",3);
        Equal(Own().agilityLevelDelta,4+coffee,"messenger");
        system.Tick(30,p,null,false);
        Equal(Own().agilityLevelDelta,4+coffee,"paused timer");
        system.Tick(GadgetCatalog.Get("drink_coffee").Eval("duration",3),p,null,true);
        Equal(Own().agilityLevelDelta,4,"timer boundary");
        Point(P1,2.01f);Point(P2,0);Point(P1,2f);
        Equal(Own().agilityLevelDelta,0,"point limit");
        Equal(Own().powerLevelDelta,1,"near win only");
        Start(Slots("shoes_rollers","strings_celestial","drink_juicy"));
        Equal(Own().extraThrowDurationDelta,-.44f,"juice");
        Equal(Own().manualReplaceEnergyReduction,1,"manual recovery");
        Equal(p.HitEnergyCost(new ShootDetails{shotType=ShotType.Shot,feedback=FeedbackMessage.Perfect}),0,"perfect cost");
        p.ResetForPoint(new Vector3(0,0,-3),false);
        p.SetState(PlayerStateKind.Idle);
        p.CommandTapToMove(new Vector3(1,0,-2));
        Equal(p.EnergyNormalized,1f,"free manual command");
        Start(Slots("shoes_oceanic","strings_training","drink_milk",5));
        p.stats=new PlayerStatsProfile(3,8,2,7);
        system.ReevaluateAll(p,null);
        Equal(Own().powerLevelDelta,10,"milk and high energy");
        p.CommandTapToMove(new Vector3(1,0,-2));
        Check(p.EnergyNormalized<1f,"charged manual command");
        var field=typeof(PlayerController).GetField("_energy",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        field.SetValue(p,24.9f);
        system.Tick(.1f,p,null,true);
        Equal(Own().powerLevelDelta,6,"ocean low");
        field.SetValue(p,25f);
        system.Tick(.1f,p,null,true);
        Equal(Own().powerLevelDelta,10,"ocean threshold");
        for(int i=0;i<9;i++)Point(P1);
        Equal(Own().powerLevelDelta,4,"milk expires");
        Start(Slots("shoes_high_heels","strings_lead","drink_smoothie"));
        Equal(Other().agilityLevelDelta,-22,"sabotages");
        system.Tick(25,p,null,true);
        Equal(Other().agilityLevelDelta,-13,"smoothie expires");
        Equal(Own().techniqueLevelDelta,5,"smoothie retained");
        Start(Slots("shoes_tahtan","strings_jester","drink_bear"));
        for(int i=0;i<60;i++)Dive();
        Equal(Other().powerLevelDelta,-15,"dive probability stack");
        Equal(Other().techniqueLevelDelta,-11,"jester");
        Equal(Other().enduranceLevelDelta,-11,"bear");
        Start(Slots("shoes_rookie","strings_king","drink_clover"));
        Equal(Own().extraMoveSpeed,.34f,"speed");
        Equal(Own().coinBonusPercent,25,"coins");
        Equal(Own().agilityLevelDelta,4,"king");
        int blocked=0;
        for(int i=0;i<120;i++)
        {
            Start(Slots(drink:"drink_love"),Slots(strings:"strings_blackhole"));
            if(Other().powerLevelDelta==12)blocked++;
            float value=Other().powerLevelDelta;
            for(int k=0;k<2;k++)system.ReevaluateAll(p,null);
            Equal(Other().powerLevelDelta,value,"single roll");
        }
        Check(blocked>35 && blocked<110,"resistance rolls");
        Start(Slots("shoes_training","strings_hothead","drink_poison"),Slots(strings:"strings_blackhole"));
        Check(Other().disabledGadgetSlotName=="Strings","disable before resist");
        Equal(Own().techniqueLevelDelta,-5,"unbound poison technique");
        for(int i=0;i<8;i++) Point(P1);
        Equal(Other().powerLevelDelta,12,"restore after eight");
        Check(GadgetRules.TriggerCount==16&&GadgetRules.EffectCount==49,"source graph");
        Equal(new PlayerStatsProfile(0,0,0,0).WithLevelDeltas(.25f,0,0,0).AgilitySpeed,.025f,"fractional levels");
        Equal(PlayerStatsProfile.CreateUniform(25).EnduranceMaxRegen,33.5f,"table");
    }
    static void TestFlight(ShuttlecockController shuttle,BattleConfig cfg)
    {
        foreach(var player in new[]{P1,P2})
        {
            int direction=player==P1?1:-1;
            foreach(var type in new[]{ShotType.Shot,ShotType.Smash,ShotType.ThrowShot,ShotType.DropShot,ShotType.HighDropShot,ShotType.LongDropShot})
            foreach(float depth in new[]{.85f,3f,5.5f})
            foreach(float dx in new[]{-.75f,0f,.8f})
            {
                bool high=type==ShotType.Smash||type==ShotType.HighDropShot;
                shuttle.transform.position=new Vector3(.6f,high?2.8f:1f,-direction*depth);
                var shot=shuttle.Shoot(new ShootDetails{shotType=type,shooter=player,
                    swipeDirection=new Vector3(dx,0,direction),isDropSwipe=type==ShotType.DropShot,
                    normalizedSpeed=type==ShotType.Smash?.86f:type==ShotType.Shot?.7f:.1f,
                    lobFarDistance=.85f,lobNearDistance=.9f,throwEfficiency=.7f,
                    dropNearEfficiency=.8f,dropFarEfficiency=.8f,diagsEfficiency=.6f,
                    feedback=FeedbackMessage.Good});
                Check(shot.targetPosition.z*direction>0 && !shuttle.CheckIsShuttleOut(shot.targetPosition),"target "+type+shot.targetPosition);
                float t=0,previousZ=-depth;
                Vector3 previous=shot.startPosition;
                bool crossed=false;
                for(;t<7f;t+=.005f)
                {
                    var pos=shuttle.EvaluateWorldPositionAtTime(t,out _);
                    float z=direction*pos.z;
                    if(previousZ<0 && z>=0)
                    {
                        float height=Mathf.Lerp(previous.y,pos.y,Mathf.InverseLerp(previousZ,z,0));
                        Check(height>=cfg.netHeight-.005f,"net "+type+" "+height+" at "+depth);
                        crossed=true;break;
                    }
                    previousZ=z;
                    previous=pos;
                }
                Check(crossed,"no net crossing");
            }
            var opp=player==P1?P2:P1;
            var bounds=cfg.GetCourtBounds(opp);
            var line=new Vector3(bounds.max.x,0,bounds.center.z);
            Check(!shuttle.CheckIsShuttleOut(line),"line is in");
            Check(shuttle.CheckIsShuttleOut(line+Vector3.right*.1f),"out");
            foreach(int sign in new[]{1,-1})
            {
                shuttle.transform.position=new Vector3(.6f,1,-direction*3f);
                var shot=shuttle.Shoot(new ShootDetails{isServe=true,shooter=player,shotType=ShotType.Shot,normalizedSpeed=.55f},sign);
                Check(!shuttle.CheckIsShuttleOut(shot.targetPosition),"legal serve");
                Check(shuttle.CheckIsShuttleOut(cfg.GetServiceZoneBounds(opp,-sign).center),"wrong service half");
            }
        }
        foreach(float angle in new[]{10,35,60})
        foreach(float reach in new[]{2,5,9,12})
        {
            var start=new Vector2(0,.9f);
            var v=BallisticShuttle.EstimateV0(0,reach,20,8,angle,9.81f,1.8f,start,25);
            var landing=BallisticShuttle.EvaluateBallisticCoords(0,v,angle,9.81f,1.8f,start,out var steps,25);
            Equal(landing.coord.x,reach,"flight error",.002f);
            Equal(steps.Last().coord.y,0,"floor");
        }
    }
    static void TestScore()
    {
        var db=GadgetDatabase.Instance;
        Check(db.areas.Length==10 && db.areas.Sum(a=>a.buckets.Length)==27,"opponent pools");
        Check(OfflineOpponent.UniformLevel(1316)==25 && OfflineOpponent.UniformLevel(3)==0 && OfflineOpponent.UniformLevel(4)==1,"bot budget");
        var offline=new PlayerSaveData {totalMatchesPlayed=15};
        for(int chapter=1;chapter<=10;chapter++)
        {
            var area=db.areas[chapter-1];
            for(int test=0;test<80;test++)
            {
                var stage=OfflineOpponent.Roll(StageProgressionCatalog.GetStage((chapter-1)*5+test%4+1,11),offline);
                Check(stage.botStatLevel>=0 && stage.botStatLevel<=25 && (int)stage.botTier>=0 && (int)stage.botTier<13,"legal bot");
                for(int slot=0;slot<3;slot++)
                {
                    var category=(GadgetCategory)slot;
                    var id=stage.botGadgets.GetSlot(category);
                    var def=GadgetCatalog.Get(id);
                    var level=stage.botGadgets.LevelFor(id);
                    Check(id=="" || (chapter>=db.unlock && def!=null && def.category==category && level>=def.minLevel && level<=13),"opponent gear");
                }
            }
        }
        var score=new ScoreController();
        for(int i=0;i<4;i++){score.IncrementScore(P1);score.IncrementScore(P2);}
        Check(score.IsMatchPoint()&&!score.IsMatchOver(),"4-4");
        score.IncrementScore(P2);score.IncrementScore(P1);
        Check(score.IsMatchOver()&&score.Winner==P2&&score.PlayerOneScore==4,"4-5");
        for(int i=0;i<13;i++)
        {
            var bot=BotTierCatalog.GetProfile((BotTier)i);
            Check(bot.botId=="bot_"+i && bot.LateMiss(1)>=bot.LateMiss(0),"AI "+i);
            Check(bot.DelayAtNet(0)<=bot.maxShootDelayNextToNet+.001f && bot.DelayAtNet(1)<.01f,"near-net delay "+i);
            Check(bot.earlyDistanceMin<=bot.earlyDistanceMax && bot.intelligentDirectionFarFromEnemyProba<=1,"AI aim "+i);
            var stage=StageProgressionCatalog.GetStage(i+1,11);
            Check(stage.pointsToWin==5 && (i>=5 || stage.botTier==(BotTier)i),"stage "+i);
        }
    }
}
