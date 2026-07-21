using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CardCastle.UI.PrepPhase
{
    public static class PrepCardViewFactory
    {
        public static CardViewUI EnsureCardView(GameObject cardObject)
        {
            if (cardObject == null) return null;

            CardViewUI cardView = cardObject.GetComponent<CardViewUI>();
            if (cardView == null)
            {
                cardView = cardObject.AddComponent<CardViewUI>();
            }

            return cardView;
        }

        public static CardViewUI SpawnCardView(GameObject cardItemPrefab, Transform parent, string objectName)
        {
            if (cardItemPrefab == null || parent == null)
            {
                return null;
            }

            GameObject instance = Object.Instantiate(cardItemPrefab, parent);
            instance.name = objectName;
            return EnsureCardView(instance);
        }

        public static Button EnsureButton(GameObject cardObject, bool autoAddButton)
        {
            if (cardObject == null) return null;

            Button button = cardObject.GetComponent<Button>();
            if (button == null && autoAddButton)
            {
                button = cardObject.AddComponent<Button>();
            }

            return button;
        }

        public static void ClearSpawnedItems(List<GameObject> spawnedItems)
        {
            if (spawnedItems == null) return;

            for (int i = 0; i < spawnedItems.Count; i++)
            {
                if (spawnedItems[i] != null)
                {
                    Object.Destroy(spawnedItems[i]);
                }
            }

            spawnedItems.Clear();
        }
    }
}
