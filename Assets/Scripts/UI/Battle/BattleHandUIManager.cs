using UnityEngine;

namespace CardCastle.UI.Battle
{
    public class BattleHandUIManager : MonoBehaviour
    {
        [Header("Slots")]
        public BattleCardSlotUI[] slotUIs;
        public bool autoAssignSlotIndex = true;

        private void Awake()
        {
            InitializeSlotIndexes();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CardSlotDrawnEvent>(OnCardSlotDrawn);
            EventBus.Subscribe<CardSlotFiredEvent>(OnCardSlotFired);

            InitializeSlotIndexes();
            RefreshAllSlots();
        }

        private void Start()
        {
            RefreshAllSlots();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CardSlotDrawnEvent>(OnCardSlotDrawn);
            EventBus.Unsubscribe<CardSlotFiredEvent>(OnCardSlotFired);
        }

        private void Update()
        {
            RefreshAllSlots();
        }

        private void OnCardSlotDrawn(CardSlotDrawnEvent evt)
        {
            BattleCardSlotUI slotUI = GetSlotUI(evt.slotIndex);
            if (slotUI != null)
            {
                slotUI.BindCard(evt.newCard);
            }
        }

        private void OnCardSlotFired(CardSlotFiredEvent evt)
        {
            BattleCardSlotUI slotUI = GetSlotUI(evt.slotIndex);
            if (slotUI != null)
            {
                slotUI.ClearSlot();
            }
        }

        private void InitializeSlotIndexes()
        {
            if (!autoAssignSlotIndex || slotUIs == null) return;

            for (int i = 0; i < slotUIs.Length; i++)
            {
                if (slotUIs[i] != null)
                {
                    slotUIs[i].SetSlotIndex(i);
                }
            }
        }

        private void RefreshAllSlots()
        {
            HandManager handManager = HandManager.Instance;
            if (handManager == null || handManager.cardSlots == null || slotUIs == null) return;

            for (int i = 0; i < slotUIs.Length; i++)
            {
                BattleCardSlotUI slotUI = slotUIs[i];
                if (slotUI == null) continue;

                int slotIndex = autoAssignSlotIndex ? i : slotUI.slotIndex;
                if (slotIndex < 0 || slotIndex >= handManager.cardSlots.Length)
                {
                    slotUI.ClearSlot();
                    continue;
                }

                slotUI.RefreshFromSlot(
                    handManager.cardSlots[slotIndex],
                    handManager.GetCardSlotProgress(slotIndex)
                );
            }
        }

        private BattleCardSlotUI GetSlotUI(int slotIndex)
        {
            if (slotUIs == null || slotIndex < 0 || slotIndex >= slotUIs.Length) return null;

            if (autoAssignSlotIndex)
            {
                return slotUIs[slotIndex];
            }

            for (int i = 0; i < slotUIs.Length; i++)
            {
                if (slotUIs[i] != null && slotUIs[i].slotIndex == slotIndex)
                {
                    return slotUIs[i];
                }
            }

            return null;
        }
    }
}
