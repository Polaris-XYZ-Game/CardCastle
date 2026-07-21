using System.Collections.Generic;
using CardCastle.Entity;
using CardCastle.Entity.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardCastle.UI.PrepPhase
{
    public class RumorBoardUIManager : MonoBehaviour
    {
        [Header("Event List")]
        public Transform rumorButtonsContainer;
        public GameObject rumorItemPrefab;

        [Header("Event Window")]
        public GameObject eventWindowRoot;
        public Image eventImage;
        public TextMeshProUGUI eventTitleText;
        public TextMeshProUGUI eventDescriptionText;
        public Transform optionButtonsContainer;
        public List<Button> optionButtons = new List<Button>();

        [Header("Event Pool")]
        public List<RumorEventDataSO> eventPool = new List<RumorEventDataSO>();
        public bool autoLoadEventsFromResources = true;
        public string resourcesEventPath = "RumorEvent";

        [Header("Acquire Rules")]
        [Min(1)] public int maxActiveEvents = 6;
        [Min(0)] public int randomEventLimit = 4;
        [Min(0)] public int randomEventsPerPrep = 1;

        private sealed class ActiveRumorEvent
        {
            public RumorEventDataSO data;
            public int remainingLayers;
        }

        private readonly List<ActiveRumorEvent> activeEvents = new List<ActiveRumorEvent>();
        private readonly HashSet<string> triggeredFixedEventIDs = new HashSet<string>();
        private readonly List<GameObject> spawnedEventItems = new List<GameObject>();
        private int activeEventIndex = -1;
        private ConcreteRumorEventData activeConcreteEvent;

        public bool IsEventWindowOpen => eventWindowRoot != null && eventWindowRoot.activeSelf;

        private void Awake()
        {
            HideEventWindow();
        }

        private void OnEnable()
        {
            RefreshEventList();
        }

        private void OnDisable()
        {
            ClearSpawnedEventItems();
            HideEventWindow();
        }

        public void EnterPrepPhase()
        {
            LoadResourceEventsIfNeeded();
            BuildFallbackEventsIfNeeded();

            TickExistingEvents();
            AcquireFixedEvents();
            AcquireItemUpgradeEvents();
            AcquireRandomEvents();
            RefreshEventList();
        }

        public RumorBoardSaveData CaptureSaveData()
        {
            RumorBoardSaveData data = new RumorBoardSaveData();

            for (int i = 0; i < activeEvents.Count; i++)
            {
                ActiveRumorEvent activeEvent = activeEvents[i];
                if (activeEvent == null || activeEvent.data == null || string.IsNullOrEmpty(activeEvent.data.DisplayID))
                {
                    continue;
                }

                data.activeEvents.Add(new RumorEventSaveData
                {
                    eventID = activeEvent.data.DisplayID,
                    remainingLayers = activeEvent.remainingLayers
                });
            }

            foreach (string eventID in triggeredFixedEventIDs)
            {
                if (!string.IsNullOrEmpty(eventID))
                {
                    data.triggeredFixedEventIDs.Add(eventID);
                }
            }

            return data;
        }

        public void RestoreSaveData(RumorBoardSaveData data)
        {
            if (data == null) return;

            LoadResourceEventsIfNeeded();
            BuildFallbackEventsIfNeeded();

            activeEvents.Clear();
            triggeredFixedEventIDs.Clear();

            for (int i = 0; i < data.triggeredFixedEventIDs.Count; i++)
            {
                string eventID = data.triggeredFixedEventIDs[i];
                if (!string.IsNullOrEmpty(eventID))
                {
                    triggeredFixedEventIDs.Add(eventID);
                }
            }

            for (int i = 0; i < data.activeEvents.Count; i++)
            {
                RumorEventSaveData savedEvent = data.activeEvents[i];
                if (savedEvent == null || string.IsNullOrEmpty(savedEvent.eventID)) continue;

                RumorEventDataSO eventData = ResolveEventData(savedEvent.eventID);
                if (eventData == null)
                {
                    Debug.LogWarning($"[RumorBoard] Could not resolve saved event ID: {savedEvent.eventID}");
                    continue;
                }

                activeEvents.Add(new ActiveRumorEvent
                {
                    data = eventData,
                    remainingLayers = Mathf.Max(1, savedEvent.remainingLayers)
                });
            }

            HideEventWindow();
            RefreshEventList();
        }

        public void OnRumorClicked(int eventIndex)
        {
            if (eventIndex < 0 || eventIndex >= activeEvents.Count || IsEventWindowOpen)
            {
                return;
            }

            ConcreteRumorEventData concreteEvent = PickConcreteEvent(activeEvents[eventIndex].data);
            if (concreteEvent == null)
            {
                Debug.LogWarning("[RumorBoard] Selected rumor has no concrete event content.");
                return;
            }

            ShowEventWindow(eventIndex, concreteEvent);
        }

        private void TickExistingEvents()
        {
            for (int i = activeEvents.Count - 1; i >= 0; i--)
            {
                activeEvents[i].remainingLayers--;
                if (activeEvents[i].remainingLayers <= 0)
                {
                    activeEvents.RemoveAt(i);
                }
            }
        }

        private void AcquireFixedEvents()
        {
            int currentLayer = GetCurrentLayer();

            for (int i = 0; i < eventPool.Count && activeEvents.Count < maxActiveEvents; i++)
            {
                RumorEventDataSO data = eventPool[i];
                if (data == null || !data.CanTriggerFixedAtLayer(currentLayer))
                {
                    continue;
                }

                string eventID = data.DisplayID;
                if (data.fixedTriggerOnce && triggeredFixedEventIDs.Contains(eventID))
                {
                    continue;
                }

                if (!data.allowDuplicateActive && ContainsActiveEvent(data))
                {
                    continue;
                }

                AddActiveEvent(data);
                if (data.fixedTriggerOnce)
                {
                    triggeredFixedEventIDs.Add(eventID);
                }
            }
        }

        private void AcquireRandomEvents()
        {
            int targetCount = Mathf.Min(maxActiveEvents, randomEventLimit);
            for (int i = 0; i < randomEventsPerPrep && activeEvents.Count < targetCount; i++)
            {
                RumorEventDataSO data = PickRandomEvent();
                if (data == null)
                {
                    return;
                }

                AddActiveEvent(data);
            }
        }

        private void AcquireItemUpgradeEvents()
        {
            TryAddItemUpgradeEvent("upgrade_golden_crown", "broken_crown", 1, "golden_crown");
            TryAddItemUpgradeEvent("upgrade_special_bait", "bait", 1, "special_bait");
            TryAddItemUpgradeEvent("craft_treasure_map", "parchment", 6, "treasure_map");
        }

        private void TryAddItemUpgradeEvent(
            string eventID,
            string consumeItemID,
            int consumeItemCount,
            string grantItemID)
        {
            if (activeEvents.Count >= maxActiveEvents) return;
            if (ContainsActiveEventID(eventID)) return;
            if (ItemManager.Instance == null) return;
            if (ItemManager.Instance.GetOwnedCountByID(consumeItemID) < Mathf.Max(1, consumeItemCount)) return;
            ItemDataSO targetItem = GeneralItemCatalog.CreateItemByID(grantItemID);
            if (targetItem == null || !ItemManager.Instance.CanAddItem(targetItem)) return;

            RumorEventDataSO data = CreateRuntimeUpgradeEvent(eventID);
            if (data == null) return;

            AddActiveEvent(data);
        }

        private void AddActiveEvent(RumorEventDataSO data)
        {
            if (data == null || activeEvents.Count >= maxActiveEvents)
            {
                return;
            }

            activeEvents.Add(new ActiveRumorEvent
            {
                data = data,
                remainingLayers = Mathf.Max(1, data.lifetimeLayers)
            });
        }

        private RumorEventDataSO PickRandomEvent()
        {
            List<RumorEventDataSO> candidates = new List<RumorEventDataSO>();
            float totalWeight = 0f;

            for (int i = 0; i < eventPool.Count; i++)
            {
                RumorEventDataSO data = eventPool[i];
                if (data == null || data.categoryType != RumorEventCategoryType.Random)
                {
                    continue;
                }

                if (!data.allowDuplicateActive && ContainsActiveEvent(data))
                {
                    continue;
                }

                float weight = Mathf.Max(0f, data.randomWeight);
                if (weight <= 0f)
                {
                    continue;
                }

                candidates.Add(data);
                totalWeight += weight;
            }

            if (candidates.Count == 0)
            {
                return null;
            }

            float roll = Random.Range(0f, totalWeight);
            float cursor = 0f;
            for (int i = 0; i < candidates.Count; i++)
            {
                cursor += Mathf.Max(0f, candidates[i].randomWeight);
                if (roll <= cursor)
                {
                    return candidates[i];
                }
            }

            return candidates[candidates.Count - 1];
        }

        private ConcreteRumorEventData PickConcreteEvent(RumorEventDataSO data)
        {
            if (data == null || data.concreteEvents == null || data.concreteEvents.Count == 0)
            {
                return null;
            }

            return data.concreteEvents[Random.Range(0, data.concreteEvents.Count)];
        }

        private bool ContainsActiveEvent(RumorEventDataSO data)
        {
            for (int i = 0; i < activeEvents.Count; i++)
            {
                if (activeEvents[i].data == data)
                {
                    return true;
                }
            }

            return false;
        }

        private bool ContainsActiveEventID(string eventID)
        {
            if (string.IsNullOrEmpty(eventID)) return false;

            for (int i = 0; i < activeEvents.Count; i++)
            {
                RumorEventDataSO data = activeEvents[i].data;
                if (data != null && data.DisplayID == eventID)
                {
                    return true;
                }
            }

            return false;
        }

        private RumorEventDataSO ResolveEventData(string eventID)
        {
            if (string.IsNullOrEmpty(eventID)) return null;

            for (int i = 0; i < eventPool.Count; i++)
            {
                RumorEventDataSO data = eventPool[i];
                if (data != null && data.DisplayID == eventID)
                {
                    return data;
                }
            }

            return CreateRuntimeUpgradeEvent(eventID);
        }

        private RumorEventDataSO CreateRuntimeUpgradeEvent(string eventID)
        {
            switch (eventID)
            {
                case "upgrade_golden_crown":
                    return CreateItemUpgradeEvent(
                        "upgrade_golden_crown",
                        "破碎皇冠正在发光...",
                        "华光金冠",
                        "破碎皇冠裂隙中浮出完整的王冠轮廓。",
                        "修复皇冠",
                        "broken_crown",
                        1,
                        "golden_crown",
                        "破碎皇冠升级为华光金冠。");
                case "upgrade_special_bait":
                    return CreateItemUpgradeEvent(
                        "upgrade_special_bait",
                        "诱饵散发出浓烈气味...",
                        "特制诱饵",
                        "普通诱饵被梦境中的气味重新调制。",
                        "调制诱饵",
                        "bait",
                        1,
                        "special_bait",
                        "诱饵升级为特制诱饵。");
                case "craft_treasure_map":
                    return CreateItemUpgradeEvent(
                        "craft_treasure_map",
                        "羊皮卷拼出一张地图...",
                        "藏宝图",
                        "六张羊皮卷边缘严丝合缝，指向一处战斗中的宝藏区域。",
                        "拼合地图",
                        "parchment",
                        6,
                        "treasure_map",
                        "六张羊皮卷合成为藏宝图。");
                default:
                    return null;
            }
        }

        private RumorEventDataSO CreateItemUpgradeEvent(
            string eventID,
            string rumorTitle,
            string concreteTitle,
            string description,
            string optionText,
            string consumeItemID,
            int consumeItemCount,
            string grantItemID,
            string resultLog)
        {
            RumorEventDataSO data = ScriptableObject.CreateInstance<RumorEventDataSO>();
            data.eventID = eventID;
            data.rumorTitle = rumorTitle;
            data.categoryType = RumorEventCategoryType.Fixed;
            data.lifetimeLayers = 1;
            data.allowDuplicateActive = false;

            ConcreteRumorEventData concrete = new ConcreteRumorEventData
            {
                title = concreteTitle,
                description = description
            };
            concrete.choices.Add(new RumorEventChoiceData
            {
                optionText = optionText,
                resultLog = resultLog,
                consumeItemID = consumeItemID,
                consumeItemCount = Mathf.Max(1, consumeItemCount),
                grantItemID = grantItemID
            });

            data.concreteEvents.Add(concrete);
            return data;
        }

        private void RefreshEventList()
        {
            ClearSpawnedEventItems();
            Transform container = GetListContainer();
            if (container == null || rumorItemPrefab == null)
            {
                if (rumorItemPrefab == null)
                {
                    Debug.LogWarning("[RumorBoard] Missing rumor item prefab.");
                }
                return;
            }

            for (int i = 0; i < activeEvents.Count; i++)
            {
                GameObject itemObject = Instantiate(rumorItemPrefab, container);
                itemObject.name = $"RumorEvent_{i}";
                itemObject.SetActive(true);
                spawnedEventItems.Add(itemObject);
                BindListItem(itemObject, activeEvents[i], i);
            }
        }

        private void BindListItem(GameObject itemObject, ActiveRumorEvent activeEvent, int eventIndex)
        {
            TextMeshProUGUI titleText = FindText(itemObject.transform, "Desc");
            if (titleText == null)
            {
                titleText = itemObject.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            TextMeshProUGUI remainingText = FindText(itemObject.transform, "Text (TMP)");
            if (remainingText == null)
            {
                remainingText = FindText(itemObject.transform, "Layer");
            }

            if (titleText != null)
            {
                RumorEventDataSO data = activeEvent.data;
                titleText.text = data != null && !string.IsNullOrWhiteSpace(data.rumorTitle)
                    ? data.rumorTitle
                    : "Unknown Rumor";
            }

            if (remainingText != null)
            {
                remainingText.text = Mathf.Max(0, activeEvent.remainingLayers).ToString();
            }

            Button button = itemObject.GetComponent<Button>();
            if (button == null)
            {
                button = itemObject.AddComponent<Button>();
            }

            button.onClick.RemoveAllListeners();
            int capturedIndex = eventIndex;
            button.onClick.AddListener(() => OnRumorClicked(capturedIndex));
        }

        private void ShowEventWindow(int eventIndex, ConcreteRumorEventData concreteEvent)
        {
            if (eventWindowRoot == null)
            {
                Debug.LogWarning("[RumorBoard] Missing event window UI.");
                return;
            }

            activeEventIndex = eventIndex;
            activeConcreteEvent = concreteEvent;

            if (eventImage != null)
            {
                eventImage.sprite = concreteEvent.image;
                eventImage.enabled = concreteEvent.image != null;
            }

            if (eventTitleText != null)
            {
                eventTitleText.text = string.IsNullOrWhiteSpace(concreteEvent.title)
                    ? "Untitled Event"
                    : concreteEvent.title;
            }

            if (eventDescriptionText != null)
            {
                eventDescriptionText.text = string.IsNullOrWhiteSpace(concreteEvent.description)
                    ? string.Empty
                    : concreteEvent.description;
            }

            BindOptionButtons(concreteEvent);
            eventWindowRoot.SetActive(true);
        }

        private void BindOptionButtons(ConcreteRumorEventData concreteEvent)
        {
            AutoBindOptionButtons();

            List<RumorEventChoiceData> choices = concreteEvent.choices;
            int choiceCount = choices != null ? Mathf.Clamp(choices.Count, 0, 4) : 0;

            for (int i = 0; i < optionButtons.Count; i++)
            {
                Button button = optionButtons[i];
                if (button == null)
                {
                    continue;
                }

                bool shouldShow = i < choiceCount;
                button.gameObject.SetActive(shouldShow);
                button.onClick.RemoveAllListeners();

                if (!shouldShow)
                {
                    continue;
                }

                RumorEventChoiceData choice = choices[i];
                TextMeshProUGUI optionText = button.GetComponentInChildren<TextMeshProUGUI>(true);
                if (optionText != null)
                {
                    optionText.text = choice != null && !string.IsNullOrWhiteSpace(choice.optionText)
                        ? choice.optionText
                        : "Continue";
                }

                int capturedChoice = i;
                button.onClick.AddListener(() => ResolveEventChoice(activeEventIndex, activeConcreteEvent, capturedChoice));
            }
        }

        private void ResolveEventChoice(int eventIndex, ConcreteRumorEventData concreteEvent, int choiceIndex)
        {
            if (eventIndex >= 0 && eventIndex < activeEvents.Count)
            {
                activeEvents.RemoveAt(eventIndex);
            }

            if (concreteEvent != null
                && concreteEvent.choices != null
                && choiceIndex >= 0
                && choiceIndex < concreteEvent.choices.Count)
            {
                RumorEventChoiceData choice = concreteEvent.choices[choiceIndex];
                if (choice != null && !string.IsNullOrWhiteSpace(choice.resultLog))
                {
                    Debug.Log($"[RumorBoard] {choice.resultLog}");
                }

                ApplyChoiceReward(choice);
            }

            HideEventWindow();
            RefreshEventList();
        }

        private void ApplyChoiceReward(RumorEventChoiceData choice)
        {
            if (choice == null) return;

            if (choice.coinReward > 0 && LevelManager.Instance != null)
            {
                LevelManager.Instance.AddCoin(choice.coinReward);
            }

            if (string.IsNullOrEmpty(choice.grantItemID)) return;
            if (ItemManager.Instance == null) return;

            ItemDataSO targetItem = GeneralItemCatalog.CreateItemByID(choice.grantItemID);
            if (targetItem == null) return;

            string consumeItemID = choice.consumeItemID;
            int consumeCount = Mathf.Max(0, choice.consumeItemCount);
            if (!string.IsNullOrEmpty(consumeItemID) && consumeCount > 0)
            {
                ItemManager.Instance.TryTransformItems(consumeItemID, consumeCount, targetItem);
                return;
            }

            ItemManager.Instance.TryAddItem(targetItem);
        }

        private void HideEventWindow()
        {
            activeEventIndex = -1;
            activeConcreteEvent = null;

            if (eventWindowRoot != null)
            {
                eventWindowRoot.SetActive(false);
            }
        }

        private TextMeshProUGUI FindText(Transform root, string childName)
        {
            Transform child = FindChildRecursive(root, childName);
            return child != null ? child.GetComponent<TextMeshProUGUI>() : null;
        }

        private Transform FindChildRecursive(Transform root, string childName)
        {
            if (root == null)
            {
                return null;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == childName)
                {
                    return child;
                }

                Transform found = FindChildRecursive(child, childName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private Transform GetListContainer()
        {
            if (rumorButtonsContainer != null && rumorButtonsContainer.gameObject.scene.IsValid())
            {
                return rumorButtonsContainer;
            }

            return transform;
        }

        private void ClearSpawnedEventItems()
        {
            for (int i = 0; i < spawnedEventItems.Count; i++)
            {
                if (spawnedEventItems[i] != null)
                {
                    Destroy(spawnedEventItems[i]);
                }
            }

            spawnedEventItems.Clear();
        }

        private void LoadResourceEventsIfNeeded()
        {
            if (!autoLoadEventsFromResources || eventPool.Count > 0)
            {
                return;
            }

            RumorEventDataSO[] loadedEvents = Resources.LoadAll<RumorEventDataSO>(resourcesEventPath);
            if (loadedEvents != null && loadedEvents.Length > 0)
            {
                eventPool.AddRange(loadedEvents);
            }
        }

        private void BuildFallbackEventsIfNeeded()
        {
            if (eventPool.Count > 0)
            {
                return;
            }

            // eventPool.Add(CreateFallbackEvent(
            //     "random_voice",
            //     "Strange sounds nearby...",
            //     RumorEventCategoryType.Random,
            //     3,
            //     1f,
            //     "A Familiar Voice",
            //     "Someone calls your name from a place where no one should be.",
            //     "Answer",
            //     "Ignore it",
            //     "Listen carefully"
            // ));

            // eventPool.Add(CreateFallbackEvent(
            //     "random_building",
            //     "A strange building appears...",
            //     RumorEventCategoryType.Random,
            //     3,
            //     1f,
            //     "The Inverted Door",
            //     "A door hangs upside down in the air, leaking a thin line of warm light.",
            //     "Enter",
            //     "Leave",
            //     "Knock first"
            // ));
        }

        private RumorEventDataSO CreateFallbackEvent(
            string eventID,
            string rumorTitle,
            RumorEventCategoryType categoryType,
            int lifetimeLayers,
            float randomWeight,
            string concreteTitle,
            string description,
            params string[] options)
        {
            RumorEventDataSO data = ScriptableObject.CreateInstance<RumorEventDataSO>();
            data.eventID = eventID;
            data.rumorTitle = rumorTitle;
            data.categoryType = categoryType;
            data.lifetimeLayers = lifetimeLayers;
            data.randomWeight = randomWeight;

            ConcreteRumorEventData concrete = new ConcreteRumorEventData
            {
                title = concreteTitle,
                description = description
            };

            int optionCount = Mathf.Clamp(options != null ? options.Length : 0, 2, 4);
            for (int i = 0; i < optionCount; i++)
            {
                string optionText = options != null && i < options.Length ? options[i] : "Continue";
                concrete.choices.Add(new RumorEventChoiceData
                {
                    optionText = optionText,
                    resultLog = $"{concreteTitle}: {optionText}"
                });
            }

            data.concreteEvents.Add(concrete);
            return data;
        }

        private int GetCurrentLayer()
        {
            return WaveManager.Instance != null ? WaveManager.Instance.currentWaveIndex + 1 : 1;
        }

        private void AutoBindOptionButtons()
        {
            if (optionButtons.Count > 0)
            {
                return;
            }

            Transform buttonRoot = optionButtonsContainer != null
                ? optionButtonsContainer
                : eventWindowRoot != null ? eventWindowRoot.transform : null;
            if (buttonRoot == null)
            {
                return;
            }

            Button[] foundButtons = buttonRoot.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < foundButtons.Length; i++)
            {
                optionButtons.Add(foundButtons[i]);
            }

            if (optionButtons.Count > 0 || buttonRoot == eventWindowRoot?.transform)
            {
                return;
            }

            for (int i = 0; i < buttonRoot.childCount; i++)
            {
                Transform child = buttonRoot.GetChild(i);
                Button button = child.GetComponent<Button>();
                if (button == null)
                {
                    button = child.gameObject.AddComponent<Button>();
                    Image targetGraphic = child.GetComponent<Image>();
                    if (targetGraphic != null)
                    {
                        button.targetGraphic = targetGraphic;
                    }
                }

                optionButtons.Add(button);
            }
        }
    }
}
