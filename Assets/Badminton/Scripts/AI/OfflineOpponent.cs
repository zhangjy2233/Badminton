using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>
    /// Connects the offline chapters to the game's authored pools. The campaign tier
    /// supplies a rating estimate when a live matchmaking rating is unavailable.
    /// </summary>
    public static class OfflineOpponent
    {
        public static BotTier SelectTier(GadgetDatabase.Area area,int rating,float progress,float roll)
        {
            if (area.buckets!=null && area.buckets.Length>0)
            {
                var bucket=area.buckets[area.buckets.Length-1];
                foreach(var row in area.buckets)
                    if(rating<row.upper){bucket=row;break;}
                return Pick(bucket.tier,bucket.weights,bucket.weights,0,roll);
            }
            return Pick(area.tier,area.start,area.end,progress,roll);
        }

        static BotTier Pick(int[] tiers,int[] start,int[] end,float progress,float fraction)
        {
            float sum=0;
            for(int i=0;i<tiers.Length;i++)sum+=Mathf.Lerp(start[i],end[i],progress);
            float roll=Mathf.Clamp01(fraction)*sum;
            int fallback=(int)BotTier.Bot_3;
            for(int i=0;i<tiers.Length;i++)
            {
                float weight=Mathf.Lerp(start[i],end[i],progress);
                if(weight<=0)continue;
                fallback=tiers[i];
                if(roll<weight)break;
                roll-=weight;
            }
            return (BotTier)fallback;
        }

        static float Gaussian(float mean,float deviation)
        {
            float x=Mathf.Max(.000001f,Random.value);
            return mean+deviation*Mathf.Sqrt(-2f*Mathf.Log(x))*Mathf.Cos(2f*Mathf.PI*Random.value);
        }

        static int SpentPoints(PlayerSaveData save)
        {
            int total=0;
            for(int i=0;i<4;i++)
                for(int lv=0;lv<Mathf.Min(save.GetStatLevel(i),PlayerStatsProfile.MaxUpgradableLevel);lv++)
                    total+=SaveManager.GetStatUpgradeCost(lv);
            return total;
        }

        public static int UniformLevel(int points)
        {
            int level=0;
            while(level<PlayerStatsProfile.MaxUpgradableLevel)
            {
                int cost=4*SaveManager.GetStatUpgradeCost(level);
                if(cost>points)break;
                points-=cost;
                level++;
            }
            return level;
        }

        static int StatLevel(PlayerSaveData save,BotTierProfile bot,float trophies)
        {
            var limits=GadgetDatabase.Instance.skillLimits;
            var low=limits[0];
            var high=limits[limits.Length-1];
            foreach(var limit in limits)
            {
                if(limit.trophies>trophies){high=limit;break;}
                low=limit;
            }
            float f=Mathf.InverseLerp(low.trophies,high.trophies,trophies);
            float factor=Mathf.Clamp(Gaussian(bot.skillPointsMultiplierMean,bot.skillSigma),bot.skillMin,bot.skillMax);
            int points=Mathf.RoundToInt(Mathf.Clamp(SpentPoints(save)*factor,
                Mathf.Lerp(low.minimum,high.minimum,f),Mathf.Lerp(low.maximum,high.maximum,f)));
            return UniformLevel(points);
        }

        public static StageConfig Roll(StageConfig stage,PlayerSaveData save)
        {
            var db=GadgetDatabase.Instance;
            var area=db.areas[Mathf.Clamp(stage.chapterNumber-1,0,db.areas.Length-1)];
            float progress=Mathf.Clamp01((stage.stageInChapter-1)/4f);
            if(save.totalMatchesPlayed>=0 && save.totalMatchesPlayed<db.firstBots.Length)
                stage.botTier=(BotTier)db.firstBots[save.totalMatchesPlayed];
            else if(!stage.isBossStage)
            {
                int rating=BotTierCatalog.GetProfile(stage.botTier).botRating;
                stage.botTier=SelectTier(area,rating,progress,Random.value);
            }
            // Chapter bosses retain the authored character, stats and three-slot loadout.
            if(stage.isBossStage)return stage;
            var profile=BotTierCatalog.GetProfile(stage.botTier);
            float trophies=Mathf.Lerp(area.low,area.high,progress);
            stage.botStatLevel=StatLevel(save,profile,trophies);
            stage.botGadgets=GadgetLoadout.Empty;
            if(stage.chapterNumber<db.unlock || trophies<=db.equipFrom ||
                (trophies<db.equipFull && Random.value>=Mathf.InverseLerp(db.equipFrom,db.equipFull,trophies)))return stage;
            var band=db.ranges[0];
            foreach(var range in db.ranges)
                if(range.trophies<=trophies)band=range;
            var distribution=db.opponentGear[(int)stage.botTier];
            var gear=GadgetLoadout.Empty;
            for(int i=0;i<3;i++)
            {
                if(Random.value<area.empty)continue;
                var category=(GadgetCategory)i;
                var pool=GadgetCatalog.GetByCategory(category);
                float totalWeight=0;
                GadgetDefinition selected=null;
                foreach(var def in pool)
                {
                    var values=db.ownWeights[(int)def.rarity].values;
                    float weight=values[Mathf.Clamp(stage.chapterNumber-1,0,values.Length-1)];
                    totalWeight+=weight;
                    if(Random.value*totalWeight<weight)selected=def;
                }
                if(selected==null)continue;
                var interval=band.intervals[(int)selected.rarity];
                float fraction=Mathf.Clamp01(Gaussian(distribution.mean,distribution.standardDeviation));
                int level=Mathf.Max(selected.minLevel,Mathf.RoundToInt(Mathf.Lerp(interval.min,interval.max,fraction)));
                gear.SetSlot(category,selected.id);
                if(category==GadgetCategory.Shoes)gear.shoesLevel=level;
                if(category==GadgetCategory.Strings)gear.stringsLevel=level;
                if(category==GadgetCategory.Drinks)gear.drinkLevel=level;
            }
            stage.botGadgets=gear;
            return stage;
        }
    }
}

