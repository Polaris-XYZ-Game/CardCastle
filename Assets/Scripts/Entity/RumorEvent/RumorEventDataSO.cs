using System.Collections.Generic;
using UnityEngine;

namespace CardCastle.Entity.Events
{
    public enum RumorEventCategoryType
    {
        Random,
        Fixed
    }

    [System.Serializable]
    public class RumorEventChoiceData
    {
        public string optionText;
        [TextArea] public string resultLog;
        public string consumeItemID;
        [Min(0)] public int consumeItemCount;
        public string grantItemID;
        [Min(0)] public int coinReward;
    }

    [System.Serializable]
    public class ConcreteRumorEventData
    {
        public string title;
        [TextArea(3, 8)] public string description;
        public Sprite image;
        public List<RumorEventChoiceData> choices = new List<RumorEventChoiceData>();
    }

    [CreateAssetMenu(fileName = "NewRumorEvent", menuName = "CardCastle/Rumor Event")]
    public class RumorEventDataSO : ScriptableObject
    {
        [Header("Category Info")]
        public string eventID;
        public string rumorTitle;
        public RumorEventCategoryType categoryType = RumorEventCategoryType.Random;

        [Header("Availability")]
        [Min(1)] public int lifetimeLayers = 3;
        [Min(0f)] public float randomWeight = 1f;
        public bool allowDuplicateActive = false;

        [Header("Fixed Event Trigger")]
        [Min(1)] public int fixedMinLayer = 1;
        [Min(0)] public int fixedMaxLayer = 0;
        public bool fixedTriggerOnce = true;

        [Header("Concrete Events")]
        public List<ConcreteRumorEventData> concreteEvents = new List<ConcreteRumorEventData>();

        public string DisplayID => !string.IsNullOrWhiteSpace(eventID) ? eventID : name;

        public bool CanTriggerFixedAtLayer(int layer)
        {
            if (categoryType != RumorEventCategoryType.Fixed)
            {
                return false;
            }

            if (layer < fixedMinLayer)
            {
                return false;
            }

            return fixedMaxLayer <= 0 || layer <= fixedMaxLayer;
        }
    }
}
