using UnityEngine;
using System;
namespace Badminton.Battle
{
    public sealed class GadgetAssets : ScriptableObject
    {
        public GameObject screen, popup, battlePopup, statLine;
        public GameObject[] cards, miniCards, tags;
        public GameObject info, emptySlot, effectText, positiveTag, negativeTag, bagReveal, itemReveal, compareStats;
        public GameObject[] statItems, rewardCards, gadgetOffers;
        public Sprite Original(GameObject view, string spriteName)
        {
            if (!view) return null;
            foreach (var item in view.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                if (item.sprite && item.sprite.name == spriteName) return item.sprite;
            return null;
        }
        public Sprite[] art;
        public GadgetSource[] catalog;
        public AudioClip activate, upgrade;
        public RuntimeAnimatorController disabled;
        static GadgetAssets instance;
        public static GadgetAssets Load() => instance ? instance : (instance=Resources.Load<GadgetAssets>("Gadgets/Views"));
        public Sprite Art(string key) => Array.Find(art, x => x && x.name==key);
        public GameObject Card(string id,bool mini)
        {
            int index=Array.FindIndex(GadgetDatabase.Instance.items,x=>x.id==id);
            return index<0 ? null : (mini ? miniCards[index] : cards[index]);
        }
    }
}
